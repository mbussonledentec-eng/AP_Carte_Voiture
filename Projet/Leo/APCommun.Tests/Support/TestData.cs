namespace APCommun.Tests.Support;

/// <summary>
/// Jeu de données de test aligné sur la section 17.3 : au moins 4 marques, 8 modèles, 3 niveaux de rareté, un cours en hausse,
/// un en baisse, un sans variation. Les noms sont fictifs (aucune donnée personnelle).
/// </summary>
public static class TestData
{
    public static readonly Guid CardA = Guid.Parse("00000000-0000-0000-0000-00000000000a");
    public static readonly Guid CardB = Guid.Parse("00000000-0000-0000-0000-00000000000b");
    public static readonly DateTimeOffset T0 = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

    public static Card Card(Guid? id = null, string brand = "Alpha", string model = "A1", decimal? price = 100m, decimal? change = 2m, string rarity = "common") =>
        new(id ?? Guid.NewGuid(), brand, model, null, 2020, rarity, 500, null, price, change, change / 100m, "CRD", T0);

    public static IReadOnlyList<Card> Catalog()
    {
        var brands = new[] { "Alpha", "Boreal", "Cirrus", "Delta" };
        var rarities = new[] { "common", "rare", "legendary" };
        var list = new List<Card>();
        for (var i = 0; i < 8; i++)
            list.Add(Card(null, brands[i % 4], $"M{i + 1}", 100m + i * 10, i % 3 == 0 ? 1.5m : i % 3 == 1 ? -2m : 0m, rarities[i % 3]));
        return list;
    }

    public static Offer Offer(Guid? id = null, Guid? cardId = null, decimal price = 120m, OfferStatus status = OfferStatus.Active, string seller = "vendeur") =>
        new(id ?? Guid.NewGuid(), cardId ?? CardA, Guid.NewGuid(), price, "CRD", "u-seller", seller, status, status.ToString(), T0, 1, null, null, null);

    public static Quote Quote(Guid cardId, decimal price, DateTimeOffset at, long? version = null) =>
        new(cardId, price, null, null, "CRD", at, version);
}

public sealed class FakeCatalogService : ICatalogService
{
    public Func<CardQuery, PagedResult<Card>> Page { get; set; } = q => new PagedResult<Card>(TestData.Catalog(), q.Page, q.PageSize, 8, false);
    public Exception? Failure { get; set; }
    public Card Card { get; set; } = TestData.Card(TestData.CardA);
    public List<Offer> Offers { get; } = new();
    public List<Quote> Points { get; } = new();
    public int GetCardsCalls, GetCardCalls, GetOffersCalls;

    public Task<PagedResult<Card>> GetCardsAsync(CardQuery query, CancellationToken ct = default)
    {
        Interlocked.Increment(ref GetCardsCalls);
        if (Failure is not null) throw Failure;
        return Task.FromResult(Page(query));
    }
    public PagedResult<Card>? TryGetCached(CardQuery query) => null;
    public Task<Card> GetCardAsync(Guid id, CancellationToken ct = default)
    {
        Interlocked.Increment(ref GetCardCalls);
        if (Failure is not null) throw Failure;
        return Task.FromResult(Card);
    }
    public Task<QuoteHistory> GetQuotesAsync(Guid cardId, int limit, CancellationToken ct = default) =>
        Task.FromResult(new QuoteHistory(Points.LastOrDefault(), Points.ToList()));
    public Task<IReadOnlyList<Offer>> GetOffersAsync(Guid cardId, CancellationToken ct = default)
    {
        Interlocked.Increment(ref GetOffersCalls);
        return Task.FromResult<IReadOnlyList<Offer>>(Offers.ToList());
    }
}

public sealed class FakeMarketService : IMarketService
{
    public List<string> BuyKeys { get; } = new();
    public Func<int, Task<TransactionReceipt>> OnBuy { get; set; } =
        _ => Task.FromResult(new TransactionReceipt("tx-1", TransactionStatus.Succeeded, "succeeded", 120m, "CRD", TestData.T0));

