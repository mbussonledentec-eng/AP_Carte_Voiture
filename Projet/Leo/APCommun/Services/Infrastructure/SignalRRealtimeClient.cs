using System.Net;
using Microsoft.AspNetCore.SignalR.Client;

namespace APCommun.Services.Infrastructure;

/// <summary>
/// Client temps réel SignalR (7.2) : connexion après authentification, reconnexion avec temporisation progressive,
/// état explicite (Déconnectée, Connexion, Connectée, Reconnexion, Arrêtée). Après chaque connexion, l'événement
/// <see cref="Reconnected"/> demande aux écrans de recharger leur état de référence par REST.
/// </summary>
public sealed class SignalRRealtimeClient : IRealtimeClient
{
    private static readonly TimeSpan[] Backoff =
    {
        TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(30)
    };

    private readonly ApiOptions _options;
    private readonly ISessionManager _session;
    private readonly IApiClient _api;
    private readonly ILogger<SignalRRealtimeClient> _logger;
    private readonly object _gate = new();
    private CancellationTokenSource? _loopCts;
    private HubConnection? _connection;

    public SignalRRealtimeClient(ApiOptions options, ISessionManager session, IApiClient api, ILogger<SignalRRealtimeClient> logger)
    {
        _options = options; _session = session; _api = api; _logger = logger;
    }

    public RealtimeState State { get; private set; } = RealtimeState.Disconnected;
    public event Action<RealtimeState>? StateChanged;
    public event Action? Reconnected;
    public event Action<Quote>? QuoteUpdated;
    public event Action<OfferUpdate>? OfferUpdated;
    public event Action<ReservationUpdate>? ReservationUpdated;
    public event Action<OrderExecuted>? OrderExecuted;
    public event Action<GiftReceived>? GiftReceived;

    public Task StartAsync(CancellationToken ct = default)
    {
        lock (_gate)
        {
            if (_loopCts is { IsCancellationRequested: false }) return Task.CompletedTask; // déjà en cours : pas de doublon d'abonnement
            _loopCts = new CancellationTokenSource();
            _ = RunAsync(_loopCts.Token);
        }
        return Task.CompletedTask;
    }

    public async Task StopAsync()
    {
        HubConnection? connection;
        lock (_gate)
        {
            _loopCts?.Cancel();
            _loopCts = null;
            connection = _connection;
            _connection = null;
        }
        if (connection is not null)
        {
            try { await connection.DisposeAsync().ConfigureAwait(false); } catch (Exception) { /* arrêt volontaire */ }
        }
        SetState(RealtimeState.Stopped);
    }

    private async Task RunAsync(CancellationToken ct)
    {
        var attempt = 0;
        var first = true;
        while (!ct.IsCancellationRequested)
        {
            SetState(first ? RealtimeState.Connecting : RealtimeState.Reconnecting);
            HubConnection? connection = null;
            try
            {
                connection = BuildConnection();
                var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                connection.Closed += _ => { closed.TrySetResult(); return Task.CompletedTask; };

                await connection.StartAsync(ct).ConfigureAwait(false);
                lock (_gate) _connection = connection;
                attempt = 0; first = false;
                SetState(RealtimeState.Connected);
                try { Reconnected?.Invoke(); } catch (Exception ex) { _logger.LogWarning(ex, "Erreur dans un abonné Reconnected"); }

                using (ct.Register(() => closed.TrySetResult())) await closed.Task.ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                _logger.LogWarning("Connexion temps réel impossible ({Type}), nouvelle tentative", ex.GetType().Name);
                if (ex is HttpRequestException { StatusCode: HttpStatusCode.Unauthorized })
                {
                    try { await _api.RefreshSessionAsync(ct).ConfigureAwait(false); } catch (Exception) { /* géré par la session */ }
                }
            }
            finally
            {
                if (connection is not null)
                {
                    lock (_gate) { if (ReferenceEquals(_connection, connection)) _connection = null; }
                    try { await connection.DisposeAsync().ConfigureAwait(false); } catch (Exception) { }
                }
            }

            if (ct.IsCancellationRequested) break;
            SetState(RealtimeState.Reconnecting);
            var delay = Backoff[Math.Min(attempt, Backoff.Length - 1)] + TimeSpan.FromMilliseconds(Random.Shared.Next(0, 500));
            attempt++;
            try { await Task.Delay(delay, ct).ConfigureAwait(false); } catch (OperationCanceledException) { break; }
        }
    }

    private HubConnection BuildConnection()
    {
        var connection = new HubConnectionBuilder()
            .WithUrl(_options.HubUri, o => o.AccessTokenProvider = () => Task.FromResult<string?>(_session.AccessToken))
            .Build();

        Register(connection, new[] { "quote.updated", "QuoteUpdated" }, e =>
        {
            var q = ApiMapper.ToQuote(e, null, DateTimeOffset.UtcNow);
            if (q is not null && q.CardId != Guid.Empty) QuoteUpdated?.Invoke(q);
        });
        Register(connection, new[] { "offer.updated", "OfferUpdated" }, e =>
        {
            var u = ApiMapper.ToOfferUpdate(e);
            if (u is not null) OfferUpdated?.Invoke(u);
        });
        Register(connection, new[] { "reservation.updated", "ReservationUpdated" }, e =>
        {
            var u = ApiMapper.ToReservationUpdate(e);
            if (u is not null) ReservationUpdated?.Invoke(u);
        });
        Register(connection, new[] { "order.executed", "OrderExecuted" }, e =>
        {
            var u = ApiMapper.ToOrderExecuted(e);
            if (u is not null) OrderExecuted?.Invoke(u);
        });
        Register(connection, new[] { "gift.received", "GiftReceived" }, e => GiftReceived?.Invoke(ApiMapper.ToGiftReceived(e)));
        return connection;
    }

    private void Register(HubConnection connection, string[] names, Action<JsonElement> handle)
    {
        foreach (var name in names)
        {
            connection.On<JsonElement>(name, payload =>
            {
                // Une charge utile invalide ne doit jamais interrompre l'application (ENF005).
                try { handle(payload); }
                catch (Exception ex) { _logger.LogWarning(ex, "Événement temps réel {Name} ignoré", name); }
            });
        }
    }

    private void SetState(RealtimeState state)
    {
        if (State == state) return;
        State = state;
        _logger.LogInformation("Temps réel : {State}", state);
        try { StateChanged?.Invoke(state); } catch (Exception ex) { _logger.LogWarning(ex, "Erreur dans un abonné StateChanged"); }
    }
}
