using System.Globalization;

namespace GeoTrack.Core;

public static class GeoMath
{
    const double EarthRadiusM = 6_371_008.8;

    static readonly string[] CompassPoints = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];

    /// <summary>Straight-line distance over the ground, in metres (haversine formula).</summary>
    public static double DistanceM(double lat1, double lon1, double lat2, double lon2)
    {
        double dLat = ToRadians(lat2 - lat1);
        double dLon = ToRadians(lon2 - lon1);
        double a = Math.Pow(Math.Sin(dLat / 2), 2)
                 + Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) * Math.Pow(Math.Sin(dLon / 2), 2);
        return 2 * EarthRadiusM * Math.Asin(Math.Min(1, Math.Sqrt(a)));
    }

    /// <summary>Direction of travel from the first point to the second: 0 = north, 90 = east.</summary>
    public static double BearingDegrees(double lat1, double lon1, double lat2, double lon2)
    {
        double p1 = ToRadians(lat1), p2 = ToRadians(lat2), dLon = ToRadians(lon2 - lon1);
        double y = Math.Sin(dLon) * Math.Cos(p2);
        double x = Math.Cos(p1) * Math.Sin(p2) - Math.Sin(p1) * Math.Cos(p2) * Math.Cos(dLon);
        return (Math.Atan2(y, x) * 180 / Math.PI + 360) % 360;
    }

    public static string Compass(double bearing) =>
        CompassPoints[(int)Math.Round(bearing / 45, MidpointRounding.AwayFromZero) % 8];

    public static string FormatDistance(double metres) =>
        metres < 999.5
            ? $"{metres.ToString("0", CultureInfo.CurrentCulture)} m"
            : $"{(metres / 1000).ToString(metres < 99_950 ? "0.0" : "0", CultureInfo.CurrentCulture)} km";

    public static string FormatDuration(TimeSpan t) =>
        t.TotalHours >= 1 ? $"{(int)t.TotalHours}h {t.Minutes:00}m" : $"{t.Minutes}m {t.Seconds:00}s";

    /// <summary>Always uses a dot for decimals so the text can be pasted into any map app.</summary>
    public static string FormatCoordinates(double lat, double lon) =>
        string.Create(CultureInfo.InvariantCulture, $"{lat:0.00000}, {lon:0.00000}");

    static double ToRadians(double degrees) => degrees * Math.PI / 180;
}
