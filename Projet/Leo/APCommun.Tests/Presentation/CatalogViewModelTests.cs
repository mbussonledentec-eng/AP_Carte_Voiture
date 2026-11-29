namespace APCommun.Tests.Presentation;

/// <summary>Couvre EF010–EF015, EF040–EF042, UX002 (états), UX007 (conservation du contexte), ENF010 (abonnements).</summary>
public class CatalogViewModelTests
{
    private static (CatalogViewModel Vm, FakeCatalogService Catalog, ScreenHarness H) Create()
    {
        var h = new ScreenHarness();
        var catalog = new FakeCatalogService();
        return (new CatalogViewModel(h.Services, catalog), catalog, h);
    }

    [Fact]
    public async Task Loading_the_catalog_shows_the_cards_in_the_content_state()
    {
        var (vm, _, _) = Create();
        await vm.OnAppearingAsync();
        Assert.True(vm.IsContent);
        Assert.Equal(8, vm.Cards.Count);
    }

    [Fact]
    public async Task Empty_result_shows_the_empty_state()
    {
        var (vm, catalog, _) = Create();
        catalog.Page = q => new PagedResult<Card>(Array.Empty<Card>(), 1, q.PageSize, 0, false);
        await vm.OnAppearingAsync();
        Assert.True(vm.IsEmpty);
    }

    [Fact]
    public async Task Server_error_without_data_shows_the_error_state_with_a_retry_action()
    {
        var (vm, catalog, _) = Create();
        catalog.Failure = new ApiException(ApiErrorKind.Server, "boom", 500);
        await vm.OnAppearingAsync();
        Assert.True(vm.IsError);
        Assert.False(string.IsNullOrWhiteSpace(vm.ErrorMessage));
        Assert.False(string.IsNullOrWhiteSpace(vm.ErrorAction));
    }

    [Fact]
    public async Task Network_error_without_data_shows_the_offline_state_and_retry_recovers()
    {
        var (vm, catalog, _) = Create();
        catalog.Failure = new ApiException(ApiErrorKind.Network, "down");
        await vm.OnAppearingAsync();
        Assert.True(vm.IsOffline);

        catalog.Failure = null;
        await vm.RetryCommand.ExecuteAsync(null);
        Assert.True(vm.IsContent);
    }

    [Fact]
    public async Task Failure_after_content_keeps_the_last_known_data_with_a_banner()
    {
        var (vm, catalog, _) = Create();
        await vm.OnAppearingAsync();
        catalog.Failure = new ApiException(ApiErrorKind.Network, "down");
        await vm.RefreshCommand.ExecuteAsync(null);
        Assert.True(vm.IsContent);
        Assert.Equal(8, vm.Cards.Count);
        Assert.True(vm.HasBanner);
    }

    [Fact]
    public async Task Search_is_debounced_and_sent_to_the_server()
    {
        var (vm, catalog, h) = Create();
        h.Options.SearchDebounceMs = 100;
        await vm.OnAppearingAsync();
        var before = catalog.GetCardsCalls;
        vm.SearchText = "a"; vm.SearchText = "al"; vm.SearchText = "alp";   // frappes rapprochées
        await Waiter.UntilAsync(() => catalog.GetCardsCalls > before);
        await Task.Delay(250);
        Assert.Equal(before + 1, catalog.GetCardsCalls);                    // une seule requête (EF011)
    }

    [Fact]
    public async Task Realtime_quote_updates_the_matching_card_and_marks_it_live()
    {
        var (vm, catalog, h) = Create();
        var target = catalog.Page(new CardQuery(null, null, null, null, null, 1, 20)).Items[0];
        await vm.OnAppearingAsync();

        h.Realtime.RaiseQuote(TestData.Quote(target.Id, 999m, TestData.T0.AddMinutes(1)));

        var item = vm.Cards.First(c => c.Id == target.Id);
        Assert.Equal(999m, item.Price);
        Assert.False(item.IsStale);
    }

    [Fact]
    public async Task Out_of_order_quote_is_ignored()
    {
        var (vm, catalog, h) = Create();
        var target = catalog.Page(new CardQuery(null, null, null, null, null, 1, 20)).Items[0];
        await vm.OnAppearingAsync();
        h.Realtime.RaiseQuote(TestData.Quote(target.Id, 500m, TestData.T0.AddMinutes(5)));
        h.Realtime.RaiseQuote(TestData.Quote(target.Id, 1m, TestData.T0.AddMinutes(2)));   // plus ancien : reçu en retard
        Assert.Equal(500m, vm.Cards.First(c => c.Id == target.Id).Price);
    }

    [Fact]
    public async Task Prices_are_flagged_stale_when_the_stream_is_lost_and_never_shown_as_live()
    {
        var (vm, _, h) = Create();
        await vm.OnAppearingAsync();
        h.Realtime.State = RealtimeState.Reconnecting;
        Assert.All(vm.Cards.Where(c => c.HasPrice), c => Assert.True(c.IsStale));
        Assert.False(vm.IsRealtimeLive);
    }

    [Fact]
    public async Task Reconnection_triggers_a_rest_resynchronisation()
    {
        var (vm, catalog, h) = Create();
        await vm.OnAppearingAsync();
        var before = catalog.GetCardsCalls;
        h.Realtime.RaiseReconnected();
        await Waiter.UntilAsync(() => catalog.GetCardsCalls > before);
    }

    [Fact]
    public async Task Subscriptions_exist_only_while_the_screen_is_visible()
    {
        var (vm, _, h) = Create();
        Assert.Equal(0, h.Realtime.QuoteSubscribers);
        await vm.OnAppearingAsync();
        Assert.Equal(1, h.Realtime.QuoteSubscribers);
        vm.OnDisappearing();
        Assert.Equal(0, h.Realtime.QuoteSubscribers);                       // ENF010
    }

    [Fact]
    public async Task Returning_to_the_screen_keeps_the_search_context()
    {
        var (vm, catalog, _) = Create();
        await vm.OnAppearingAsync();
        vm.OnDisappearing();
        var calls = catalog.GetCardsCalls;
        await vm.OnAppearingAsync();
        Assert.Equal(calls, catalog.GetCardsCalls);                         // UX007 : pas de rechargement complet
        Assert.Equal(8, vm.Cards.Count);
    }
}
