using GeoTrack.Core;
using GeoTrack.Pages;
using GeoTrack.Services;

namespace GeoTrack;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>().UseMauiMaps();

        builder.Services.AddSingleton(new DataStore(FileSystem.AppDataDirectory));
        builder.Services.AddSingleton<LocationService>();
        builder.Services.AddSingleton<TripService>();
        builder.Services.AddSingleton<MapPage>();
        builder.Services.AddSingleton<PlacesPage>();
        builder.Services.AddSingleton<TripsPage>();
        builder.Services.AddSingleton<AppShell>();

        return builder.Build();
    }
}
