namespace APCommun.Tests.Presentation;

/// <summary>
/// Couvre EF020–EF022, EF030–EF036, EF040–EF043, RM004–RM006, ENF010 : temps réel, resynchronisation, achat confirmé,
/// idempotence, résultat inconnu, double soumission.
/// </summary>
public class CardDetailViewModelTests
{
    private sealed class Rig
    {
        public ScreenHarness H { get; } = new();
        public FakeCatalogService Catalog { get; } = new();
        public FakeMarketService Market { get; } = new();
        public FakeTicker Ticker { get; } = new();
        public IdempotencyKeys Keys { get; } = new();
        public CardDetailViewModel Vm { get; }

        public Rig(bool withOffer = false)
        {
            Catalog.Card = TestData.Card(TestData.CardA, price: 100m);
            if (withOffer) Catalog.Offers.Add(TestData.Offer(cardId: TestData.CardA));
            Vm = new CardDetailViewModel(H.Services, Catalog, Market, new FakePortfolioService(), Keys, Ticker);
            Vm.ApplyParameters(new Dictionary<string, object> { ["cardId"] = TestData.CardA.ToString() });
        }

        public async Task OpenAsync() => await Vm.OnAppearingAsync();
        public bool SuccessShown => H.Dialogs.Alerts.Any(a => a.Title == Strings.Get("Buy.SuccessTitle"));
    }

    // ───── Cours en direct ─────
    [Fact]
    public async Task Loading_shows_the_card_with_its_price()
    {
        var r = new Rig();
        await r.OpenAsync();
        Assert.True(r.Vm.IsContent);
        Assert.Equal(100m, r.Vm.Header.Price);
    }

    [Fact]
    public async Task Quote_for_this_card_updates_the_price_but_quote_for_another_card_is_ignored()
    {
        var r = new Rig();
        await r.OpenAsync();
        r.H.Realtime.RaiseQuote(TestData.Quote(TestData.CardB, 5m, TestData.T0.AddMinutes(1)));
        Assert.Equal(100m, r.Vm.Header.Price);
        r.H.Realtime.RaiseQuote(TestData.Quote(TestData.CardA, 123m, TestData.T0.AddMinutes(1)));
        Assert.Equal(123m, r.Vm.Header.Price);
    }

    [Fact]
    public async Task Late_quote_does_not_overwrite_a_newer_one()
    {
        var r = new Rig();
        await r.OpenAsync();
        r.H.Realtime.RaiseQuote(TestData.Quote(TestData.CardA, 200m, TestData.T0.AddMinutes(10)));
        r.H.Realtime.RaiseQuote(TestData.Quote(TestData.CardA, 50m, TestData.T0.AddMinutes(3)));
        Assert.Equal(200m, r.Vm.Header.Price);
    }

    [Fact]
    public async Task Lost_stream_marks_the_price_as_last_known_value_not_live()
    {
        var r = new Rig();
        await r.OpenAsync();
        r.H.Realtime.State = RealtimeState.Reconnecting;
        Assert.True(r.Vm.Header.IsStale);
        Assert.StartsWith("○", r.Vm.LiveBadge);                           // jamais présenté comme « en direct »
        r.H.Realtime.State = RealtimeState.Connected;
        r.H.Realtime.RaiseQuote(TestData.Quote(TestData.CardA, 101m, TestData.T0.AddMinutes(1)));
        Assert.False(r.Vm.Header.IsStale);
    }

    [Fact]
    public async Task Reconnection_reloads_the_reference_state_from_rest()
    {
        var r = new Rig();
        await r.OpenAsync();
        var cardCalls = r.Catalog.GetCardCalls;
        var offerCalls = r.Catalog.GetOffersCalls;
        r.H.Realtime.RaiseReconnected();
        await Waiter.UntilAsync(() => r.Catalog.GetCardCalls > cardCalls && r.Catalog.GetOffersCalls > offerCalls);
    }

    [Fact]
    public async Task Leaving_the_screen_removes_subscriptions_and_stops_the_ticker()
    {
        var r = new Rig();
        await r.OpenAsync();
        Assert.True(r.Ticker.Running);
        Assert.Equal(1, r.H.Realtime.QuoteSubscribers);
        r.Vm.OnDisappearing();
        Assert.False(r.Ticker.Running);
        Assert.Equal(0, r.H.Realtime.QuoteSubscribers);
    }

    [Fact]
    public async Task Offer_event_triggers_a_reference_reload_of_the_offers()
    {
        var r = new Rig(withOffer: true);
        await r.OpenAsync();
        var calls = r.Catalog.GetOffersCalls;
        r.H.Realtime.RaiseOffer(new OfferUpdate(r.Catalog.Offers[0].Id, TestData.CardA, "sold", null, 5));
        await Waiter.UntilAsync(() => r.Catalog.GetOffersCalls > calls);
    }

