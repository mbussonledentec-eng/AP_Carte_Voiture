using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;

namespace APCommun.Services.Infrastructure;

/// <summary>
/// Client HTTP centralisé (13.1) : délais, authentification, sérialisation, traitement d'erreurs, corrélation (7.1).
/// - Un seul renouvellement de jeton par 401, sérialisé, sans boucle (EF003, REC15).
/// - Relances automatiques limitées aux GET ; les écritures ne sont rejouées que par l'appelant avec la même clé d'idempotence (RM006).
/// - Aucun jeton, mot de passe ni en-tête d'autorisation n'est journalisé (EF002, ENF008).
/// </summary>
public sealed class ApiClient : IApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;
    private readonly ISessionManager _session;
    private readonly ApiOptions _options;
    private readonly ILogger<ApiClient> _logger;
    private readonly SemaphoreSlim _refreshGate = new(1, 1);

    public ApiClient(HttpClient http, ISessionManager session, ApiOptions options, ILogger<ApiClient> logger)
    {
        _http = http; _session = session; _options = options; _logger = logger;
        if (_http.BaseAddress is null) _http.BaseAddress = options.BaseUri;
    }

    private sealed record RawResponse(HttpStatusCode Status, string Body, string? CorrelationId);

    public async Task<JsonElement> SendAsync(HttpMethod method, string path, object? body = null, string? idempotencyKey = null,
        bool authenticated = true, CancellationToken ct = default)
    {
        var correlationId = Guid.NewGuid().ToString("N");
        var maxAttempts = method == HttpMethod.Get ? 1 + Math.Max(0, _options.MaxGetRetries) : 1;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await SendWithAuthAsync(method, path, body, idempotencyKey, authenticated, correlationId, ct).ConfigureAwait(false);
            }
            catch (ApiException ex) when (attempt < maxAttempts && IsTransient(ex))
            {
                _logger.LogWarning("Échec transitoire {Kind} sur {Path} (tentative {Attempt}) [{CorrelationId}]", ex.Kind, PathOnly(path), attempt, correlationId);
                await Task.Delay(_options.RetryDelay * attempt, ct).ConfigureAwait(false);
            }
        }
    }

    private static bool IsTransient(ApiException ex) =>
        ex.Kind is ApiErrorKind.Network or ApiErrorKind.Timeout ||
        (ex.Kind == ApiErrorKind.Server && ex.StatusCode is 502 or 503 or 504);

    private async Task<JsonElement> SendWithAuthAsync(HttpMethod method, string path, object? body, string? idempotencyKey,
        bool authenticated, string correlationId, CancellationToken ct)
    {
        var token = authenticated ? _session.AccessToken : null;
        var raw = await SendOnceAsync(method, path, body, idempotencyKey, token, correlationId, ct).ConfigureAwait(false);

        if (raw.Status != HttpStatusCode.Unauthorized || !authenticated) return Finish(raw);

        // 401 : une seule tentative de renouvellement, sinon retour à la connexion (pas de boucle).
        if (!await RefreshCoreAsync(token, ct).ConfigureAwait(false))
        {
            await _session.ClearAsync(expired: true).ConfigureAwait(false);
            return Finish(raw);
        }

        raw = await SendOnceAsync(method, path, body, idempotencyKey, _session.AccessToken, correlationId, ct).ConfigureAwait(false);
        if (raw.Status == HttpStatusCode.Unauthorized) await _session.ClearAsync(expired: true).ConfigureAwait(false);
        return Finish(raw);
    }

    private async Task<RawResponse> SendOnceAsync(HttpMethod method, string path, object? body, string? idempotencyKey,
        string? token, string correlationId, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, new Uri(path.TrimStart('/'), UriKind.Relative));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.TryAddWithoutValidation(_options.CorrelationHeader, correlationId);
        if (!string.IsNullOrEmpty(idempotencyKey)) request.Headers.TryAddWithoutValidation(_options.IdempotencyHeader, idempotencyKey);
        if (!string.IsNullOrEmpty(token)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
            request.Content = new StringContent(JsonSerializer.Serialize(body, JsonOptions), Encoding.UTF8, "application/json");

        var watch = Stopwatch.StartNew();
        try
        {
            using var response = await _http.SendAsync(request, ct).ConfigureAwait(false);
            var text = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            string? serverCorrelation = null;
            if (response.Headers.TryGetValues(_options.CorrelationHeader, out var values)) serverCorrelation = values.FirstOrDefault();
            _logger.LogDebug("HTTP {Method} {Path} -> {Status} en {Elapsed} ms [{CorrelationId}]",
                method.Method, PathOnly(path), (int)response.StatusCode, watch.ElapsedMilliseconds, serverCorrelation ?? correlationId);
            return new RawResponse(response.StatusCode, text, serverCorrelation ?? correlationId);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new ApiException(ApiErrorKind.Timeout, "Délai dépassé", correlationId: correlationId);
        }
        catch (HttpRequestException ex)
        {
            throw new ApiException(ApiErrorKind.Network, "Erreur réseau", correlationId: correlationId, inner: ex);
        }
    }

    private static string PathOnly(string path) => path.Split('?')[0];

    private static JsonElement Finish(RawResponse raw)
    {
        var code = (int)raw.Status;
        if (code is < 200 or >= 300) throw ToException(raw);
        return Parse(raw.Body, raw);
    }

    private static JsonElement Parse(string body, RawResponse raw)
    {
        if (string.IsNullOrWhiteSpace(body)) return default;
        try
        {
            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.Clone();
        }
        catch (JsonException ex)
        {
            throw new ApiException(ApiErrorKind.InvalidResponse, "Réponse invalide", (int)raw.Status, correlationId: raw.CorrelationId, inner: ex);
        }
    }

    private static ApiException ToException(RawResponse raw)
    {
        var status = (int)raw.Status;
        var kind = status switch
        {
            400 or 422 => ApiErrorKind.Validation,
            401 => ApiErrorKind.Unauthorized,
            403 => ApiErrorKind.Forbidden,
            404 => ApiErrorKind.NotFound,
            409 => ApiErrorKind.Conflict,
            429 => ApiErrorKind.RateLimited,
            >= 500 => ApiErrorKind.Server,
            _ => ApiErrorKind.Unknown
        };

        string? code = null, message = null, correlation = raw.CorrelationId;
        var errors = new List<string>();
        try
        {
            using var doc = JsonDocument.Parse(raw.Body);
            var root = doc.RootElement;
            code = root.Str("code", "errorCode");
            message = root.Str("message", "detail", "title");
            correlation = root.Str("correlationId", "traceId") ?? correlation;
            var errs = root.Find("errors");
            if (errs is { ValueKind: JsonValueKind.Array } arr)
                foreach (var item in arr.EnumerateArray())
                    errors.Add(item.ValueKind == JsonValueKind.String ? item.GetString() ?? "" : item.GetRawText());
            else if (errs is { ValueKind: JsonValueKind.Object } obj)
                foreach (var prop in obj.EnumerateObject()) errors.Add(prop.Name);
        }
        catch (JsonException) { /* corps non JSON : on garde le statut HTTP seul */ }

        return new ApiException(kind, message ?? $"HTTP {status}", status, code, correlation, errors);
    }

    // ───────── Renouvellement de jeton ─────────
    public async Task<bool> RefreshSessionAsync(CancellationToken ct = default) =>
        await RefreshCoreAsync(_session.AccessToken, ct).ConfigureAwait(false);

    private async Task<bool> RefreshCoreAsync(string? failedToken, CancellationToken ct)
    {
        await _refreshGate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            // Un autre appel a déjà renouvelé le jeton pendant l'attente.
            if (!string.IsNullOrEmpty(failedToken) && !string.IsNullOrEmpty(_session.AccessToken) && _session.AccessToken != failedToken)
                return true;

            var refresh = _session.RefreshToken;
            if (string.IsNullOrEmpty(refresh)) return false;

            var raw = await SendOnceAsync(HttpMethod.Post, "auth/refresh", new RefreshRequest(refresh), null, null,
                Guid.NewGuid().ToString("N"), ct).ConfigureAwait(false);
            if ((int)raw.Status is < 200 or >= 300) return false;

            var tokens = ApiMapper.ToTokens(Parse(raw.Body, raw), DateTimeOffset.UtcNow);
            if (tokens is null) return false;
            await _session.SetTokensAsync(tokens.AccessToken, tokens.RefreshToken ?? refresh).ConfigureAwait(false);
            return true;
        }
        catch (ApiException) { return false; }
        finally { _refreshGate.Release(); }
    }
}
