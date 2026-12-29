using GeoTrack.Services;

namespace GeoTrack;

public sealed class App(IServiceProvider services) : Application
{
    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(services.GetRequiredService<AppShell>());
        window.Stopped += (_, _) => services.GetRequiredService<TripService>().SaveProgress();
        return window;
    }
}
