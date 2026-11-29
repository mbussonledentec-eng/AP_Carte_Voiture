namespace APCommun.Tests.Presentation;

/// <summary>Couvre EF031–EF034, EF061, RM003, RM004, RM007 : vente, modification, retrait, réservation et expiration.</summary>
public class MarketActionsTests
{
    private sealed class Rig
    {
        public ScreenHarness H { get; } = new();
        public FakeCatalogService Catalog { get; } = new();
        public FakeMarketService Market { get; } = new();
        public FakePortfolioService Portfolio { get; } = new();
        public FakeTicker Ticker { get; } = new();
        public CardDetailViewModel Vm { get; }

        public Rig()
        {
            CultureInfo.CurrentCulture = new CultureInfo("en-US");
            Catalog.Card = TestData.Card(TestData.CardA, price: 100m);
            Vm = new CardDetailViewModel(H.Services, Catalog, Market, Portfolio, new IdempotencyKeys(), Ticker);
            Vm.ApplyParameters(new Dictionary<string, object> { ["cardId"] = TestData.CardA.ToString() });
        }

        public void Own(params PortfolioCopy[] copies) =>
            Portfolio.Portfolio = new Portfolio(100m, 90m, 10m, 11m, "CRD", new[]
            {
                new PortfolioPosition(TestData.CardA, "Alpha A1", null, copies.Length, 90m, 100m, 10m, 11m, "CRD", copies)
            });

        public Task SignInAsync() => H.Session.SetUserAsync(new UserProfile("u-me", "moi", "Moi", 500m, "CRD"));
    }

    // ───── Vente (EF031, RM003, EF061) ─────
    [Fact]
    public async Task Sell_creates_an_offer_with_a_validated_price_after_confirmation()
    {
        var r = new Rig();
        var copy = new PortfolioCopy(Guid.NewGuid(), "7", "owned");
        r.Own(copy);
        r.H.Dialogs.PromptAnswers.Enqueue("150.5");
        await r.Vm.OnAppearingAsync();

        await r.Vm.SellCommand.ExecuteAsync(null);

        var created = Assert.Single(r.Market.CreatedOffers);
        Assert.Equal(copy.Id, created.Copy);
        Assert.Equal(150.5m, created.Price);
        Assert.False(string.IsNullOrWhiteSpace(created.Key));
        Assert.Equal(1, r.H.Dialogs.ConfirmCount);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("-3")]
    public async Task Sell_with_an_invalid_price_sends_nothing(string text)
    {
        var r = new Rig();
        r.Own(new PortfolioCopy(Guid.NewGuid(), "7", "owned"));
        r.H.Dialogs.PromptAnswers.Enqueue(text);
        await r.Vm.OnAppearingAsync();
        await r.Vm.SellCommand.ExecuteAsync(null);
        Assert.Empty(r.Market.CreatedOffers);
        Assert.Contains(r.H.Dialogs.Alerts, a => a.Message == Strings.Get("Sell.Invalid"));
    }

    [Fact]
    public async Task A_copy_already_engaged_cannot_be_sold_and_the_reason_is_explained()
    {
        var r = new Rig();
        r.Own(new PortfolioCopy(Guid.NewGuid(), "7", "on_sale"));
        await r.Vm.OnAppearingAsync();
        await r.Vm.SellCommand.ExecuteAsync(null);
        Assert.Empty(r.Market.CreatedOffers);
        Assert.Contains(r.H.Dialogs.Alerts, a => a.Message == Strings.Get("Gift.Engaged"));
    }

    [Fact]
    public async Task Gift_opens_the_gift_screen_only_for_a_free_copy()
    {
        var r = new Rig();
        var free = new PortfolioCopy(Guid.NewGuid(), "8", "owned");
        r.Own(new PortfolioCopy(Guid.NewGuid(), "7", "reserved"), free);
        r.H.Dialogs.PromptAnswers.Clear();
        await r.Vm.OnAppearingAsync();
        await r.Vm.GiftCommand.ExecuteAsync(null);                       // une seule copie libre : choisie d'office
        var (route, parameters) = Assert.Single(r.H.Navigation.Routes);
        Assert.Equal("gift", route);
        Assert.Equal(free.Id, parameters!["copyId"]);
    }

    // ───── Modification et retrait (EF032) ─────
    [Fact]
    public async Task Owner_can_edit_and_withdraw_but_a_buyer_cannot()
    {
        var r = new Rig();
        await r.SignInAsync();
        r.Catalog.Offers.Add(TestData.Offer(cardId: TestData.CardA, seller: "moi"));       // mon offre
        r.Catalog.Offers.Add(TestData.Offer(cardId: TestData.CardA, seller: "autre"));     // celle d'un autre
        await r.Vm.OnAppearingAsync();

        var mine = r.Vm.Offers.Single(o => o.IsMine);
        var other = r.Vm.Offers.Single(o => !o.IsMine);
        Assert.True(mine.CanEdit); Assert.True(mine.CanWithdraw); Assert.False(mine.CanBuy);
        Assert.False(other.CanEdit); Assert.False(other.CanWithdraw); Assert.True(other.CanBuy);
    }

