using CommunityToolkit.Mvvm.ComponentModel;

namespace APCommun.VueModeles;

/// <summary>
/// Base des écrans de données : états explicites Loading / Content / Empty / Error / Offline (13.1, UX002),
/// indicateur de connexion temps réel, abonnements limités à la durée d'affichage de l'écran (ENF010).
/// </summary>
public abstract partial class ViewModelBase : ObservableObject, IScreenLifecycle
{
    private bool _active;

    protected ViewModelBase(ScreenServices services) { Services = services; }

    protected ScreenServices Services { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLoading), nameof(IsContent), nameof(IsEmpty), nameof(IsError), nameof(IsOffline))]
    private ScreenState _state = ScreenState.Loading;

    [ObservableProperty] private string _errorTitle = "";
    [ObservableProperty] private string _errorMessage = "";
    [ObservableProperty] private string _errorAction = "";
    [ObservableProperty] private string _bannerMessage = "";
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private bool _isOnline = true;
    [ObservableProperty] private RealtimeState _realtimeState = RealtimeState.Disconnected;

    public bool IsLoading => State == ScreenState.Loading;
    public bool IsContent => State == ScreenState.Content;
    public bool IsEmpty => State == ScreenState.Empty;
    public bool IsError => State == ScreenState.Error;
    public bool IsOffline => State == ScreenState.Offline;
    public bool HasBanner => !string.IsNullOrEmpty(BannerMessage);

    public bool IsRealtimeLive => RealtimeState == RealtimeState.Connected;
    public string RealtimeText => RealtimeState switch
    {
        RealtimeState.Connected => Strings.Get("Realtime.Connected"),
        RealtimeState.Connecting => Strings.Get("Realtime.Connecting"),
        RealtimeState.Reconnecting => Strings.Get("Realtime.Reconnecting"),
        RealtimeState.Stopped => Strings.Get("Realtime.Stopped"),
        _ => Strings.Get("Realtime.Disconnected")
    };
    public string RealtimeSymbol => IsRealtimeLive ? "●" : "○";

    partial void OnBannerMessageChanged(string value) => OnPropertyChanged(nameof(HasBanner));
    partial void OnRealtimeStateChanged(RealtimeState value)
    {
        OnPropertyChanged(nameof(IsRealtimeLive));
        OnPropertyChanged(nameof(RealtimeText));
        OnPropertyChanged(nameof(RealtimeSymbol));
        OnRealtimeStateChangedCore(value);
    }

    // ───────── Cycle de vie ─────────
    public async Task OnAppearingAsync()
    {
        if (!_active)
        {
            _active = true;
            IsOnline = Services.Connectivity.IsOnline;
            RealtimeState = Services.Realtime.State;
            Services.Connectivity.Changed += OnConnectivityChanged;
            Services.Realtime.StateChanged += HandleRealtimeStateChanged;
            Services.Realtime.Reconnected += OnRealtimeReconnected;
            Subscribe();
        }
        await OnAppearedAsync();
    }

    public void OnDisappearing()
    {
        if (!_active) return;
        _active = false;
        Services.Connectivity.Changed -= OnConnectivityChanged;
        Services.Realtime.StateChanged -= HandleRealtimeStateChanged;
        Services.Realtime.Reconnected -= OnRealtimeReconnected;
        Unsubscribe();
        OnDisappeared();
    }

    protected bool IsActive => _active;

    protected virtual Task OnAppearedAsync() => Task.CompletedTask;
    protected virtual void OnDisappeared() { }
    /// <summary>Abonnements propres à l'écran (événements temps réel), posés à l'affichage.</summary>
    protected virtual void Subscribe() { }
    protected virtual void Unsubscribe() { }
    protected virtual void OnRealtimeStateChangedCore(RealtimeState state) { }
    /// <summary>Après (re)connexion du flux : recharger l'état de référence par REST avant de reprendre les événements (7.2).</summary>
    protected virtual Task ResynchronizeAsync() => Task.CompletedTask;
    protected virtual void OnConnectivityRestored() { }

    private void OnConnectivityChanged(bool online) => Services.Dispatcher.Post(() =>
    {
        IsOnline = online;
        if (online) OnConnectivityRestored();
    });

    private void HandleRealtimeStateChanged(RealtimeState state) => Services.Dispatcher.Post(() => RealtimeState = state);

    private void OnRealtimeReconnected() => Services.Dispatcher.Post(() => _ = SafeResynchronizeAsync());

    private async Task SafeResynchronizeAsync()
    {
        try { await ResynchronizeAsync(); }
        catch (Exception) { /* la resynchronisation est opportuniste : l'état courant reste affiché */ }
    }

    // ───────── Gestion des états et des erreurs ─────────
    protected void SetContent() { State = ScreenState.Content; BannerMessage = ""; }

    protected void SetEmpty() { State = ScreenState.Empty; BannerMessage = ""; }

    /// <summary>
    /// Erreur de chargement : sans données déjà affichées, bascule vers Offline ou Error ; avec des données,
    /// conserve le contenu et affiche un bandeau (dernière valeur connue, jamais présentée comme en direct).
    /// </summary>
    protected void SetLoadError(Exception ex, bool hasContent)
    {
        var info = ErrorCatalog.Describe(ex);
        var offline = ex is ApiException { Kind: ApiErrorKind.Network } || !Services.Connectivity.IsOnline;
        if (hasContent)
        {
            State = ScreenState.Content;
            BannerMessage = offline ? Strings.Get("State.Offline") : info.Message;
            return;
        }
        if (offline)
        {
            State = ScreenState.Offline;
            ErrorTitle = Strings.Get("State.Offline");
            ErrorMessage = Strings.Get("State.OfflineEmpty");
        }
        else
        {
            State = ScreenState.Error;
            ErrorTitle = info.Title;
            ErrorMessage = info.Message;
        }
        ErrorAction = Strings.Get("State.Retry");
    }

    /// <summary>Erreur d'action utilisateur : message explicite et action de reprise, sans jamais afficher le message technique (EF036).</summary>
    protected Task ShowActionErrorAsync(Exception ex)
    {
        var info = ErrorCatalog.Describe(ex);
        return Services.Dialogs.AlertAsync(info.Title, $"{info.Message}\n\n{info.RecoveryAction}.");
    }

    protected static bool IsCancellation(Exception ex) => ex is OperationCanceledException;
}