    // ───── Achat (RM004, RM005, RM006) ─────
    [Fact]
    public async Task Buy_requires_confirmation_and_declining_sends_nothing()
    {
        var r = new Rig(withOffer: true);
        await r.OpenAsync();
        r.H.Dialogs.ConfirmAnswer = false;
        await r.Vm.BuyCommand.ExecuteAsync(r.Vm.Offers[0]);
        Assert.Equal(1, r.H.Dialogs.ConfirmCount);
        Assert.Empty(r.Market.BuyKeys);
    }

    [Fact]
    public async Task Successful_purchase_is_announced_only_with_a_final_positive_status_and_transaction_id()
    {
        var r = new Rig(withOffer: true);
        await r.OpenAsync();
        await r.Vm.BuyCommand.ExecuteAsync(r.Vm.Offers[0]);
        Assert.Single(r.Market.BuyKeys);
        Assert.True(r.SuccessShown);
    }

    [Fact]
    public async Task Pending_receipt_is_not_announced_as_a_success()
    {
        var r = new Rig(withOffer: true);
        r.Market.OnBuy = _ => Task.FromResult(new TransactionReceipt(null, TransactionStatus.Processing, "processing", null, null, null));
        await r.OpenAsync();
        await r.Vm.BuyCommand.ExecuteAsync(r.Vm.Offers[0]);
        Assert.False(r.SuccessShown);
        Assert.NotEmpty(r.H.Dialogs.Alerts);                              // l'utilisateur est informé que le résultat n'est pas confirmé
    }

    [Fact]
    public async Task Unknown_outcome_keeps_the_same_idempotency_key_on_retry_and_new_key_after_success()
    {
        var r = new Rig(withOffer: true);
        r.Market.OnBuy = n => n == 1
            ? Task.FromException<TransactionReceipt>(new ApiException(ApiErrorKind.Timeout, "timeout"))
            : Task.FromResult(new TransactionReceipt("tx-9", TransactionStatus.Succeeded, "succeeded", 120m, "CRD", TestData.T0));
        await r.OpenAsync();

        await r.Vm.BuyCommand.ExecuteAsync(r.Vm.Offers[0]);                // délai dépassé : résultat inconnu
        Assert.False(r.SuccessShown);
        await r.Vm.BuyCommand.ExecuteAsync(r.Vm.Offers[0]);                // relance : même clé, pas de doublon possible
        Assert.Equal(2, r.Market.BuyKeys.Count);
        Assert.Equal(r.Market.BuyKeys[0], r.Market.BuyKeys[1]);
        Assert.True(r.SuccessShown);

        await r.Vm.BuyCommand.ExecuteAsync(r.Vm.Offers[0]);                // nouvelle intention : nouvelle clé
        Assert.NotEqual(r.Market.BuyKeys[1], r.Market.BuyKeys[2]);
    }

    [Fact]
    public async Task Business_conflict_reloads_the_offers_and_releases_the_key()
    {
        var r = new Rig(withOffer: true);
        r.Market.OnBuy = _ => Task.FromException<TransactionReceipt>(new ApiException(ApiErrorKind.Conflict, "gone", 409, "OfferNotAvailable"));
        await r.OpenAsync();
        var offerCalls = r.Catalog.GetOffersCalls;

        await r.Vm.BuyCommand.ExecuteAsync(r.Vm.Offers[0]);

        Assert.True(r.Catalog.GetOffersCalls > offerCalls);                // RM004 : état courant relu
        Assert.False(r.SuccessShown);
        r.Market.OnBuy = _ => Task.FromResult(new TransactionReceipt("t", TransactionStatus.Succeeded, "succeeded", 1m, "CRD", null));
        await r.Vm.BuyCommand.ExecuteAsync(r.Vm.Offers[0]);
        Assert.NotEqual(r.Market.BuyKeys[0], r.Market.BuyKeys[1]);         // un échec définitif libère la clé
    }

    [Fact]
    public async Task Double_tap_on_buy_sends_only_one_request()
    {
        var r = new Rig(withOffer: true);
        var gate = new TaskCompletionSource<TransactionReceipt>();
        r.Market.OnBuy = _ => gate.Task;
        await r.OpenAsync();
        var offer = r.Vm.Offers[0];

        var first = r.Vm.BuyCommand.ExecuteAsync(offer);
        var second = r.Vm.BuyCommand.ExecuteAsync(offer);
        gate.SetResult(new TransactionReceipt("tx", TransactionStatus.Succeeded, "succeeded", 1m, "CRD", null));
        await Task.WhenAll(first, second);

        Assert.Single(r.Market.BuyKeys);                                   // EF035
    }

    [Fact]
    public async Task Server_error_alert_never_shows_the_technical_message()
    {
        var r = new Rig(withOffer: true);
        r.Market.OnBuy = _ => Task.FromException<TransactionReceipt>(new ApiException(ApiErrorKind.Server, "SqlException: deadlock at line 12", 500));
        await r.OpenAsync();
        await r.Vm.BuyCommand.ExecuteAsync(r.Vm.Offers[0]);
        Assert.All(r.H.Dialogs.Alerts, a => Assert.DoesNotContain("SqlException", a.Message));
    }
}
