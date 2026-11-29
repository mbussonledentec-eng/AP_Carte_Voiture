using APCommun.Services.Infrastructure;

namespace APCommun.Services;

public sealed class PortfolioService : IPortfolioService
{
    private const string PortfolioKey = "portfolio";
    private readonly IApiClient _api;
    private readonly ICacheStore _cache;

    public PortfolioService(IApiClient api, ICacheStore cache) { _api = api; _cache = cache; }

    public async Task<Portfolio> GetPortfolioAsync(CancellationToken ct = default)
    {
        var portfolio = ApiMapper.ToPortfolio(await _api.GetAsync("portfolio", ct));
        _cache.Set(PortfolioKey, portfolio);
        return portfolio;
    }

    public Portfolio? TryGetCachedPortfolio() => _cache.Get<Portfolio>(PortfolioKey);

    public async Task<PagedResult<TransactionRecord>> GetTransactionsAsync(int page, int pageSize, CancellationToken ct = default)
    {
        var qs = new QueryBuilder().Add("page", page).Add("pageSize", pageSize).ToString();
        var json = await _api.GetAsync("transactions" + qs, ct);
        var items = json.Items("transactions").Select(ApiMapper.ToTransaction).ToList();
        var total = json.Int("total", "totalCount", "totalItems");
        var hasMore = json.Flag("hasMore", "hasNext") ?? (total is { } t ? (long)page * pageSize < t : items.Count >= pageSize);
        return new PagedResult<TransactionRecord>(items, page, pageSize, total, hasMore);
    }
}
