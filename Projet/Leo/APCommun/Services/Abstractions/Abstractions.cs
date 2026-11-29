namespace APCommun.Services.Abstractions;

// ───────── Services de la plateforme (substituables dans les tests) ─────────
public interface IClock { DateTimeOffset UtcNow { get; } }

public interface IUiDispatcher { void Post(Action action); }

public interface ITicker
{
    event Action? Tick;
    void Start();
    void Stop();
}

public interface ISecureStore
{
    Task<string?> GetAsync(string key);
    Task SetAsync(string key, string value);
    void Remove(string key);
}

public interface IConnectivityMonitor
{
    bool IsOnline { get; }
    event Action<bool>? Changed;
}

public interface INavigationService
{
    Task SwitchToLoginAsync();
    Task SwitchToMainAsync();
    Task GoToAsync(string route, IDictionary<string, object>? parameters = null);
    Task GoBackAsync();
}

public interface IDialogService
{
    Task AlertAsync(string title, string message);
    Task<bool> ConfirmAsync(string title, string message, string accept, string cancel);
    Task<string?> PromptAsync(string title, string message, string accept, string cancel, string? placeholder = null, bool numeric = false);
    Task<int?> ChooseAsync(string title, IReadOnlyList<string> options, string cancel);
}

public interface IScreenLifecycle
{
    Task OnAppearingAsync();
    void OnDisappearing();
}

public interface IParameterReceiver { void ApplyParameters(IDictionary<string, object> parameters); }

// ───────── Erreurs d'API (section 7.1 : erreurs traitées séparément) ─────────
public enum ApiErrorKind { Network, Timeout, Unauthorized, Forbidden, NotFound, Validation, Conflict, RateLimited, Server, InvalidResponse, Unknown }

public sealed class ApiException : Exception
{
    public ApiException(ApiErrorKind kind, string message, int? statusCode = null, string? code = null,
        string? correlationId = null, IReadOnlyList<string>? errors = null, Exception? inner = null)
        : base(message, inner)
    {
        Kind = kind; StatusCode = statusCode; Code = code; CorrelationId = correlationId;
        ValidationErrors = errors ?? Array.Empty<string>();
    }

    public ApiErrorKind Kind { get; }
    public int? StatusCode { get; }
    public string? Code { get; }
    public string? CorrelationId { get; }
    public IReadOnlyList<string> ValidationErrors { get; }

    /// <summary>Le résultat côté serveur est inconnu : réseau, délai dépassé ou 5xx (section 7.3).</summary>
    public bool IsOutcomeUnknown => Kind is ApiErrorKind.Network or ApiErrorKind.Timeout or ApiErrorKind.Server;
}

// ───────── Accès API et session ─────────
public interface IApiClient
{
    Task<JsonElement> SendAsync(HttpMethod method, string path, object? body = null, string? idempotencyKey = null,
        bool authenticated = true, CancellationToken ct = default);

    Task<bool> RefreshSessionAsync(CancellationToken ct = default);
}

public static class ApiClientExtensions
{
    public static Task<JsonElement> GetAsync(this IApiClient client, string path, CancellationToken ct = default) =>
        client.SendAsync(HttpMethod.Get, path, ct: ct);
}

public sealed class SessionChangedEventArgs : EventArgs
{
    public SessionChangedEventArgs(bool isAuthenticated, bool expired) { IsAuthenticated = isAuthenticated; Expired = expired; }
    public bool IsAuthenticated { get; }
    public bool Expired { get; }
}

public interface ISessionManager
{
    string? AccessToken { get; }
    string? RefreshToken { get; }
    UserProfile? CurrentUser { get; }
    bool HasSession { get; }
    event EventHandler<SessionChangedEventArgs>? Changed;
    Task RestoreAsync();
    Task SetTokensAsync(string accessToken, string? refreshToken);
    Task SetUserAsync(UserProfile user);
    Task ClearAsync(bool expired = false);
}

public interface ICacheStore
{
    void SetScope(string? accountKey);
    T? Get<T>(string key) where T : class;
    void Set<T>(string key, T value) where T : class;
    void Clear();
}

// ───────── Temps réel ─────────
public interface IRealtimeClient
{
    RealtimeState State { get; }
    event Action<RealtimeState>? StateChanged;
    /// <summary>Levé après chaque connexion établie : les écrans resynchronisent alors leur état par REST (7.2).</summary>
    event Action? Reconnected;
    event Action<Quote>? QuoteUpdated;
    event Action<OfferUpdate>? OfferUpdated;
    event Action<ReservationUpdate>? ReservationUpdated;
    event Action<OrderExecuted>? OrderExecuted;
    event Action<GiftReceived>? GiftReceived;
    Task StartAsync(CancellationToken ct = default);
    Task StopAsync();
}

// ───────── Services applicatifs ─────────
public interface IAuthService
{
    Task LoginAsync(string username, string password, CancellationToken ct = default);
    Task RegisterAsync(string username, string displayName, string password, CancellationToken ct = default);
    Task<bool> RestoreSessionAsync(CancellationToken ct = default);
    Task<UserProfile?> RefreshProfileAsync(CancellationToken ct = default);
    Task LogoutAsync();
}

public interface ICatalogService
{
    Task<PagedResult<Card>> GetCardsAsync(CardQuery query, CancellationToken ct = default);
    PagedResult<Card>? TryGetCached(CardQuery query);
    Task<Card> GetCardAsync(Guid id, CancellationToken ct = default);
    Task<QuoteHistory> GetQuotesAsync(Guid cardId, int limit, CancellationToken ct = default);
    Task<IReadOnlyList<Offer>> GetOffersAsync(Guid cardId, CancellationToken ct = default);
}

public interface IMarketService
{
    Task<TransactionReceipt> BuyAsync(Guid offerId, string idempotencyKey, CancellationToken ct = default);
    Task<Offer> CreateOfferAsync(Guid copyId, decimal price, string idempotencyKey, CancellationToken ct = default);
    Task UpdateOfferAsync(Guid offerId, decimal price, CancellationToken ct = default);
    Task WithdrawOfferAsync(Guid offerId, CancellationToken ct = default);
    Task<Reservation> ReserveAsync(Guid offerId, string idempotencyKey, CancellationToken ct = default);
    Task CancelReservationAsync(Guid reservationId, CancellationToken ct = default);
    Reservation? GetKnownReservation(Guid offerId);
    void ForgetReservation(Guid offerId);
}

public interface IPortfolioService
{
    Task<Portfolio> GetPortfolioAsync(CancellationToken ct = default);
    Portfolio? TryGetCachedPortfolio();
    Task<PagedResult<TransactionRecord>> GetTransactionsAsync(int page, int pageSize, CancellationToken ct = default);
}

public interface IOrderService
{
    Task<IReadOnlyList<ConditionalOrder>> GetOrdersAsync(CancellationToken ct = default);
    Task<ConditionalOrder?> CreateAsync(NewOrder order, string idempotencyKey, CancellationToken ct = default);
    Task UpdateAsync(Guid orderId, decimal? threshold, DateTimeOffset? expiresAt, CancellationToken ct = default);
    Task CancelAsync(Guid orderId, CancellationToken ct = default);
}

public interface IGiftService
{
    Task<TransactionReceipt> GiftAsync(Guid copyId, string recipientUsername, string idempotencyKey, CancellationToken ct = default);
}

public interface INotificationService
{
    Task<IReadOnlyList<AppNotification>> GetAsync(CancellationToken ct = default);
    Task MarkReadAsync(Guid id, CancellationToken ct = default);
}
