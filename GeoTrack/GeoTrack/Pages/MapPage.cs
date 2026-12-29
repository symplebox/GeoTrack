using System.Diagnostics;
using GeoTrack.Core;
using GeoTrack.Services;
using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Maps;
using Map = Microsoft.Maui.Controls.Maps.Map;

namespace GeoTrack.Pages;

public sealed class MapPage : ContentPage
{
    // The map redraws a whole line when a point is added, so long trips are drawn as many short lines.
    const int PointsPerLine = 200;
    const double StreetLevelM = 400;

    static readonly Location Accra = new(5.6037, -0.1870); // shown until the first GPS fix

    readonly LocationService _location;
    readonly TripService _trips;
    readonly DataStore _store;

    readonly Map _map = new(MapSpan.FromCenterAndRadius(Accra, Distance.FromKilometers(12)));
    readonly Label _title = Theme.Heading(18);
    readonly Label _detail = Theme.Detail();
    readonly Button _save = Theme.Button("Save place", Theme.Accent);
    readonly Button _record = Theme.Button("Start trip", Theme.Accent);
    readonly Button _follow = Theme.Button("Centre on me", Theme.Accent);
    readonly Button _settings = Theme.Button("Open Settings", Theme.Accent);

    bool _following = true;
    Location? _target; // where the app last pointed the map
    DateTime _movedAt;
    bool _starting;
    GeoPoint? _addressFor;
    bool _addressBusy;
    string _address = "";

    public MapPage(LocationService location, TripService trips, DataStore store)
    {
        _location = location;
        _trips = trips;
        _store = store;

        Title = "Map";
        Theme.ApplyBackground(this);

        _title.Text = "Finding your location…";
        _save.IsEnabled = _record.IsEnabled = false;
        _settings.IsVisible = false;
        _follow.HorizontalOptions = LayoutOptions.End;
        _follow.VerticalOptions = LayoutOptions.End;
        _follow.Margin = 16;
        _follow.Padding = new Thickness(16, 0);
        _follow.IsVisible = false;

        _save.Clicked += async (_, _) => await SavePlaceAsync();
        _record.Clicked += async (_, _) => await ToggleTripAsync();
        _settings.Clicked += (_, _) => AppInfo.Current.ShowSettingsUI();
        _follow.Clicked += (_, _) =>
        {
            ShowLine(_trips.Current);
            SetFollowing(true);
            if (_location.Last is { } p) CentreOn(p.Latitude, p.Longitude);
        };

        var buttons = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 12,
            Margin = new Thickness(0, 10, 0, 0)
        };
        buttons.Add(_save, 0);
        buttons.Add(_record, 1);

        var panel = Theme.CardAround(
            new VerticalStackLayout { Spacing = 4, Children = { _title, _detail, _settings, buttons } }, radius: 0);

