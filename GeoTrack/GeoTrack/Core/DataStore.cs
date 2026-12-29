using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace GeoTrack.Core;

/// <summary>Keeps places and trips as JSON files in the app's private folder on the phone.</summary>
public sealed class DataStore
{
    readonly string _placesFile;
    readonly string _tripsFolder;
    readonly List<SavedPlace> _places;

    public DataStore(string folder)
    {
        _placesFile = Path.Combine(folder, "places.json");
        _tripsFolder = Path.Combine(folder, "trips");
        Directory.CreateDirectory(_tripsFolder);
        _places = Read(_placesFile, GeoTrackJson.Default.ListSavedPlace) ?? [];
    }

    public event Action? PlacesChanged;

    public IReadOnlyList<SavedPlace> Places => _places;

    /// <summary>Adds the place, or saves changes to one already in the list.</summary>
    public void SavePlace(SavedPlace place)
    {
        if (!_places.Contains(place)) _places.Add(place);
        WritePlaces();
    }

    public void DeletePlace(SavedPlace place)
    {
        _places.Remove(place);
        WritePlaces();
    }

    public List<Trip> LoadTrips() =>
        Directory.GetFiles(_tripsFolder, "*.json")
            .Select(f => Read(f, GeoTrackJson.Default.Trip))
            .OfType<Trip>()
            .OrderByDescending(t => t.StartedAt)
            .ToList();

    public void SaveTrip(Trip trip) => Write(TripFile(trip), trip, GeoTrackJson.Default.Trip);

    public void DeleteTrip(Trip trip) => File.Delete(TripFile(trip));

    string TripFile(Trip trip) => Path.Combine(_tripsFolder, $"{trip.Id:N}.json");

    void WritePlaces()
    {
        Write(_placesFile, _places, GeoTrackJson.Default.ListSavedPlace);
        PlacesChanged?.Invoke();
    }

    // Written to a temporary file first, so a crash mid-save cannot damage the existing data.
    static void Write<T>(string path, T value, JsonTypeInfo<T> type)
    {
        string temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(value, type));
        File.Move(temp, path, overwrite: true);
    }

    static T? Read<T>(string path, JsonTypeInfo<T> type) where T : class
    {
        if (!File.Exists(path)) return null;
        try
        {
            return JsonSerializer.Deserialize(File.ReadAllText(path), type);
        }
        catch (JsonException)
        {
            // Keep the unreadable file aside rather than overwriting it.
            File.Move(path, path + ".damaged", overwrite: true);
            return null;
        }
    }
}
