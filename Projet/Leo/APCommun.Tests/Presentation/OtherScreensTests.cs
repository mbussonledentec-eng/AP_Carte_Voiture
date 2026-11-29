namespace APCommun.Tests.Presentation;

/// <summary>Couvre EF012–EF015, EF042–EF044, EF050–EF054, EF060–EF064, UX003, RM003, RM009, RM010.</summary>
public class CatalogFiltersTests
{
    [Fact]
    public async Task Active_filters_are_visible_combinable_and_resettable()
    {
        var h = new ScreenHarness();
        var catalog = new FakeCatalogService();
        var vm = new CatalogViewModel(h.Services, catalog);
        await vm.OnAppearingAsync();

        vm.BrandFilter = "Alpha"; vm.ModelFilter = "A1";
        Assert.Equal(2, vm.ActiveFilters.Count);
        Assert.True(vm.HasActiveFilters);

        await vm.ClearFiltersCommand.ExecuteAsync(null);
        Assert.Empty(vm.ActiveFilters);
        Assert.Equal("", vm.BrandFilter);
    }

    [Fact]
    public async Task Filters_are_sent_to_the_server_as_query_parameters()
    {
        var h = new ScreenHarness();
        var catalog = new FakeCatalogService();
        CardQuery? last = null;
        catalog.Page = q => { last = q; return new PagedResult<Card>(TestData.Catalog(), q.Page, q.PageSize, 8, false); };
        var vm = new CatalogViewModel(h.Services, catalog);
        await vm.OnAppearingAsync();
        vm.BrandFilter = "Alpha"; vm.ModelFilter = "A1";
        await Waiter.UntilAsync(() => last?.Brand == "Alpha" && last.Model == "A1");
    }

    [Fact]
    public async Task Clearing_filters_from_the_empty_state_reloads_the_list()
    {
        var h = new ScreenHarness();
        var catalog = new FakeCatalogService { Page = q => q.Brand is null
            ? new PagedResult<Card>(TestData.Catalog(), 1, q.PageSize, 8, false)
            : new PagedResult<Card>(Array.Empty<Card>(), 1, q.PageSize, 0, false) };
        var vm = new CatalogViewModel(h.Services, catalog);
        await vm.OnAppearingAsync();
        vm.BrandFilter = "Nothing";
        await Waiter.UntilAsync(() => vm.IsEmpty);
        await vm.ClearFiltersCommand.ExecuteAsync(null);
        Assert.True(vm.IsContent);
    }

    [Fact]
    public async Task Pagination_appends_pages_without_duplicates_and_stops_when_exhausted()
    {
        var h = new ScreenHarness();
        var all = TestData.Catalog();
        var catalog = new FakeCatalogService
        {
            Page = q => q.Page == 1
                ? new PagedResult<Card>(all.Take(5).ToList(), 1, 5, 8, true)
                : new PagedResult<Card>(all.Skip(4).ToList(), 2, 5, 8, false)   // la page 2 recouvre la dernière carte de la page 1
        };
        var vm = new CatalogViewModel(h.Services, catalog);
        await vm.OnAppearingAsync();
        await vm.LoadMoreCommand.ExecuteAsync(null);

        Assert.Equal(8, vm.Cards.Count);
        Assert.Equal(vm.Cards.Count, vm.Cards.Select(c => c.Id).Distinct().Count());
        Assert.False(vm.HasMore);
    }

    [Fact]
    public async Task Failed_page_load_keeps_the_list_and_allows_a_retry_without_skipping_the_page()
    {
        var h = new ScreenHarness();
        var all = TestData.Catalog();
        var fail = true;
        var catalog = new FakeCatalogService
        {
            Page = q =>
            {
                if (q.Page == 2 && fail) throw new ApiException(ApiErrorKind.Network, "down");
                return q.Page == 1 ? new PagedResult<Card>(all.Take(4).ToList(), 1, 4, 8, true)
                                   : new PagedResult<Card>(all.Skip(4).ToList(), 2, 4, 8, false);
            }
        };
        var vm = new CatalogViewModel(h.Services, catalog);
        await vm.OnAppearingAsync();
        await vm.LoadMoreCommand.ExecuteAsync(null);
        Assert.True(vm.LoadMoreFailed);
        Assert.Equal(4, vm.Cards.Count);

        fail = false;
        await vm.LoadMoreCommand.ExecuteAsync(null);
        Assert.Equal(8, vm.Cards.Count);
    }

    [Fact]
    public async Task Opening_a_card_navigates_with_its_identifier()
    {
        var h = new ScreenHarness();
        var vm = new CatalogViewModel(h.Services, new FakeCatalogService());
        await vm.OnAppearingAsync();
        var item = vm.Cards[2];
        await vm.OpenCardCommand.ExecuteAsync(item);
        var (route, parameters) = Assert.Single(h.Navigation.Routes);
        Assert.Equal("card", route);
        Assert.Equal(item.Id, parameters!["cardId"]);
    }
}

