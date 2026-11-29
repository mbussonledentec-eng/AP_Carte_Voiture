using APCommun.Services.Infrastructure;

namespace APCommun.Tests.Infrastructure;

/// <summary>Couvre EF002–EF004, EF036, ENF005–ENF007, RM006 : client HTTP centralisé, renouvellement unique, réessais, erreurs.</summary>
public class ApiClientTests
{
    private sealed class Rig
    {
        public StubHandler Handler { get; }
        public SessionManager Session { get; }
        public ListLogger<ApiClient> Log { get; } = new();
        public ApiClient Api { get; }
        public List<SessionChangedEventArgs> Changes { get; } = new();

        public Rig(Func<StubHandler.Seen, int, HttpResponseMessage> respond, bool signedIn = true)
        {
            Handler = new StubHandler(respond);
            Session = new SessionManager(new FakeSecureStore(), new InMemoryCacheStore());
            Session.Changed += (_, e) => Changes.Add(e);
            var options = new ApiOptions { BaseUrl = "https://example.test/", RetryDelayMs = 1, MaxGetRetries = 1 };
            Api = new ApiClient(new HttpClient(Handler) { BaseAddress = options.BaseUri }, Session, options, Log);
            if (signedIn) Session.SetTokensAsync("ACCESS-SECRET", "REFRESH-SECRET").GetAwaiter().GetResult();
        }
    }

    private static HttpResponseMessage Ok(string json = "{}") => StubHandler.Json(200, json);

    [Fact]
    public async Task Request_carries_bearer_token_and_correlation_id()
    {
        var rig = new Rig((_, _) => Ok());
        await rig.Api.GetAsync("cards");
        var seen = Assert.Single(rig.Handler.Requests);
        Assert.Equal("Bearer ACCESS-SECRET", seen.Authorization);
        Assert.False(string.IsNullOrWhiteSpace(seen.CorrelationId));
    }

    [Fact]
    public async Task Unauthorized_triggers_exactly_one_refresh_then_replays_the_request()
    {
        var rig = new Rig((r, i) => r.Path == "auth/refresh"
            ? Ok("""{"accessToken":"NEW","refreshToken":"R2"}""")
            : r.Authorization == "Bearer NEW" ? Ok("""{"ok":true}""") : StubHandler.Json(401, "{}"));

        var result = await rig.Api.GetAsync("cards");

        Assert.True(result.GetProperty("ok").GetBoolean());
        Assert.Equal(3, rig.Handler.Requests.Count);              // 401, refresh, rejeu
        Assert.Equal("auth/refresh", rig.Handler.Requests[1].Path);
        Assert.Equal("NEW", rig.Session.AccessToken);
    }

    [Fact]
    public async Task Failed_refresh_ends_the_session_without_looping()
    {
        var rig = new Rig((_, _) => StubHandler.Json(401, "{}"));

        var ex = await Assert.ThrowsAsync<ApiException>(() => rig.Api.GetAsync("cards"));

        Assert.Equal(ApiErrorKind.Unauthorized, ex.Kind);
        Assert.Equal(2, rig.Handler.Requests.Count);              // requête + une seule tentative de refresh
        Assert.False(rig.Session.HasSession);
        var change = Assert.Single(rig.Changes);
        Assert.False(change.IsAuthenticated);
        Assert.True(change.Expired);
    }

    [Fact]
    public async Task Second_unauthorized_after_a_successful_refresh_logs_out_without_second_refresh()
    {
        var rig = new Rig((r, _) => r.Path == "auth/refresh" ? Ok("""{"accessToken":"NEW"}""") : StubHandler.Json(401, "{}"));

        await Assert.ThrowsAsync<ApiException>(() => rig.Api.GetAsync("cards"));

        Assert.Equal(3, rig.Handler.Requests.Count);
        Assert.Equal(1, rig.Handler.Requests.Count(r => r.Path == "auth/refresh"));
        Assert.False(rig.Session.HasSession);
    }

    [Fact]
    public async Task Concurrent_unauthorized_responses_share_a_single_refresh()
    {
        var rig = new Rig((r, _) => r.Path == "auth/refresh"
            ? Ok("""{"accessToken":"NEW","refreshToken":"R2"}""")
            : r.Authorization == "Bearer NEW" ? Ok() : StubHandler.Json(401, "{}"));

        await Task.WhenAll(rig.Api.GetAsync("cards"), rig.Api.GetAsync("portfolio"), rig.Api.GetAsync("orders"));

        Assert.Equal(1, rig.Handler.Requests.Count(r => r.Path == "auth/refresh"));
    }

    [Fact]
    public async Task Get_is_retried_once_on_transient_server_error()
    {
        var rig = new Rig((_, i) => i == 0 ? StubHandler.Json(503, "{}") : Ok("""{"ok":true}"""));
        var result = await rig.Api.GetAsync("cards");
        Assert.True(result.GetProperty("ok").GetBoolean());
        Assert.Equal(2, rig.Handler.Requests.Count);
    }