    public Task<TransactionReceipt> BuyAsync(Guid offerId, string idempotencyKey, CancellationToken ct = default)
    {
        BuyKeys.Add(idempotencyKey);
        return OnBuy(BuyKeys.Count);
    }
    public List<(Guid Copy, decimal Price, string Key)> CreatedOffers { get; } = new();
    public List<(Guid Offer, decimal Price)> UpdatedOffers { get; } = new();
    public List<Guid> Withdrawn { get; } = new();
    public List<(Guid Offer, string Key)> Reservations { get; } = new();
    public List<Guid> CancelledReservations { get; } = new();
    public Exception? ReserveFailure { get; set; }

    public Task<Offer> CreateOfferAsync(Guid copyId, decimal price, string idempotencyKey, CancellationToken ct = default)
    {
        CreatedOffers.Add((copyId, price, idempotencyKey));
        return Task.FromResult(TestData.Offer(price: price));
    }
    public Task UpdateOfferAsync(Guid offerId, decimal price, CancellationToken ct = default) { UpdatedOffers.Add((offerId, price)); return Task.CompletedTask; }
    public Task WithdrawOfferAsync(Guid offerId, CancellationToken ct = default) { Withdrawn.Add(offerId); return Task.CompletedTask; }
    public Task<Reservation> ReserveAsync(Guid offerId, string idempotencyKey, CancellationToken ct = default)
    {
        Reservations.Add((offerId, idempotencyKey));
        return ReserveFailure is null
            ? Task.FromResult(new Reservation(Guid.NewGuid(), offerId, "active", TestData.T0.AddMinutes(5)))
            : Task.FromException<Reservation>(ReserveFailure);
    }
    public Task CancelReservationAsync(Guid reservationId, CancellationToken ct = default) { CancelledReservations.Add(reservationId); return Task.CompletedTask; }
    public Reservation? GetKnownReservation(Guid offerId) => null;
    public void ForgetReservation(Guid offerId) { }
}

public sealed class FakePortfolioService : IPortfolioService
{
    public Portfolio Portfolio { get; set; } = new(0m, 0m, 0m, 0m, "CRD", Array.Empty<PortfolioPosition>());
    public List<TransactionRecord> Transactions { get; } = new();
    public Exception? Failure { get; set; }
    public int PortfolioCalls, TransactionCalls;

    public Task<Portfolio> GetPortfolioAsync(CancellationToken ct = default)
    {
        Interlocked.Increment(ref PortfolioCalls);
        return Failure is null ? Task.FromResult(Portfolio) : Task.FromException<Portfolio>(Failure);
    }
    public Portfolio? TryGetCachedPortfolio() => null;
    public Task<PagedResult<TransactionRecord>> GetTransactionsAsync(int page, int pageSize, CancellationToken ct = default)
    {
        Interlocked.Increment(ref TransactionCalls);
        return Task.FromResult(new PagedResult<TransactionRecord>(Transactions.ToList(), page, pageSize, Transactions.Count, false));
    }
}

public sealed class FakeOrderService : IOrderService
{
    public List<(NewOrder Order, string Key)> Created { get; } = new();
    public Exception? CreateFailure { get; set; }
    public Task<IReadOnlyList<ConditionalOrder>> GetOrdersAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ConditionalOrder>>(Array.Empty<ConditionalOrder>());
    public Task<ConditionalOrder?> CreateAsync(NewOrder order, string idempotencyKey, CancellationToken ct = default)
    {
        Created.Add((order, idempotencyKey));
        if (CreateFailure is not null) throw CreateFailure;
        return Task.FromResult<ConditionalOrder?>(null);
    }
    public Task UpdateAsync(Guid orderId, decimal? threshold, DateTimeOffset? expiresAt, CancellationToken ct = default) => Task.CompletedTask;
    public Task CancelAsync(Guid orderId, CancellationToken ct = default) => Task.CompletedTask;
}

