using GeoTrack.Core;

namespace GeoTrack.Services;

/// <summary>Feeds GPS readings into the current trip and saves it as it goes.</summary>
public sealed class TripService
{
    static readonly TimeSpan SaveEvery = TimeSpan.FromMinutes(1);

    readonly TripRecorder _recorder = new();
    readonly LocationService _location;
    readonly DataStore _store;
    DateTimeOffset _lastSave;

    public TripService(LocationService location, DataStore store)
    {
        _location = location;
        _store = store;
        _location.Updated += OnLocation;
    }

    public event Action<GeoPoint>? PointAdded;

    public Trip? Current => _recorder.Current;

    public void Start()
    {
        _lastSave = DateTimeOffset.UtcNow;
        _recorder.Start(_lastSave);
        _location.SetBackgroundUpdates(true);
    }

    /// <summary>Returns the finished trip, or null if it was too short to be worth keeping.</summary>
    public Trip? Stop()
    {
        _location.SetBackgroundUpdates(false);
        var trip = _recorder.Stop(DateTimeOffset.UtcNow);
        if (trip.Points.Count < 2)
        {
            _store.DeleteTrip(trip); // may have been saved part-way
            return null;
        }
        _store.SaveTrip(trip);
        return trip;
    }

    /// <summary>Saves the trip in progress, so nothing is lost if iOS closes the app.</summary>
    public void SaveProgress()
    {
        if (Current is not { Points.Count: >= 2 } trip) return;
        _store.SaveTrip(trip);
        _lastSave = DateTimeOffset.UtcNow;
    }

    void OnLocation(GeoPoint point)
    {
        if (!_recorder.Add(point)) return;
        PointAdded?.Invoke(point);
        if (DateTimeOffset.UtcNow - _lastSave >= SaveEvery) SaveProgress();
    }
}
