namespace APCommun.Services.Infrastructure;

/// <summary>
/// Relie la session au temps réel et à la navigation : démarre le flux après authentification, l'arrête à la déconnexion,
/// le suspend en arrière-plan (ENF010) et renvoie vers la connexion à l'expiration de session (EF003, EF004).
/// </summary>
public sealed class SessionCoordinator
{
    private readonly ISessionManager _session;
    private readonly IRealtimeClient _realtime;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly ILogger<SessionCoordinator> _logger;

    public SessionCoordinator(ISessionManager session, IRealtimeClient realtime, INavigationService navigation,
        IDialogService dialogs, ILogger<SessionCoordinator> logger)
    {
        _session = session; _realtime = realtime; _navigation = navigation; _dialogs = dialogs; _logger = logger;
        _session.Changed += OnSessionChanged;
    }

    private void OnSessionChanged(object? sender, SessionChangedEventArgs e) =>
        _ = e.IsAuthenticated ? SafeAsync(() => _realtime.StartAsync()) : HandleLoggedOutAsync(e.Expired);

    private async Task HandleLoggedOutAsync(bool expired)
    {
        await SafeAsync(() => _realtime.StopAsync());
        await SafeAsync(() => _navigation.SwitchToLoginAsync());
        if (expired)
            await SafeAsync(() => _dialogs.AlertAsync(Strings.Get("Session.ExpiredTitle"), Strings.Get("Session.ExpiredMessage")));
    }

    public Task OnBackgroundAsync() => _session.HasSession ? SafeAsync(() => _realtime.StopAsync()) : Task.CompletedTask;

    public Task OnForegroundAsync() => _session.HasSession ? SafeAsync(() => _realtime.StartAsync()) : Task.CompletedTask;

    private async Task SafeAsync(Func<Task> action)
    {
        try { await action(); }
        catch (Exception ex) { _logger.LogWarning(ex, "Opération de session ignorée"); }
    }
}