    [Fact]
    public async Task Withdrawing_an_offer_requires_confirmation()
    {
        var r = new Rig();
        await r.SignInAsync();
        r.Catalog.Offers.Add(TestData.Offer(cardId: TestData.CardA, seller: "moi"));
        await r.Vm.OnAppearingAsync();
        r.H.Dialogs.ConfirmAnswer = false;
        await r.Vm.WithdrawOfferCommand.ExecuteAsync(r.Vm.Offers[0]);
        Assert.Empty(r.Market.Withdrawn);
        r.H.Dialogs.ConfirmAnswer = true;
        await r.Vm.WithdrawOfferCommand.ExecuteAsync(r.Vm.Offers[0]);
        Assert.Single(r.Market.Withdrawn);
    }

    [Fact]
    public async Task Editing_an_offer_with_an_invalid_price_sends_nothing()
    {
        var r = new Rig();
        await r.SignInAsync();
        r.Catalog.Offers.Add(TestData.Offer(cardId: TestData.CardA, seller: "moi"));
        await r.Vm.OnAppearingAsync();
        r.H.Dialogs.PromptAnswers.Enqueue("zero");
        await r.Vm.EditOfferCommand.ExecuteAsync(r.Vm.Offers[0]);
        Assert.Empty(r.Market.UpdatedOffers);
    }

    // ───── Réservation (EF033, EF034, RM004) ─────
    [Fact]
    public async Task Reserving_sends_one_request_with_an_idempotency_key_and_reloads_the_offers()
    {
        var r = new Rig();
        r.Catalog.Offers.Add(TestData.Offer(cardId: TestData.CardA));
        await r.Vm.OnAppearingAsync();
        var calls = r.Catalog.GetOffersCalls;
        await r.Vm.ReserveCommand.ExecuteAsync(r.Vm.Offers[0]);
        var reservation = Assert.Single(r.Market.Reservations);
        Assert.False(string.IsNullOrWhiteSpace(reservation.Key));
        Assert.True(r.Catalog.GetOffersCalls > calls);
    }

    [Fact]
    public async Task Reservation_conflict_is_explained_and_offers_are_refreshed()
    {
        var r = new Rig();
        r.Market.ReserveFailure = new ApiException(ApiErrorKind.Conflict, "taken", 409, "OfferNotAvailable");
        r.Catalog.Offers.Add(TestData.Offer(cardId: TestData.CardA));
        await r.Vm.OnAppearingAsync();
        var calls = r.Catalog.GetOffersCalls;
        await r.Vm.ReserveCommand.ExecuteAsync(r.Vm.Offers[0]);
        Assert.Contains(r.H.Dialogs.Alerts, a => a.Title == "Offre indisponible");
        Assert.True(r.Catalog.GetOffersCalls > calls);
    }

    [Fact]
    public async Task Active_reservation_shows_remaining_time_and_counts_down_each_tick()
    {
        var r = new Rig();
        await r.SignInAsync();
        var offer = TestData.Offer(cardId: TestData.CardA) with
        {
            Status = OfferStatus.Reserved, RawStatus = "reserved", ReservedBy = "moi", ReservationId = Guid.NewGuid(),
            ReservationExpiresAt = r.H.Clock.UtcNow.AddMinutes(5)
        };
        r.Catalog.Offers.Add(offer);
        await r.Vm.OnAppearingAsync();
        var item = r.Vm.Offers[0];
        Assert.True(item.IsReservedByMe); Assert.True(item.ShowRemaining); Assert.True(item.CanBuy);
        var before = item.RemainingText;

        r.H.Clock.UtcNow = r.H.Clock.UtcNow.AddMinutes(2);
        r.Ticker.Raise();

        Assert.NotEqual(before, item.RemainingText);
    }

    [Fact]
    public async Task Expired_reservation_removes_the_confirmation_action_and_reloads_the_offer_state()
    {
        var r = new Rig();
        await r.SignInAsync();
        var offer = TestData.Offer(cardId: TestData.CardA) with
        {
            Status = OfferStatus.Reserved, RawStatus = "reserved", ReservedBy = "moi", ReservationId = Guid.NewGuid(),
            ReservationExpiresAt = r.H.Clock.UtcNow.AddSeconds(30)
        };
        r.Catalog.Offers.Add(offer);
        await r.Vm.OnAppearingAsync();
        var calls = r.Catalog.GetOffersCalls;
        Assert.True(r.Vm.Offers[0].CanBuy);

        r.H.Clock.UtcNow = r.H.Clock.UtcNow.AddMinutes(1);                     // échéance dépassée
        r.Ticker.Raise();

        Assert.False(r.Vm.Offers.Count > 0 && r.Vm.Offers[0].CanBuy);          // RM004 : plus de confirmation possible
        await Waiter.UntilAsync(() => r.Catalog.GetOffersCalls > calls);       // l'état courant est relu
    }

    [Fact]
    public async Task Reservation_event_with_an_inactive_status_reloads_the_offer()
    {
        var r = new Rig();
        var offer = TestData.Offer(cardId: TestData.CardA) with { Status = OfferStatus.Reserved, RawStatus = "reserved", ReservationId = Guid.NewGuid() };
        r.Catalog.Offers.Add(offer);
        await r.Vm.OnAppearingAsync();
        var calls = r.Catalog.GetOffersCalls;
        r.H.Realtime.RaiseReservation(new ReservationUpdate(offer.ReservationId!.Value, offer.Id, "expired", null));
        await Waiter.UntilAsync(() => r.Catalog.GetOffersCalls > calls);
    }
}