    [Fact]
    public async Task Get_gives_up_after_the_single_retry()
    {
        var rig = new Rig((_, _) => StubHandler.Json(503, "{}"));
        var ex = await Assert.ThrowsAsync<ApiException>(() => rig.Api.GetAsync("cards"));
        Assert.Equal(ApiErrorKind.Server, ex.Kind);
        Assert.Equal(2, rig.Handler.Requests.Count);
    }

    [Fact]
    public async Task Write_is_never_retried_automatically()
    {
        var rig = new Rig((_, _) => StubHandler.Json(503, "{}"));
        var ex = await Assert.ThrowsAsync<ApiException>(() => rig.Api.SendAsync(HttpMethod.Post, "offers/1/buy", new { }, "key-1"));
        Assert.Single(rig.Handler.Requests);
        Assert.True(ex.IsOutcomeUnknown);                         // le résultat est inconnu : l'écran doit relire l'état serveur
    }

    [Fact]
    public async Task Idempotency_key_is_sent_on_writes()
    {
        var rig = new Rig((_, _) => Ok());
        await rig.Api.SendAsync(HttpMethod.Post, "offers/1/buy", new { }, "key-42");
        Assert.Equal("key-42", rig.Handler.Requests[0].IdempotencyKey);
    }

    [Theory]
    [InlineData(400, ApiErrorKind.Validation)]
    [InlineData(401, ApiErrorKind.Unauthorized)]
    [InlineData(403, ApiErrorKind.Forbidden)]
    [InlineData(404, ApiErrorKind.NotFound)]
    [InlineData(409, ApiErrorKind.Conflict)]
    [InlineData(422, ApiErrorKind.Validation)]
    [InlineData(429, ApiErrorKind.RateLimited)]
    [InlineData(500, ApiErrorKind.Server)]
    public async Task Http_status_is_mapped_to_a_distinct_error_kind(int status, ApiErrorKind expected)
    {
        var rig = new Rig((_, _) => StubHandler.Json(status, "{}"), signedIn: false);
        // POST : aucun réessai ; session absente : pas de refresh
        var ex = await Assert.ThrowsAsync<ApiException>(() => rig.Api.SendAsync(HttpMethod.Post, "x", new { }, null, authenticated: false));
        Assert.Equal(expected, ex.Kind);
        Assert.Equal(status, ex.StatusCode);
    }

    [Fact]
    public async Task Business_code_and_correlation_id_are_extracted_from_the_error_body()
    {
        var rig = new Rig((_, _) => StubHandler.Json(409, """{"code":"OfferNotAvailable","message":"gone","correlationId":"abc-123"}"""));
        var ex = await Assert.ThrowsAsync<ApiException>(() => rig.Api.SendAsync(HttpMethod.Post, "x", new { }, "k"));
        Assert.Equal("OfferNotAvailable", ex.Code);
        Assert.Equal("abc-123", ex.CorrelationId);
    }

    [Fact]
    public async Task Timeout_is_reported_as_timeout_not_as_cancellation()
    {
        var rig = new Rig((_, _) => throw new TaskCanceledException("timeout"));
        var ex = await Assert.ThrowsAsync<ApiException>(() => rig.Api.SendAsync(HttpMethod.Post, "x", new { }, "k"));
        Assert.Equal(ApiErrorKind.Timeout, ex.Kind);
        Assert.True(ex.IsOutcomeUnknown);
    }

    [Fact]
    public async Task Network_failure_is_reported_as_network_error()
    {
        var rig = new Rig((_, _) => throw new HttpRequestException("down"));
        var ex = await Assert.ThrowsAsync<ApiException>(() => rig.Api.SendAsync(HttpMethod.Post, "x", new { }, "k"));
        Assert.Equal(ApiErrorKind.Network, ex.Kind);
    }

    [Fact]
    public async Task Caller_cancellation_propagates_and_is_not_confused_with_a_timeout()
    {
        using var cts = new CancellationTokenSource();
        var rig = new Rig((_, _) => throw new TaskCanceledException("cancelled"));
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => rig.Api.SendAsync(HttpMethod.Get, "cards", ct: cts.Token));
    }

    [Fact]
    public async Task Logs_never_contain_tokens_or_passwords()
    {
        var rig = new Rig((r, _) => r.Path == "auth/refresh"
            ? Ok("""{"accessToken":"NEW-SECRET","refreshToken":"R2-SECRET"}""")
            : r.Authorization == "Bearer NEW-SECRET" ? Ok() : StubHandler.Json(401, "{}"));

        await rig.Api.GetAsync("cards");
        await rig.Api.SendAsync(HttpMethod.Post, "auth/login", new { username = "u", password = "pw-secret-123" }, authenticated: false);

        var logs = rig.Log.All();
        foreach (var secret in new[] { "ACCESS-SECRET", "REFRESH-SECRET", "NEW-SECRET", "R2-SECRET", "pw-secret-123" })
            Assert.DoesNotContain(secret, logs);
    }

    [Fact]
    public async Task Invalid_json_response_is_reported_as_invalid_response()
    {
        var rig = new Rig((_, _) => StubHandler.Json(200, "<html>oops"));
        var ex = await Assert.ThrowsAsync<ApiException>(() => rig.Api.SendAsync(HttpMethod.Post, "x", new { }, "k"));
        Assert.Equal(ApiErrorKind.InvalidResponse, ex.Kind);
    }
}
