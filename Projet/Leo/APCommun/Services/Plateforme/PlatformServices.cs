namespace APCommun.Services.Plateforme;

/// <summary>Stockage sécurisé de la plateforme (Android Keystore) : seul emplacement des jetons (EF002).</summary>
public sealed class MauiSecureStore : ISecureStore
{
    public async Task<string?> GetAsync(string key)
    {
        try { return await SecureStorage.Default.GetAsync(key); }
        catch (Exception) { return null; } // stockage corrompu ou clé invalidée : on repart sans session
    }

    public Task SetAsync(string key, string value) => SecureStorage.Default.SetAsync(key, value);

    public void Remove(string key) => SecureStorage.Default.Remove(key);
}

public sealed class MauiUiDispatcher : IUiDispatcher
{
    public void Post(Action action)
    {
        if (MainThread.IsMainThread) action();
        else MainThread.BeginInvokeOnMainThread(action);
    }
}

public sealed class MauiConnectivityMonitor : IConnectivityMonitor
{
    public MauiConnectivityMonitor()
    {
        Connectivity.Current.ConnectivityChanged += (_, e) => Changed?.Invoke(e.NetworkAccess == NetworkAccess.Internet);
    }

    public bool IsOnline => Connectivity.Current.NetworkAccess == NetworkAccess.Internet;
    public event Action<bool>? Changed;
}

/// <summary>Minuterie d'une seconde pour les comptes à rebours ; arrêtée dès que l'écran disparaît (ENF010).</summary>
public sealed class MauiTicker : ITicker
{
    private IDispatcherTimer? _timer;

    public event Action? Tick;

    public void Start()
    {
        if (_timer is { IsRunning: true }) return;
        _timer ??= Application.Current?.Dispatcher.CreateTimer();
        if (_timer is null) return;
        _timer.Interval = TimeSpan.FromSeconds(1);
        _timer.Tick -= OnTick;
        _timer.Tick += OnTick;
        _timer.Start();
    }

    public void Stop() => _timer?.Stop();

    private void OnTick(object? sender, EventArgs e) => Tick?.Invoke();
}

public sealed class MauiDialogService : IDialogService
{
    private static Page? CurrentPage =>
        Shell.Current?.CurrentPage ?? Application.Current?.Windows.FirstOrDefault()?.Page;

    public async Task AlertAsync(string title, string message)
    {
        if (CurrentPage is { } page) await MainThread.InvokeOnMainThreadAsync(() => page.DisplayAlertAsync(title, message, Strings.Get("Common.Ok")));
    }

    public async Task<bool> ConfirmAsync(string title, string message, string accept, string cancel) =>
        CurrentPage is { } page && await MainThread.InvokeOnMainThreadAsync(() => page.DisplayAlertAsync(title, message, accept, cancel));

    public async Task<string?> PromptAsync(string title, string message, string accept, string cancel, string? placeholder = null, bool numeric = false) =>
        CurrentPage is { } page
            ? await MainThread.InvokeOnMainThreadAsync(() => page.DisplayPromptAsync(title, message, accept, cancel,
                placeholder: placeholder, keyboard: numeric ? Keyboard.Numeric : Keyboard.Default))
            : null;

    public async Task<int?> ChooseAsync(string title, IReadOnlyList<string> options, string cancel)
    {
        if (CurrentPage is not { } page) return null;
        var picked = await MainThread.InvokeOnMainThreadAsync(() => page.DisplayActionSheetAsync(title, cancel, null, options.ToArray()));
        if (picked is null || picked == cancel) return null;
        var index = options.ToList().IndexOf(picked);
        return index < 0 ? null : index;
    }
}

public sealed class ShellNavigationService : INavigationService
{
    private readonly IServiceProvider _services;

    public ShellNavigationService(IServiceProvider services) { _services = services; }

    private static Window? MainWindow => Application.Current?.Windows.FirstOrDefault();

    /// <summary>Remplace toute la hiérarchie par la page de connexion : le retour arrière ne rouvre jamais un écran authentifié (EF004).</summary>
    public Task SwitchToLoginAsync() => MainThread.InvokeOnMainThreadAsync(() =>
    {
        if (MainWindow is { } window)
            window.Page = new NavigationPage(_services.GetRequiredService<Vue.LoginPage>());
    });

    public Task SwitchToMainAsync() => MainThread.InvokeOnMainThreadAsync(() =>
    {
        if (MainWindow is { } window) window.Page = _services.GetRequiredService<AppShell>();
    });

    public Task GoToAsync(string route, IDictionary<string, object>? parameters = null) =>
        MainThread.InvokeOnMainThreadAsync(() => parameters is null
            ? Shell.Current.GoToAsync(route)
            : Shell.Current.GoToAsync(route, new ShellNavigationQueryParameters(parameters)));

    public Task GoBackAsync() => MainThread.InvokeOnMainThreadAsync(() => Shell.Current.GoToAsync(".."));
}