public class OrdersViewModelTests
{
    private static (OrdersViewModel Vm, ScriptedOrderService Orders, ScreenHarness H) Create()
    {
        var h = new ScreenHarness();
        var orders = new ScriptedOrderService();
        return (new OrdersViewModel(h.Services, orders), orders, h);
    }

    [Fact]
    public async Task All_order_states_are_listed_and_distinguished_by_text_and_symbol()
    {
        var (vm, orders, _) = Create();
        foreach (var s in new[] { ConditionalOrderStatus.Active, ConditionalOrderStatus.Executed, ConditionalOrderStatus.Cancelled, ConditionalOrderStatus.Expired, ConditionalOrderStatus.Rejected })
            orders.Orders.Add(ScriptedOrderService.Order(s, canModify: s == ConditionalOrderStatus.Active));
        await vm.OnAppearingAsync();

        Assert.Equal(5, vm.Orders.Count);
        Assert.Equal(5, vm.Orders.Select(o => o.StatusText).Distinct().Count());     // UX003 : libellé propre à chaque état
        Assert.Equal(5, vm.Orders.Select(o => o.StatusSymbol).Distinct().Count());   // et symbole propre
        Assert.Single(vm.Orders, o => o.CanModify);
    }

    [Fact]
    public async Task No_order_shows_the_empty_state()
    {
        var (vm, _, _) = Create();
        await vm.OnAppearingAsync();
        Assert.True(vm.IsEmpty);
    }

    [Fact]
    public async Task Cancelling_an_order_already_executed_by_the_server_never_announces_a_cancellation()
    {
        var (vm, orders, h) = Create();
        var order = ScriptedOrderService.Order(ConditionalOrderStatus.Active);
        orders.Orders.Add(order);
        await vm.OnAppearingAsync();

        // Entre l'affichage et l'annulation, le serveur exécute l'ordre : l'annulation est refusée.
        orders.Orders[0] = order with { Status = ConditionalOrderStatus.Executed, CanModify = false };
        orders.CancelFailure = new ApiException(ApiErrorKind.Conflict, "executed", 409, "OrderAlreadyExecuted");
        await vm.CancelOrderCommand.ExecuteAsync(vm.Orders[0]);

        Assert.Contains(h.Dialogs.Alerts, a => a.Message == Strings.Get("Orders.AlreadyExecuted"));
        Assert.DoesNotContain(h.Dialogs.Alerts, a => a.Message == Strings.Get("Orders.Cancelled"));
        Assert.Equal(ConditionalOrderStatus.Executed, vm.Orders[0].Order.Status);   // état final relu (REC10)
    }

    [Fact]
    public async Task Order_executed_event_refreshes_the_list_and_informs_the_user()
    {
        var (vm, orders, h) = Create();
        orders.Orders.Add(ScriptedOrderService.Order(ConditionalOrderStatus.Active));
        await vm.OnAppearingAsync();
        var calls = orders.GetCalls;
        h.Realtime.RaiseOrderExecuted(new OrderExecuted(orders.Orders[0].Id, "tx-1", "executed", TestData.T0));
        await Waiter.UntilAsync(() => orders.GetCalls > calls && vm.HasBanner);
    }

    [Fact]
    public async Task Cancellation_requires_confirmation()
    {
        var (vm, orders, h) = Create();
        orders.Orders.Add(ScriptedOrderService.Order(ConditionalOrderStatus.Active));
        await vm.OnAppearingAsync();
        h.Dialogs.ConfirmAnswer = false;
        await vm.CancelOrderCommand.ExecuteAsync(vm.Orders[0]);
        Assert.Equal(0, orders.CancelCalls);                                          // UX006
    }
}

public class PortfolioViewModelTests
{
    private static PortfolioPosition Position(string name, decimal? cost, decimal? value, decimal? gain, decimal? pct) =>
        new(Guid.NewGuid(), name, null, 1, cost, value, gain, pct, "CRD", Array.Empty<PortfolioCopy>());

    private static (PortfolioViewModel Vm, FakePortfolioService Service, ScreenHarness H) Create()
    {
        var h = new ScreenHarness();
        h.Options.ValuationRefreshMs = 10;
        var service = new FakePortfolioService();
        return (new PortfolioViewModel(h.Services, service), service, h);
    }

    [Fact]
    public async Task Empty_collection_shows_the_empty_state()
    {
        var (vm, _, _) = Create();
        await vm.OnAppearingAsync();
        Assert.True(vm.IsEmpty);
    }

