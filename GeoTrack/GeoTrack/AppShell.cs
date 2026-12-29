using GeoTrack.Pages;

namespace GeoTrack;

/// <summary>The three tabs along the bottom of the screen.</summary>
public sealed class AppShell : Shell
{
    public const string MapRoute = "map";

    public AppShell(MapPage map, PlacesPage places, TripsPage trips)
    {
        FlyoutBehavior = FlyoutBehavior.Disabled;
        Shell.SetTabBarTitleColor(this, Theme.Accent);
        Shell.SetTabBarForegroundColor(this, Theme.Accent);

        var tabs = new TabBar();
        tabs.Items.Add(Tab("Map", "tab_map.png", MapRoute, map));
        tabs.Items.Add(Tab("Places", "tab_places.png", "places", places));
        tabs.Items.Add(Tab("Trips", "tab_trips.png", "trips", trips));
        Items.Add(tabs);
    }

    static ShellContent Tab(string title, string icon, string route, Page page) =>
        new() { Title = title, Icon = icon, Route = route, Content = page };
}
