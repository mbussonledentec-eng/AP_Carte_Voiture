using APCommun.Services.Infrastructure;

namespace APCommun.Services;

public sealed class GiftService : IGiftService
{
    private readonly IApiClient _api;
    public GiftService(IApiClient api) { _api = api; }

    public async Task<TransactionReceipt> GiftAsync(Guid copyId, string recipientUsername, string idempotencyKey, CancellationToken ct = default) =>
        ApiMapper.ToReceipt(await _api.SendAsync(HttpMethod.Post, "gifts", new GiftRequest(copyId, recipientUsername.Trim()), idempotencyKey, ct: ct));
}

public sealed class NotificationService : INotificationService
{
    private static readonly HttpMethod Patch = new("PATCH");
    private readonly IApiClient _api;
    public NotificationService(IApiClient api) { _api = api; }

    public async Task<IReadOnlyList<AppNotification>> GetAsync(CancellationToken ct = default) =>
        (await _api.GetAsync("notifications", ct)).Items("notifications")
            .Select(ApiMapper.ToNotification).Where(n => n.Id != Guid.Empty)
            .OrderByDescending(n => n.CreatedAt ?? DateTimeOffset.MinValue).ToList();

    public Task MarkReadAsync(Guid id, CancellationToken ct = default) =>
        _api.SendAsync(Patch, $"notifications/{id}/read", ct: ct);
}