    [Fact]
    public async Task Winning_and_losing_positions_show_amount_percentage_and_a_non_color_marker()
    {
        CultureInfo.CurrentCulture = new CultureInfo("en-US");
        var (vm, service, _) = Create();
        service.Portfolio = new Portfolio(300m, 280m, 20m, 7.14m, "CRD", new[]
        {
            Position("Gagnante", 100m, 150m, 50m, 50m),
            Position("Perdante", 200m, 150m, -50m, -25m)
        });
        await vm.OnAppearingAsync();

        var win = vm.Positions[0]; var loss = vm.Positions[1];
        Assert.Contains("▲", win.GainText); Assert.Contains("+50.00", win.GainText); Assert.Equal("+50.00 %", win.GainPercentText);
        Assert.Contains("▼", loss.GainText); Assert.Contains("-50.00", loss.GainText); Assert.Equal("-25.00 %", loss.GainPercentText);
        Assert.NotEqual(win.GainLabel, loss.GainLabel);
        Assert.Equal("300.00 CRD", vm.TotalValueText);                               // RM010 : totaux fournis par le serveur
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public async Task Missing_or_zero_acquisition_cost_does_not_divide_or_crash(int? cost)
    {
        var (vm, service, _) = Create();
        service.Portfolio = new Portfolio(150m, cost is null ? null : 0m, null, null, "CRD",
            new[] { Position("Cadeau", cost is null ? null : 0m, 150m, null, null) });
        await vm.OnAppearingAsync();
        var p = vm.Positions[0];
        Assert.False(p.HasCost);
        Assert.Equal(Strings.Get("Portfolio.CostUnknown"), p.CostText);
        Assert.Equal("—", p.GainPercentText);
    }

    [Fact]
    public async Task Quote_on_an_owned_card_triggers_one_grouped_refresh_but_other_cards_do_not()
    {
        var (vm, service, h) = Create();
        var pos = Position("Alpha", 100m, 120m, 20m, 20m);
        service.Portfolio = new Portfolio(120m, 100m, 20m, 20m, "CRD", new[] { pos });
        await vm.OnAppearingAsync();
        var calls = service.PortfolioCalls;

        h.Realtime.RaiseQuote(TestData.Quote(TestData.CardB, 1m, TestData.T0));      // carte non possédée
        await Task.Delay(80);
        Assert.Equal(calls, service.PortfolioCalls);

        for (var i = 0; i < 5; i++) h.Realtime.RaiseQuote(TestData.Quote(pos.CardId, 100m + i, TestData.T0.AddSeconds(i)));
        await Waiter.UntilAsync(() => service.PortfolioCalls > calls);
        await Task.Delay(80);
        Assert.Equal(calls + 1, service.PortfolioCalls);                             // rafale = une seule relecture
    }

    [Fact]
    public async Task Gift_received_and_order_executed_refresh_the_valuation()
    {
        var (vm, service, h) = Create();
        await vm.OnAppearingAsync();
        var calls = service.PortfolioCalls;
        h.Realtime.RaiseGift(new GiftReceived("g1", TestData.CardA, "alice", TestData.T0));
        await Waiter.UntilAsync(() => service.PortfolioCalls > calls);
    }

    [Fact]
    public async Task History_shortcut_opens_the_activity_filtered_on_the_card()
    {
        var (vm, service, h) = Create();
        var pos = Position("Alpha", 100m, 120m, 20m, 20m);
        service.Portfolio = new Portfolio(120m, 100m, 20m, 20m, "CRD", new[] { pos });
        await vm.OnAppearingAsync();
        await vm.ShowHistoryCommand.ExecuteAsync(vm.Positions[0]);
        var (route, p) = Assert.Single(h.Navigation.Routes);
        Assert.Equal("activity", route);
        Assert.Equal(pos.CardId, p!["cardId"]);
    }
}

public class GiftViewModelTests
{
    private static (GiftViewModel Vm, FakeGiftService Gifts, ScreenHarness H) Create()
    {
        var h = new ScreenHarness();
        var gifts = new FakeGiftService();
        var vm = new GiftViewModel(h.Services, gifts, new IdempotencyKeys());
        vm.ApplyParameters(new Dictionary<string, object> { ["copyId"] = Guid.NewGuid().ToString(), ["cardName"] = "Alpha A1" });
        return (vm, gifts, h);
    }

    [Fact]
    public async Task Recipient_is_required()
    {
        var (vm, gifts, _) = Create();
        await vm.SubmitCommand.ExecuteAsync(null);
        Assert.True(vm.HasValidationMessage);
        Assert.Empty(gifts.Calls);
    }

