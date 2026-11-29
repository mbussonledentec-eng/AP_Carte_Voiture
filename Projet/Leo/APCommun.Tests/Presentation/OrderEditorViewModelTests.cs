namespace APCommun.Tests.Presentation;

/// <summary>Couvre EF060–EF064, RM002/RM003 (validation locale avant envoi), EF035, RM006.</summary>
public class OrderEditorViewModelTests
{
    private static (OrderEditorViewModel Vm, FakeOrderService Orders, ScreenHarness H) Create(string side = "buy")
    {
        var h = new ScreenHarness();
        var orders = new FakeOrderService();
        var vm = new OrderEditorViewModel(h.Services, orders, new FakePortfolioService(), new IdempotencyKeys());
        vm.ApplyParameters(new Dictionary<string, object>
        {
            ["cardId"] = TestData.CardA.ToString(), ["cardName"] = "Alpha A1", ["side"] = side, ["price"] = ""
        });
        return (vm, orders, h);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("-5")]
    public async Task Invalid_threshold_is_rejected_locally_and_nothing_is_sent(string threshold)
    {
        var (vm, orders, _) = Create();
        await vm.OnAppearingAsync();
        vm.ThresholdText = threshold;
        await vm.SubmitCommand.ExecuteAsync(null);
        Assert.True(vm.HasValidationMessage);
        Assert.Empty(orders.Created);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1.5")]
    [InlineData("x")]
    public async Task Invalid_quantity_is_rejected_for_a_buy_order(string quantity)
    {
        var (vm, orders, _) = Create();
        await vm.OnAppearingAsync();
        vm.ThresholdText = "10";
        vm.QuantityText = quantity;
        await vm.SubmitCommand.ExecuteAsync(null);
        Assert.True(vm.HasValidationMessage);
        Assert.Empty(orders.Created);
    }

    [Fact]
    public async Task Invalid_expiry_is_rejected()
    {
        var (vm, orders, _) = Create();
        await vm.OnAppearingAsync();
        vm.ThresholdText = "10"; vm.ExpiryDaysText = "-3";
        await vm.SubmitCommand.ExecuteAsync(null);
        Assert.True(vm.HasValidationMessage);
        Assert.Empty(orders.Created);
    }

    [Fact]
    public async Task Valid_buy_order_is_sent_with_a_decimal_threshold_and_an_idempotency_key_then_the_screen_closes()
    {
        var (vm, orders, h) = Create();
        await vm.OnAppearingAsync();
        vm.ThresholdText = "12.5"; vm.QuantityText = "2"; vm.ExpiryDaysText = "7";
        await vm.SubmitCommand.ExecuteAsync(null);

        var (order, key) = Assert.Single(orders.Created);
        Assert.Equal(OrderSide.Buy, order.Side);
        Assert.Equal(12.5m, order.Threshold);
        Assert.Equal(2, order.Quantity);
        Assert.Equal(h.Clock.UtcNow.AddDays(7), order.ExpiresAt);
        Assert.False(string.IsNullOrWhiteSpace(key));
        Assert.Contains("back", h.Navigation.Calls);
    }

    [Fact]
    public async Task Unknown_outcome_keeps_the_screen_open_and_the_next_attempt_reuses_the_key()
    {
        var (vm, orders, h) = Create();
        await vm.OnAppearingAsync();
        vm.ThresholdText = "10";
        orders.CreateFailure = new ApiException(ApiErrorKind.Timeout, "timeout");
        await vm.SubmitCommand.ExecuteAsync(null);
        orders.CreateFailure = null;
        await vm.SubmitCommand.ExecuteAsync(null);

        Assert.Equal(2, orders.Created.Count);
        Assert.Equal(orders.Created[0].Key, orders.Created[1].Key);        // RM006 : pas de doublon
        Assert.Contains("back", h.Navigation.Calls);
    }

    [Fact]
    public async Task Sell_order_without_any_free_copy_shows_the_empty_state()
    {
        var (vm, orders, _) = Create("sell");
        await vm.OnAppearingAsync();
        Assert.True(vm.IsEmpty);                                           // RM003 : aucun exemplaire disponible
        Assert.Empty(orders.Created);
    }
}
