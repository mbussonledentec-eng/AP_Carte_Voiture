using System.Collections.Concurrent;
using APCommun.Services.Infrastructure;

namespace APCommun.Services;

/// <summary>Achat, vente, réservation. Le serveur décide ; le client transmet l'intention avec une clé d'idempotence (RM005, RM006).</summary>
public sealed class MarketService : IMarketService
{
    private static readonly HttpMethod Patch = new("PATCH");

    private readonly IApiClient _api;
    private readonly IClock _clock;
    private readonly ApiOptions _options;
    private readonly ConcurrentDictionary<Guid, Reservation> _reservations = new();

    public MarketService(IApiClient api, IClock clock, ApiOptions options) { _api = api; _clock = clock; _options = options; }

    public async Task<TransactionReceipt> BuyAsync(Guid offerId, string idempotencyKey, CancellationToken ct = default) =>
        ApiMapper.ToReceipt(await _api.SendAsync(HttpMethod.Post, "orders/buy", new BuyRequest(offerId), idempotencyKey, ct: ct));

    public async Task<Offer> CreateOfferAsync(Guid copyId, decimal price, string idempotencyKey, CancellationToken ct = default)
    {
        var json = await _api.SendAsync(HttpMethod.Post, "offers", new CreateOfferRequest(copyId, price), idempotencyKey, ct: ct);
        return ApiMapper.ToOffer(json.Obj("offer") ?? json);
    }

    public Task UpdateOfferAsync(Guid offerId, decimal price, CancellationToken ct = default) =>
        _api.SendAsync(Patch, $"offers/{offerId}", new UpdateOfferRequest(price), ct: ct);

    public Task WithdrawOfferAsync(Guid offerId, CancellationToken ct = default) =>
        _api.SendAsync(HttpMethod.Delete, $"offers/{offerId}", ct: ct);

    public async Task<Reservation> ReserveAsync(Guid offerId, string idempotencyKey, CancellationToken ct = default)
    {
        var json = await _api.SendAsync(HttpMethod.Post, $"offers/{offerId}/reservations",
            new CreateReservationRequest(_options.ReservationMinutes), idempotencyKey, ct: ct);
        var r = ApiMapper.ToReservation(json, offerId);
        // Expiration absente de la réponse : on retient la durée demandée (hypothèse documentée).
        if (r.ExpiresAt is null) r = r with { ExpiresAt = _clock.UtcNow.AddMinutes(_options.ReservationMinutes) };
        _reservations[offerId] = r;
        return r;
    }

    public async Task CancelReservationAsync(Guid reservationId, CancellationToken ct = default)
    {
        await _api.SendAsync(HttpMethod.Delete, $"reservations/{reservationId}", ct: ct);
        foreach (var pair in _reservations.Where(p => p.Value.Id == reservationId).ToList()) _reservations.TryRemove(pair.Key, out _);
    }

    public Reservation? GetKnownReservation(Guid offerId) => _reservations.TryGetValue(offerId, out var r) ? r : null;
    public void ForgetReservation(Guid offerId) => _reservations.TryRemove(offerId, out _);
}