public sealed class FakeAuthService : IAuthService
{
    public int LoginCalls, RegisterCalls;
    public Exception? Failure { get; set; }
    public Task LoginAsync(string username, string password, CancellationToken ct = default) { LoginCalls++; return Failure is null ? Task.CompletedTask : Task.FromException(Failure); }
    public Task RegisterAsync(string username, string displayName, string password, CancellationToken ct = default) { RegisterCalls++; return Failure is null ? Task.CompletedTask : Task.FromException(Failure); }
    public Task<bool> RestoreSessionAsync(CancellationToken ct = default) => Task.FromResult(false);
    public Task<UserProfile?> RefreshProfileAsync(CancellationToken ct = default) => Task.FromResult<UserProfile?>(null);
    public Task LogoutAsync() => Task.CompletedTask;
}

/// <summary>Assemble les services transverses d'un écran avec des doublures.</summary>
public sealed class ScreenHarness
{
    public ApiOptions Options { get; } = new() { SearchDebounceMs = 5, RetryDelayMs = 1 };
    public FakeConnectivity Connectivity { get; } = new();
    public FakeRealtime Realtime { get; } = new();
    public FakeDialogs Dialogs { get; } = new();
    public FakeNavigation Navigation { get; } = new();
    public FakeClock Clock { get; } = new();
    public FakeSecureStore Store { get; } = new();
    public SessionManager Session { get; }
    public ScreenServices Services { get; }

    public ScreenHarness()
    {
        Session = new SessionManager(Store, new InMemoryCacheStore());
        Services = new ScreenServices(new ImmediateDispatcher(), Connectivity, Realtime, Dialogs, Navigation, Clock, Session, Options);
    }
}

public sealed class FakeGiftService : IGiftService
{
    public List<(Guid Copy, string Recipient, string Key)> Calls { get; } = new();
    public Func<int, Task<TransactionReceipt>> OnGift { get; set; } =
        _ => Task.FromResult(new TransactionReceipt("tx-g", TransactionStatus.Succeeded, "succeeded", null, null, TestData.T0));
    public Task<TransactionReceipt> GiftAsync(Guid copyId, string recipientUsername, string idempotencyKey, CancellationToken ct = default)
    {
        Calls.Add((copyId, recipientUsername, idempotencyKey));
        return OnGift(Calls.Count);
    }
}

public sealed class FakeNotificationService : INotificationService
{
    public List<AppNotification> Items { get; } = new();
    public List<Guid> MarkedRead { get; } = new();
    public Task<IReadOnlyList<AppNotification>> GetAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<AppNotification>>(Items.ToList());
    public Task MarkReadAsync(Guid id, CancellationToken ct = default) { MarkedRead.Add(id); return Task.CompletedTask; }
}

public sealed class ScriptedOrderService : IOrderService
{
    public List<ConditionalOrder> Orders { get; } = new();
    public Exception? CancelFailure { get; set; }
    public int CancelCalls, GetCalls;
    public Task<IReadOnlyList<ConditionalOrder>> GetOrdersAsync(CancellationToken ct = default)
    {
        Interlocked.Increment(ref GetCalls);
        return Task.FromResult<IReadOnlyList<ConditionalOrder>>(Orders.ToList());
    }
    public Task<ConditionalOrder?> CreateAsync(NewOrder order, string idempotencyKey, CancellationToken ct = default) => Task.FromResult<ConditionalOrder?>(null);
    public Task UpdateAsync(Guid orderId, decimal? threshold, DateTimeOffset? expiresAt, CancellationToken ct = default) => Task.CompletedTask;
    public Task CancelAsync(Guid orderId, CancellationToken ct = default)
    {
        CancelCalls++;
        return CancelFailure is null ? Task.CompletedTask : Task.FromException(CancelFailure);
    }

    public static ConditionalOrder Order(ConditionalOrderStatus status, bool canModify = true) =>
        new(Guid.NewGuid(), OrderSide.Buy, TestData.CardA, "Alpha A1", null, 90m, 1, null, status, status.ToString(),
            TestData.T0, null, null, canModify);
}