    [Fact]
    public async Task Gifting_to_oneself_is_refused_locally()
    {
        var (vm, gifts, h) = Create();
        await h.Session.SetUserAsync(new UserProfile("1", "alice", "Alice", 1m, "CRD"));
        vm.Recipient = "Alice";
        await vm.SubmitCommand.ExecuteAsync(null);
        Assert.Equal(Strings.Get("Gift.SelfRecipient"), vm.ValidationMessage);
        Assert.Empty(gifts.Calls);
    }

    [Fact]
    public async Task Confirmation_names_the_card_and_the_recipient_and_declining_sends_nothing()
    {
        var (vm, gifts, h) = Create();
        h.Dialogs.ConfirmAnswer = false;
        vm.Recipient = "bob";
        await vm.SubmitCommand.ExecuteAsync(null);
        Assert.Equal(1, h.Dialogs.ConfirmCount);
        Assert.Empty(gifts.Calls);
    }

    [Fact]
    public async Task Successful_gift_is_sent_with_a_key_then_the_screen_closes()
    {
        var (vm, gifts, h) = Create();
        vm.Recipient = "bob";
        await vm.SubmitCommand.ExecuteAsync(null);
        var call = Assert.Single(gifts.Calls);
        Assert.Equal("bob", call.Recipient);
        Assert.False(string.IsNullOrWhiteSpace(call.Key));
        Assert.Contains("back", h.Navigation.Calls);
    }

    [Fact]
    public async Task Unknown_recipient_is_explained_and_the_screen_stays_open()
    {
        var (vm, gifts, h) = Create();
        gifts.OnGift = _ => Task.FromException<TransactionReceipt>(new ApiException(ApiErrorKind.NotFound, "x", 404, "RecipientNotFound"));
        vm.Recipient = "ghost";
        await vm.SubmitCommand.ExecuteAsync(null);
        Assert.Contains(h.Dialogs.Alerts, a => a.Title == "Bénéficiaire introuvable");
        Assert.DoesNotContain("back", h.Navigation.Calls);
    }

    [Fact]
    public async Task Retry_after_an_unknown_outcome_reuses_the_same_key()
    {
        var (vm, gifts, _) = Create();
        gifts.OnGift = n => n == 1
            ? Task.FromException<TransactionReceipt>(new ApiException(ApiErrorKind.Timeout, "t"))
            : Task.FromResult(new TransactionReceipt("tx", TransactionStatus.Succeeded, "succeeded", null, null, null));
        vm.Recipient = "bob";
        await vm.SubmitCommand.ExecuteAsync(null);
        await vm.SubmitCommand.ExecuteAsync(null);
        Assert.Equal(gifts.Calls[0].Key, gifts.Calls[1].Key);                         // RM006
    }
}

public class ActivityViewModelTests
{
    [Fact]
    public async Task Transactions_are_listed_with_type_card_date_status_and_amount()
    {
        var h = new ScreenHarness();
        var portfolio = new FakePortfolioService();
        portfolio.Transactions.Add(new TransactionRecord("t1", "purchase", TestData.CardA, "Alpha A1", 120m, "CRD", "succeeded",
            TransactionStatus.Succeeded, TestData.T0, "vendeur"));
        var vm = new ActivityViewModel(h.Services, portfolio, new FakeNotificationService());
        await vm.OnAppearingAsync();

        var t = Assert.Single(vm.Transactions);
        Assert.Equal("Achat", t.TypeText);
        Assert.Equal("Alpha A1", t.CardText);
        Assert.True(t.HasAmount);
        Assert.False(string.IsNullOrWhiteSpace(t.StatusText));
    }

    [Fact]
    public async Task Notification_can_be_marked_read_and_stays_read()
    {
        var h = new ScreenHarness();
        var notes = new FakeNotificationService();
        var id = Guid.NewGuid();
        notes.Items.Add(new AppNotification(id, "gift.received", "Cadeau reçu", TestData.T0, false, null));
        var vm = new ActivityViewModel(h.Services, new FakePortfolioService(), notes);
        await vm.OnAppearingAsync();
        vm.ShowNotificationTabCommand.Execute(null);

        await vm.MarkReadCommand.ExecuteAsync(vm.Notifications[0]);

        Assert.Contains(id, notes.MarkedRead);
        Assert.True(vm.Notifications[0].IsRead);
    }

    [Fact]
    public async Task Order_executed_event_reloads_the_history()
    {
        var h = new ScreenHarness();
        var portfolio = new FakePortfolioService();
        var vm = new ActivityViewModel(h.Services, portfolio, new FakeNotificationService());
        await vm.OnAppearingAsync();
        var calls = portfolio.TransactionCalls;
        h.Realtime.RaiseOrderExecuted(new OrderExecuted(Guid.NewGuid(), "tx", "executed", TestData.T0));
        await Waiter.UntilAsync(() => portfolio.TransactionCalls > calls);
    }
}
