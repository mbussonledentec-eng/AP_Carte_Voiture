using APCommun.Services.Infrastructure;

namespace APCommun.Services;

public sealed class OrderService : IOrderService
{
    private static readonly HttpMethod Patch = new("PATCH");
    private readonly IApiClient _api;

    public OrderService(IApiClient api) { _api = api; }

    public async Task<IReadOnlyList<ConditionalOrder>> GetOrdersAsync(CancellationToken ct = default) =>
        (await _api.GetAsync("conditional-orders", ct)).Items("orders")
            .Select(ApiMapper.ToOrder).Where(o => o.Id != Guid.Empty)
            .OrderByDescending(o => o.CreatedAt ?? DateTimeOffset.MinValue).ToList();

    public async Task<ConditionalOrder?> CreateAsync(NewOrder order, string idempotencyKey, CancellationToken ct = default)
    {
        var body = new CreateConditionalOrderRequest(order.Side == OrderSide.Buy ? "buy" : "sell", order.CardId, order.CopyId,
            order.Threshold, order.Quantity, order.ExpiresAt?.ToUniversalTime());
        var json = await _api.SendAsync(HttpMethod.Post, "conditional-orders", body, idempotencyKey, ct: ct);
        var created = ApiMapper.ToOrder(json.Obj("order") ?? json);
        return created.Id == Guid.Empty ? null : created;
    }

    public Task UpdateAsync(Guid orderId, decimal? threshold, DateTimeOffset? expiresAt, CancellationToken ct = default) =>
        _api.SendAsync(Patch, $"conditional-orders/{orderId}",
            new UpdateConditionalOrderRequest(threshold, expiresAt?.ToUniversalTime()), ct: ct);

    public Task CancelAsync(Guid orderId, CancellationToken ct = default) =>
        _api.SendAsync(HttpMethod.Delete, $"conditional-orders/{orderId}", ct: ct);
}
