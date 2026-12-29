using System.Globalization;
using System.Text;
using System.Xml;

namespace GeoTrack.Core;

/// <summary>Exports a trip as GPX, which Google Earth, Strava and most mapping tools can open.</summary>
public static class GpxWriter
{
    const string Ns = "http://www.topografix.com/GPX/1/1";

    public static void Write(Trip trip, string path)
    {
        var settings = new XmlWriterSettings { Indent = true, Encoding = new UTF8Encoding(false) };
        using var xml = XmlWriter.Create(path, settings);

        xml.WriteStartElement("gpx", Ns);
        xml.WriteAttributeString("version", "1.1");
        xml.WriteAttributeString("creator", "GeoTrack");
        xml.WriteStartElement("trk", Ns);
        xml.WriteElementString("name", Ns, trip.Name);
        xml.WriteStartElement("trkseg", Ns);

        foreach (var p in trip.Points)
        {
            xml.WriteStartElement("trkpt", Ns);
            xml.WriteAttributeString("lat", Number(p.Latitude));
            xml.WriteAttributeString("lon", Number(p.Longitude));
            if (p.AltitudeM is { } altitude) xml.WriteElementString("ele", Ns, Number(altitude));
            xml.WriteElementString("time", Ns,
                p.Time.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture));
            xml.WriteEndElement();
        }

        xml.WriteEndElement();
        xml.WriteEndElement();
        xml.WriteEndElement();
    }

    static string Number(double value) => value.ToString("0.#######", CultureInfo.InvariantCulture);
}
