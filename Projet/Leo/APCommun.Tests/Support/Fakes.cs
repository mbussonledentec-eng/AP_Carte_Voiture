using Microsoft.Extensions.Logging;

namespace APCommun.Tests.Support;

public sealed class FakeSecureStore : ISecureStore
{
    public Dictionary<string, string> Items { get; } = new();
    public Task<string?> GetAsync(string key) => Task.FromResult(Items.TryGetValue(key, out var v) ? v : null);
    public Task SetAsync(string key, string value) { Items[key] = value; return Task.CompletedTask; }
    public void Remove(string key) => Items.Remove(key);
}

/// <summary>Exécute immédiatement : les tests n'ont pas de fil d'interface.</summary>
public sealed class ImmediateDispatcher : IUiDispatcher { public void Post(Action action) => action(); }

public sealed class FakeConnectivity : IConnectivityMonitor
{
    public bool IsOnline { get; set; } = true;
    public event Action<bool>? Changed;
    public void Raise(bool online) { IsOnline = online; Changed?.Invoke(online); }
}

public sealed class FakeClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);
}

public sealed class FakeTicker : ITicker
{
    public bool Running { get; private set; }
    public event Action? Tick;
    public void Start() => Running = true;
    public void Stop() => Running = false;
    public void Raise() => Tick?.Invoke();
}

public sealed class FakeNavigation : INavigationService
{
    public List<string> Calls { get; } = new();
    public List<(string Route, IDictionary<string, object>? Parameters)> Routes { get; } = new();
    public Task SwitchToLoginAsync() { Calls.Add("login"); return Task.CompletedTask; }
    public Task SwitchToMainAsync() { Calls.Add("main"); return Task.CompletedTask; }
    public Task GoToAsync(string route, IDictionary<string, object>? parameters = null) { Calls.Add("goto:" + route); Routes.Add((route, parameters)); return Task.CompletedTask; }
    public Task GoBackAsync() { Calls.Add("back"); return Task.CompletedTask; }
}

public sealed class FakeDialogs : IDialogService
{
    public bool ConfirmAnswer { get; set; } = true;
    public Queue<string?> PromptAnswers { get; } = new();
    public List<(string Title, string Message)> Alerts { get; } = new();
    public int ConfirmCount { get; private set; }

    public Task AlertAsync(string title, string message) { Alerts.Add((title, message)); return Task.CompletedTask; }
    public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel) { ConfirmCount++; return Task.FromResult(ConfirmAnswer); }
    public Task<string?> PromptAsync(string title, string message, string accept, string cancel, string? placeholder = null, bool numeric = false) =>
        Task.FromResult(PromptAnswers.Count > 0 ? PromptAnswers.Dequeue() : null);
    public Task<int?> ChooseAsync(string title, IReadOnlyList<string> options, string cancel) => Task.FromResult<int?>(null);
}

public sealed class FakeRealtime : IRealtimeClient
{
    private RealtimeState _state = RealtimeState.Connected;
    public RealtimeState State { get => _state; set { _state = value; StateChanged?.Invoke(value); } }
    public event Action<RealtimeState>? StateChanged;
    public event Action? Reconnected;
    public event Action<Quote>? QuoteUpdated;
    public event Action<OfferUpdate>? OfferUpdated;
    public event Action<ReservationUpdate>? ReservationUpdated;
    public event Action<OrderExecuted>? OrderExecuted;
    public event Action<GiftReceived>? GiftReceived;

    public int QuoteSubscribers => QuoteUpdated?.GetInvocationList().Length ?? 0;
    public int StartCount { get; private set; }
    public int StopCount { get; private set; }

    public void RaiseQuote(Quote q) => QuoteUpdated?.Invoke(q);
    public void RaiseOffer(OfferUpdate o) => OfferUpdated?.Invoke(o);
    public void RaiseReservation(ReservationUpdate r) => ReservationUpdated?.Invoke(r);
    public void RaiseOrderExecuted(OrderExecuted e) => OrderExecuted?.Invoke(e);
    public void RaiseGift(GiftReceived g) => GiftReceived?.Invoke(g);
    public void RaiseReconnected() => Reconnected?.Invoke();

    public Task StartAsync(CancellationToken ct = default) { StartCount++; return Task.CompletedTask; }
    public Task StopAsync() { StopCount++; return Task.CompletedTask; }
}

/// <summary>Journal en mémoire : permet de vérifier qu'aucun jeton ni mot de passe n'est consigné (section 12).</summary>
public sealed class ListLogger<T> : ILogger<T>
{
    public List<string> Lines { get; } = new();
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => true;
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        lock (Lines) Lines.Add(formatter(state, exception) + (exception is null ? "" : " | " + exception));
    }
    public string All() { lock (Lines) return string.Join("\n", Lines); }
}

/// <summary>Gestionnaire HTTP scripté : enregistre chaque requête et répond selon une fonction.</summary>
public sealed class StubHandler : HttpMessageHandler
{
    public sealed record Seen(HttpMethod Method, string Path, string? Authorization, string? IdempotencyKey, string? CorrelationId, string? Body);

    private readonly Func<Seen, int, HttpResponseMessage> _respond;
    private readonly object _lock = new();
    private int _count;
    public List<Seen> Requests { get; } = new();

    public StubHandler(Func<Seen, int, HttpResponseMessage> respond) { _respond = respond; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        request.Headers.TryGetValues("Idempotency-Key", out var idem);
        request.Headers.TryGetValues("X-Correlation-Id", out var corr);
        var seen = new Seen(request.Method, request.RequestUri!.ToString().TrimStart('/').Split('?')[0],
            request.Headers.Authorization?.ToString(), idem?.FirstOrDefault(), corr?.FirstOrDefault(), body);
        int index;
        lock (_lock) { Requests.Add(seen); index = _count++; }
        return _respond(seen, index);
    }

    public static HttpResponseMessage Json(int status, string json) =>
        new((HttpStatusCode)status) { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") };
}

public static class Waiter
{
    public static async Task UntilAsync(Func<bool> condition, int timeoutMs = 3000)
    {
        var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (!condition())
        {
            if (DateTime.UtcNow > until) throw new TimeoutException("Condition non atteinte dans le délai.");
            await Task.Delay(5);
        }
    }
}
