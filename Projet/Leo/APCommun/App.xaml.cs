using APCommun.Services.Infrastructure;

namespace APCommun;

public partial class App : Application
{
    private readonly IServiceProvider _services;
    private readonly ISessionManager _session;
    private readonly SessionCoordinator _coordinator;

    public App(IServiceProvider services, ISessionManager session, SessionCoordinator coordinator)
    {
        InitializeComponent();
        _services = services;
        _session = session;
        _coordinator = coordinator;
    }

    /// <summary>
    /// Démarrage : affichage immédiat d'un écran neutre, puis restauration de la session depuis le stockage sécurisé
    /// (EF003) : session valide → écrans principaux ; sinon → connexion.
    /// </summary>
    protected override Window CreateWindow(IActivationState? activationState)
    {
        var splash = new ContentPage
        {
            Content = new ActivityIndicator { IsRunning = true, VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Center },
        };
        var window = new Window(splash);
        window.Activated += async (_, _) => await _coordinator.OnForegroundAsync();
        window.Stopped += async (_, _) => await _coordinator.OnBackgroundAsync();   // flux coupé en arrière-plan (ENF010)
        window.Resumed += async (_, _) => await _coordinator.OnForegroundAsync();
        _ = StartAsync(window);
        return window;
    }

    private async Task StartAsync(Window window)
    {
        try { await _session.RestoreAsync(); } catch (Exception) { /* session illisible : retour à la connexion */ }
        MainThread.BeginInvokeOnMainThread(() =>
        {
            window.Page = _session.HasSession
                ? _services.GetRequiredService<AppShell>()
                : new NavigationPage(_services.GetRequiredService<Vue.LoginPage>());
        });
        if (_session.HasSession) await _coordinator.OnForegroundAsync();
    }
}
