namespace GeoTrack.Core;

/// <summary>
/// Turns raw GPS readings into a trip. Poor readings and the small jumps a phone
/// reports while standing still are ignored, so they do not add false distance.
/// </summary>
public sealed class TripRecorder
{
    public const double WorstAccuracyM = 50;
    public const double MinimumStepM = 5;

    public Trip? Current { get; private set; }
    public bool IsRecording => Current is not null;

    public Trip Start(DateTimeOffset now)
    {
        if (Current is not null)
            throw new InvalidOperationException("A trip is already being recorded.");

        return Current = new Trip { StartedAt = now, Name = $"Trip {now.ToLocalTime():d MMM yyyy, HH:mm}" };
    }

    /// <summary>Returns true if the reading was added to the trip.</summary>
    public bool Add(GeoPoint point)
    {
        if (Current is not { } trip) return false;
        if (point.AccuracyM < 0 || point.AccuracyM > WorstAccuracyM) return false;
        if (point.Time < trip.StartedAt) return false; // cached reading from before the trip

        if (trip.Points.Count > 0)
        {
            var last = trip.Points[^1];
            if (point.Time <= last.Time) return false;

            double step = GeoMath.DistanceM(last.Latitude, last.Longitude, point.Latitude, point.Longitude);
            if (step < Math.Max(MinimumStepM, point.AccuracyM / 2)) return false;
            trip.DistanceM += step;
        }

        trip.Points.Add(point);
        return true;
    }

    public Trip Stop(DateTimeOffset now)
    {
        var trip = Current ?? throw new InvalidOperationException("No trip is being recorded.");
        trip.EndedAt = now;
        Current = null;
        return trip;
    }
}
