using System.Text.Json.Serialization;

namespace GeoTrack.Core;

/// <summary>One GPS reading. Distances are metres, speed is metres per second.</summary>
public sealed record GeoPoint(
    double Latitude,
    double Longitude,
    double AccuracyM,
    double? AltitudeM,
    double? SpeedMps,
    DateTimeOffset Time);

public sealed class SavedPlace
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public DateTimeOffset SavedAt { get; set; }
}

public sealed class Trip
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    public double DistanceM { get; set; }
    public List<GeoPoint> Points { get; set; } = [];

    /// <summary>If the app was closed mid-trip there is no end time, so the last reading is used.</summary>
    [JsonIgnore]
    public TimeSpan Duration =>
        (EndedAt ?? (Points.Count > 0 ? Points[^1].Time : StartedAt)) - StartedAt;
}

[JsonSourceGenerationOptions(WriteIndented = false)]
[JsonSerializable(typeof(List<SavedPlace>))]
[JsonSerializable(typeof(Trip))]
public sealed partial class GeoTrackJson : JsonSerializerContext;
