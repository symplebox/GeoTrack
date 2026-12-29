using System.ComponentModel;
using GeoTrack.Core;
using GeoTrack.Services;

namespace GeoTrack.Pages;

public sealed class PlacesPage : ContentPage
{
    readonly DataStore _store;
    readonly LocationService _location;
    readonly MapPage _mapPage;
    readonly CollectionView _list = Theme.CardList(nameof(PlaceRow.Name), nameof(PlaceRow.Detail),
        "No places yet. Tap Save place on the Map tab to add where you are.");

    List<PlaceRow> _rows = [];

    public PlacesPage(DataStore store, LocationService location, MapPage mapPage)
    {
        _store = store;
        _location = location;
        _mapPage = mapPage;

        Title = "Places";
        Theme.ApplyBackground(this);
        Content = _list;
        _list.SelectionChanged += OnSelected;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _location.Updated += OnLocation;
        Refresh();
    }

    protected override void OnDisappearing()
    {
        _location.Updated -= OnLocation;
        base.OnDisappearing();
    }

    /// <summary>Nearest first. The order is only set here, so rows do not jump about as you move.</summary>
    void Refresh()
    {
        _rows = _store.Places.Select(p => new PlaceRow(p)).ToList();
        if (_location.Last is { } here) OnLocation(here);
        _list.ItemsSource = _rows = _rows.OrderBy(r => r.DistanceM).ToList();
    }

    void OnLocation(GeoPoint here)
    {
        foreach (var row in _rows) row.MeasureFrom(here);
    }

    async void OnSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not PlaceRow row) return;
        _list.SelectedItem = null;
        var place = row.Place;

        const string map = "Show on map", directions = "Directions", share = "Share location", rename = "Rename";
        switch (await DisplayActionSheetAsync(place.Name, "Cancel", "Delete", map, directions, share, rename))
        {
            case map:
                await Shell.Current.GoToAsync($"//{AppShell.MapRoute}");
                _mapPage.ShowPlace(place);
                break;

            case directions:
                await Microsoft.Maui.ApplicationModel.Map.Default.OpenAsync(place.Latitude, place.Longitude,
                    new MapLaunchOptions { Name = place.Name, NavigationMode = NavigationMode.Driving });
                break;

            case share:
                string at = GeoMath.FormatCoordinates(place.Latitude, place.Longitude).Replace(" ", "");
                await Share.Default.RequestAsync(new ShareTextRequest
                {
                    Title = place.Name,
                    Text = $"{place.Name}: https://maps.apple.com/?ll={at}&q={Uri.EscapeDataString(place.Name)}"
                });
                break;

            case rename:
                string? name = await DisplayPromptAsync("Rename place", "New name", "Save", "Cancel",
                    maxLength: 60, initialValue: place.Name);
                if (string.IsNullOrWhiteSpace(name)) return;
                place.Name = name.Trim();
                _store.SavePlace(place);
                Refresh();
                break;

            case "Delete":
                if (!await DisplayAlertAsync($"Delete {place.Name}?", "This cannot be undone.", "Delete", "Cancel")) return;
                _store.DeletePlace(place);
                Refresh();
                break;
        }
    }
}

/// <summary>One line in the list. The distance updates as the user moves.</summary>
public sealed class PlaceRow(SavedPlace place) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public SavedPlace Place => place;
    public string Name => place.Name;
    public double DistanceM { get; private set; } = double.MaxValue;
    public string Detail { get; private set; } = place.Address;

    public void MeasureFrom(GeoPoint here)
    {
        DistanceM = GeoMath.DistanceM(here.Latitude, here.Longitude, place.Latitude, place.Longitude);
        string direction = GeoMath.Compass(
            GeoMath.BearingDegrees(here.Latitude, here.Longitude, place.Latitude, place.Longitude));

        string detail = $"{GeoMath.FormatDistance(DistanceM)} {direction}";
        if (place.Address.Length > 0) detail += $" · {place.Address}";
        if (detail == Detail) return;

        Detail = detail;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Detail)));
    }
}