        var root = new Grid
        {
            RowDefinitions = { new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto) }
        };
        root.Add(_map, 0, 0);
        root.Add(_follow, 0, 0);
        root.Add(panel, 0, 1);
        Content = root;

        _location.Updated += OnLocation;
        _trips.PointAdded += AddToLine;
        _store.PlacesChanged += ShowPins;
        ShowPins();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await StartLocationAsync();
        // Coming back from the iPhone's Settings does not re-open the page, so check again then.
        if (Window is { } window)
        {
            window.Resumed -= OnResumed;
            window.Resumed += OnResumed;
        }
    }

    async void OnResumed(object? sender, EventArgs e) => await StartLocationAsync();

    async Task StartLocationAsync()
    {
        if (_starting) return; // the permission box itself makes the app pause and resume
        _starting = true;
        try
        {
            bool allowed = await _location.StartAsync();
            _settings.IsVisible = !allowed;
            _map.IsShowingUser = allowed;
            if (!allowed)
            {
                _title.Text = "Location is turned off";
                _detail.Text = "Allow location access for GeoTrack in Settings to see where you are.";
            }
        }
        finally
        {
            _starting = false;
        }
    }

    /// <summary>Called from the Places tab.</summary>
    public void ShowPlace(SavedPlace place)
    {
        SetFollowing(false);
        CentreOn(place.Latitude, place.Longitude);
    }

    /// <summary>Called from the Trips tab.</summary>
    public void ShowTrip(Trip trip)
    {
        SetFollowing(false);
        ShowLine(trip);
        if (trip.Points.Count == 0) return;

        double south = trip.Points.Min(p => p.Latitude), north = trip.Points.Max(p => p.Latitude);
        double west = trip.Points.Min(p => p.Longitude), east = trip.Points.Max(p => p.Longitude);
        _map.MoveToRegion(new MapSpan(
            new Location((south + north) / 2, (west + east) / 2),
            Math.Max((north - south) * 1.3, 0.004),
            Math.Max((east - west) * 1.3, 0.004)));
    }

    void OnLocation(GeoPoint p)
    {
        _save.IsEnabled = _record.IsEnabled = true;

        if (_trips.Current is { } trip)
        {
            _title.Text = $"{GeoMath.FormatDistance(trip.DistanceM)} · " +
                          GeoMath.FormatDuration(DateTimeOffset.UtcNow - trip.StartedAt);
            _detail.Text = p.AccuracyM > TripRecorder.WorstAccuracyM
                ? $"Weak GPS signal (±{p.AccuracyM:0} m). Waiting for a better one."
                : $"Recording · {(p.SpeedMps ?? 0) * 3.6:0} km/h · ±{p.AccuracyM:0} m";
        }
        else
        {
            string coordinates = GeoMath.FormatCoordinates(p.Latitude, p.Longitude);
            _title.Text = _address.Length > 0 ? _address : coordinates;
            _detail.Text = p.AccuracyM > 1000
                ? "Approximate only. Turn on Precise Location for GeoTrack in Settings."
                : _address.Length > 0 ? $"{coordinates} · ±{p.AccuracyM:0} m" : $"Accurate to ±{p.AccuracyM:0} m";
            _ = UpdateAddressAsync(p);
        }

        if (_following && UserDraggedMap()) SetFollowing(false);
        if (_following) CentreOn(p.Latitude, p.Longitude);
    }

    /// <summary>Apple limits address lookups, so only ask again after moving 100 m, or 30 seconds after a failure.</summary>
    async Task UpdateAddressAsync(GeoPoint p)
    {
        if (_addressBusy) return;
        if (_addressFor is { } last &&
            GeoMath.DistanceM(last.Latitude, last.Longitude, p.Latitude, p.Longitude) < 100 &&
            (_address.Length > 0 || p.Time - last.Time < TimeSpan.FromSeconds(30))) return;

        _addressBusy = true;
        _addressFor = p;
        _address = await LookUpAddressAsync(p);
        _addressBusy = false;
    }

    static async Task<string> LookUpAddressAsync(GeoPoint p)
    {
        try
        {
            var mark = (await Geocoding.Default.GetPlacemarksAsync(p.Latitude, p.Longitude))?.FirstOrDefault();
            if (mark is null) return "";
            string?[] parts = [mark.Thoroughfare ?? mark.FeatureName, mark.SubLocality, mark.Locality];
            return string.Join(", ", parts.Where(s => !string.IsNullOrWhiteSpace(s)).Distinct());
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Address lookup: {ex.Message}"); // offline: coordinates are shown instead
            return "";
        }
    }

    async Task SavePlaceAsync()
    {
        if (_location.Last is not { } p) return; // fixed now, in case the user moves while typing

        string? name = await DisplayPromptAsync("Save this place", "What do you want to call it?",
            "Save", "Cancel", "e.g. Office", 60);
        if (string.IsNullOrWhiteSpace(name)) return;

        _store.SavePlace(new SavedPlace
        {
            Name = name.Trim(),
            Address = await LookUpAddressAsync(p),
            Latitude = p.Latitude,
            Longitude = p.Longitude,
            SavedAt = DateTimeOffset.UtcNow
        });
    }

    async Task ToggleTripAsync()
    {
        if (_trips.Current is null)
        {
            _trips.Start();
            _record.Text = "Stop trip";
            _record.BackgroundColor = Theme.Danger;
            ShowLine(null);
            SetFollowing(true);
            return;
        }

        var trip = _trips.Stop();
        _record.Text = "Start trip";
        _record.BackgroundColor = Theme.Accent;

        if (trip is null)
        {
            await DisplayAlertAsync("Trip not saved", "You did not move far enough to record a trip.", "OK");
            return;
        }
        ShowTrip(trip);
        await DisplayAlertAsync("Trip saved",
            $"{GeoMath.FormatDistance(trip.DistanceM)} in {GeoMath.FormatDuration(trip.Duration)}. It is in the Trips tab.",
            "OK");
    }

    void SetFollowing(bool on)
    {
        _following = on;
        _follow.IsVisible = !on;
    }

    /// <summary>True if the map is no longer where the app put it, so it should stop following.</summary>
    bool UserDraggedMap()
    {
        if (_target is null || _map.VisibleRegion is not { } view) return false;
        if (DateTime.UtcNow - _movedAt < TimeSpan.FromMilliseconds(800)) return false; // still animating
        return GeoMath.DistanceM(_target.Latitude, _target.Longitude, view.Center.Latitude, view.Center.Longitude)
               > view.Radius.Meters * 0.25;
    }

    /// <summary>Moves the map, keeping the user's zoom unless it is zoomed out beyond a few streets.</summary>
    void CentreOn(double latitude, double longitude)
    {
        double radius = Math.Min(_map.VisibleRegion?.Radius.Meters ?? StreetLevelM, StreetLevelM * 3);
        _target = new Location(latitude, longitude);
        _movedAt = DateTime.UtcNow;
        _map.MoveToRegion(MapSpan.FromCenterAndRadius(_target, Distance.FromMeters(radius)));
    }

    void ShowPins()
    {
        _map.Pins.Clear();
        foreach (var place in _store.Places)
        {
            _map.Pins.Add(new Pin
            {
                Label = place.Name,
                Address = place.Address,
                Type = PinType.SavedPin,
                Location = new Location(place.Latitude, place.Longitude)
            });
        }
    }

    Trip? _drawn;
    Polyline? _line;

    void ShowLine(Trip? trip)
    {
        _map.MapElements.Clear();
        _line = null;
        _drawn = trip ?? _trips.Current;
        if (_drawn is null) return;

        // Built off the map and then added, so each line is drawn once.
        for (int start = 0; start < _drawn.Points.Count - 1; start += PointsPerLine)
        {
            _line = NewLine();
            // Overlap by one point so the lines join up.
            foreach (var p in _drawn.Points.Skip(start).Take(PointsPerLine + 1))
                _line.Geopath.Add(new Location(p.Latitude, p.Longitude));
            _map.MapElements.Add(_line);
        }
    }

    void AddToLine(GeoPoint p)
    {
        if (_drawn != _trips.Current) return; // an older trip is being viewed

        var here = new Location(p.Latitude, p.Longitude);
        if (_line is null || _line.Geopath.Count > PointsPerLine)
        {
            var next = NewLine();
            if (_line is not null) next.Geopath.Add(_line.Geopath[^1]);
            next.Geopath.Add(here);
            _line = next;
            _map.MapElements.Add(_line);
        }
        else
        {
            _line.Geopath.Add(here);
        }
    }

    static Polyline NewLine() => new() { StrokeColor = Theme.Accent, StrokeWidth = 6 };
}
