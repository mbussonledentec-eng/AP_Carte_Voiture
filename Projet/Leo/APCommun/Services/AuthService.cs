using APCommun.Services.Infrastructure;

namespace APCommun.Services;

public sealed class AuthService : IAuthService
{
    private readonly IApiClient _api;
    private readonly ISessionManager _session;
    private readonly IClock _clock;

    public AuthService(IApiClient api, ISessionManager session, IClock clock)
    {
        _api = api; _session = session; _clock = clock;
    }

    public async Task LoginAsync(string username, string password, CancellationToken ct = default)
    {
        var json = await _api.SendAsync(HttpMethod.Post, "auth/login", new LoginRequest(username.Trim(), password),
            authenticated: false, ct: ct);
        var tokens = ApiMapper.ToTokens(json, _clock.UtcNow)
            ?? throw new ApiException(ApiErrorKind.InvalidResponse, "Jeton absent de la réponse de connexion");
        await _session.SetTokensAsync(tokens.AccessToken, tokens.RefreshToken);

        UserProfile profile;
        try
        {
            profile = ApiMapper.ToProfile(await _api.GetAsync("auth/me", ct), username.Trim());
        }
        catch (ApiException ex) when (ex.Kind != ApiErrorKind.Unauthorized)
        {
            // Profil indisponible : la session reste valable avec le pseudonyme saisi.
            profile = ApiMapper.ToProfile(json, username.Trim());
        }
        await _session.SetUserAsync(profile);
    }

    public async Task RegisterAsync(string username, string displayName, string password, CancellationToken ct = default)
    {
        await _api.SendAsync(HttpMethod.Post, "auth/register",
            new RegisterRequest(username.Trim(), displayName.Trim(), password), authenticated: false, ct: ct);
        await LoginAsync(username, password, ct);
    }

    public async Task<bool> RestoreSessionAsync(CancellationToken ct = default)
    {
        await _session.RestoreAsync();
        if (!_session.HasSession) return false;
        try
        {
            var profile = ApiMapper.ToProfile(await _api.GetAsync("auth/me", ct), _session.CurrentUser?.Username);
            await _session.SetUserAsync(profile);
            return true;
        }
        catch (ApiException ex) when (ex.IsOutcomeUnknown && _session.CurrentUser is not null)
        {
            // Hors ligne au démarrage : on restaure la session avec le profil conservé.
            await _session.SetUserAsync(_session.CurrentUser);
            return true;
        }
        catch (ApiException)
        {
            await _session.ClearAsync();
            return false;
        }
    }

    public async Task<UserProfile?> RefreshProfileAsync(CancellationToken ct = default) =>
        ApiMapper.ToProfile(await _api.GetAsync("auth/me", ct), _session.CurrentUser?.Username);

    public Task LogoutAsync() => _session.ClearAsync();
}
