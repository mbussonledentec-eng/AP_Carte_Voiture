using APCommun.Services.Infrastructure;

namespace APCommun.Services;

public sealed class CatalogService : ICatalogService
{
    private readonly IApiClient _api;
    private readonly ICacheStore _cache;

    public CatalogService(IApiClient api, ICacheStore cache) { _api = api; _cache = cache; }

    public async Task<PagedResult<Card>> GetCardsAsync(CardQuery query, CancellationToken ct = default)
    {
        var qs = new QueryBuilder()
            .Add("search", query.Search).Add("brand", query.Brand).Add("model", query.Model)
            .Add("rarity", query.Rarity).Add("sort", query.Sort)
            .Add("page", query.Page).Add("pageSize", query.PageSize).ToString();
        var json = await _api.GetAsync("cards" + qs, ct);
        var page = ApiMapper.ToCardPage(json, query.Page, query.PageSize);
        if (query.Page == 1) _cache.Set(query.CacheKey, page); // cache limité à la première page
        return page;
    }

    public PagedResult<Card>? TryGetCached(CardQuery query) => _cache.Get<PagedResult<Card>>(query.CacheKey);

    public async Task<Card> GetCardAsync(Guid id, CancellationToken ct = default)
    {
        var json = await _api.GetAsync($"cards/{id}", ct);
        var card = ApiMapper.ToCard(json.Obj("card") ?? json);
        return card.Id == Guid.Empty ? card with { Id = id } : card;
    }

    public async Task<QuoteHistory> GetQuotesAsync(Guid cardId, int limit, CancellationToken ct = default)
    {
        var json = await _api.GetAsync($"cards/{cardId}/quotes{new QueryBuilder().Add("limit", limit)}", ct);
        return ApiMapper.ToHistory(json, cardId);
    }

    public async Task<IReadOnlyList<Offer>> GetOffersAsync(Guid cardId, CancellationToken ct = default)
    {
        var json = await _api.GetAsync($"cards/{cardId}/offers", ct);
        return json.Items("offers").Select(o => ApiMapper.ToOffer(o, cardId)).Where(o => o.Id != Guid.Empty)
            .OrderBy(o => o.Price).ToList();
    }
}
