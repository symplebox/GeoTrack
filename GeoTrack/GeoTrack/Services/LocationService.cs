using CoreLocation;
using Foundation;
using GeoTrack.Core;

namespace GeoTrack.Services;

/// <summary>
/// Talks to the iPhone's GPS through Apple's Core Location. MAUI's built-in Geolocation
/// class only works while the app is on screen, so it cannot record a trip with the phone locked.
/// </summary>
public sealed class LocationService
{
    readonly CLLocationManager _manager;
    readonly Listener _listener; // held here because the manager only keeps a weak reference

    public LocationService()
    {
        _listener = new Listener(this);
        _manager = new CLLocationManager
        {
            DesiredAccuracy = CLLocation.AccuracyBest,
            ActivityType = CLActivityType.OtherNavigation,
            PausesLocationUpdatesAutomatically = false,
            Delegate = _listener
        };
    }

    /// <summary>Raised on the main thread, about once a second while moving.</summary>
    public event Action<GeoPoint>? Updated;

    public GeoPoint? Last { get; private set; }

    /// <summary>Asks for permission if needed, then starts the GPS. Returns false if not allowed.</summary>
    public async Task<bool> StartAsync()
    {
        var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
        if (status != PermissionStatus.Granted)
            status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
        if (status != PermissionStatus.Granted)
            return false;

        _manager.StartUpdatingLocation();
        return true;
    }

    public void Stop() => _manager.StopUpdatingLocation();

    /// <summary>
    /// Keeps the GPS running when the phone is locked or another app is open.
    /// iOS shows its blue location indicator while this is on.
    /// </summary>
    public void SetBackgroundUpdates(bool on)
    {
        _manager.AllowsBackgroundLocationUpdates = on;
        _manager.ShowsBackgroundLocationIndicator = on;
    }

    void OnUpdate(CLLocation location)
    {
        if (location.HorizontalAccuracy < 0) return; // iOS marks invalid readings this way

        Last = new GeoPoint(
            location.Coordinate.Latitude,
            location.Coordinate.Longitude,
            location.HorizontalAccuracy,
            location.VerticalAccuracy > 0 ? location.Altitude : null,
            location.Speed >= 0 ? location.Speed : null,
            new DateTimeOffset((DateTime)location.Timestamp));
        Updated?.Invoke(Last);
    }

    sealed class Listener(LocationService owner) : CLLocationManagerDelegate
    {
        public override void LocationsUpdated(CLLocationManager manager, CLLocation[] locations)
        {
            // More than one can arrive together after a delay in the background.
            foreach (var location in locations) owner.OnUpdate(location);
        }

        // Usually just "no fix yet"; Core Location keeps trying by itself.
        public override void Failed(CLLocationManager manager, NSError error) =>
            System.Diagnostics.Debug.WriteLine($"Location: {error.LocalizedDescription}");
    }
}
