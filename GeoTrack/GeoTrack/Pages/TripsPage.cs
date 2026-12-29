using GeoTrack.Core;
using GeoTrack.Services;

namespace GeoTrack.Pages;

public sealed class TripsPage : ContentPage
{
    readonly DataStore _store;
    readonly TripService _trips;
    readonly MapPage _mapPage;
    readonly CollectionView _list = Theme.CardList(nameof(TripRow.Name), nameof(TripRow.Detail),
        "No trips yet. Tap Start trip on the Map tab before you set off.");

    public TripsPage(DataStore store, TripService trips, MapPage mapPage)
    {
        _store = store;
        _trips = trips;
        _mapPage = mapPage;

        Title = "Trips";
        Theme.ApplyBackground(this);
        Content = _list;
        _list.SelectionChanged += OnSelected;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Refresh();
    }

    // The trip being recorded is left out until it is finished.
    void Refresh() => _list.ItemsSource =
        _store.LoadTrips().Where(t => t.Id != _trips.Current?.Id).Select(t => new TripRow(t)).ToList();

    async void OnSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not TripRow row) return;
        _list.SelectedItem = null;
        var trip = row.Trip;

        const string map = "Show on map", export = "Export GPX file", rename = "Rename";
        switch (await DisplayActionSheetAsync(trip.Name, "Cancel", "Delete", map, export, rename))
        {
            case map:
                await Shell.Current.GoToAsync($"//{AppShell.MapRoute}");
                _mapPage.ShowTrip(trip);
                break;

            case export:
                string file = Path.Combine(FileSystem.CacheDirectory, $"trip-{trip.StartedAt.ToLocalTime():yyyy-MM-dd-HHmm}.gpx");
                GpxWriter.Write(trip, file);
                await Share.Default.RequestAsync(new ShareFileRequest(trip.Name, new ShareFile(file)));
                break;

            case rename:
                string? name = await DisplayPromptAsync("Rename trip", "New name", "Save", "Cancel",
                    maxLength: 60, initialValue: trip.Name);
                if (string.IsNullOrWhiteSpace(name)) return;
                trip.Name = name.Trim();
                _store.SaveTrip(trip);
                Refresh();
                break;

            case "Delete":
                if (!await DisplayAlertAsync($"Delete {trip.Name}?", "This cannot be undone.", "Delete", "Cancel")) return;
                _store.DeleteTrip(trip);
                Refresh();
                break;
        }
    }
}

public sealed class TripRow(Trip trip)
{
    public Trip Trip => trip;
    public string Name => trip.Name;
    public string Detail => $"{GeoMath.FormatDistance(trip.DistanceM)} · {GeoMath.FormatDuration(trip.Duration)}";
}
