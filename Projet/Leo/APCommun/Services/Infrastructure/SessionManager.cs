namespace APCommun.Services.Infrastructure;

/// <summary>
/// Session utilisateur. Les jetons ne sont écrits que dans le stockage sécurisé de la plateforme (EF002, section 12).
/// À la déconnexion ou à l'expiration : jetons supprimés et cache privé vidé (EF004).
/// </summary>
public sealed class SessionManager : ISessionManager
{
    private const string AccessKey = "cartes.access";
    private const string RefreshKey = "cartes.refresh";
    private const string UserKey = "cartes.user";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly ISecureStore _store;
    private readonly ICacheStore _cache;

    public SessionManager(ISecureStore store, ICacheStore cache) { _store = store; _cache = cache; }

    public string? AccessToken { get; private set; }
    public string? RefreshToken { get; private set; }
    public UserProfile? CurrentUser { get; private set; }
    public bool HasSession => !string.IsNullOrEmpty(AccessToken) || !string.IsNullOrEmpty(RefreshToken);
    public event EventHandler<SessionChangedEventArgs>? Changed;

    public async Task RestoreAsync()
    {
        AccessToken = await _store.GetAsync(AccessKey).ConfigureAwait(false);
        RefreshToken = await _store.GetAsync(RefreshKey).ConfigureAwait(false);
        var userJson = await _store.GetAsync(UserKey).ConfigureAwait(false);
        if (!string.IsNullOrEmpty(userJson))
        {
            try { CurrentUser = JsonSerializer.Deserialize<UserProfile>(userJson, Json); }
            catch (JsonException) { CurrentUser = null; }
        }
        _cache.SetScope(CurrentUser?.Username);
    }

    public async Task SetTokensAsync(string accessToken, string? refreshToken)
    {
        AccessToken = accessToken;
        if (refreshToken is not null) RefreshToken = refreshToken;
        await _store.SetAsync(AccessKey, accessToken).ConfigureAwait(false);
        if (RefreshToken is not null) await _store.SetAsync(RefreshKey, RefreshToken).ConfigureAwait(false);
    }

    public async Task SetUserAsync(UserProfile user)
    {
        CurrentUser = user;
        _cache.SetScope(user.Username);
        await _store.SetAsync(UserKey, JsonSerializer.Serialize(user, Json)).ConfigureAwait(false);
        Changed?.Invoke(this, new SessionChangedEventArgs(true, false));
    }

    public Task ClearAsync(bool expired = false)
    {
        // Garde anti-répétition : plusieurs 401 simultanés ne déclenchent qu'une seule déconnexion.
        if (!HasSession && CurrentUser is null) return Task.CompletedTask;
        AccessToken = null; RefreshToken = null; CurrentUser = null;
        _store.Remove(AccessKey); _store.Remove(RefreshKey); _store.Remove(UserKey);
        _cache.Clear();
        _cache.SetScope(null);
        Changed?.Invoke(this, new SessionChangedEventArgs(false, expired));
        return Task.CompletedTask;
    }
}
