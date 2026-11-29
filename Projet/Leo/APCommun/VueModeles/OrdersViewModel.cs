using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace APCommun.VueModeles;

/// <summary>Ordre automatique affiché : le déclenchement reste exclusivement côté serveur (RM008).</summary>
public sealed class OrderItemViewModel
{
    public OrderItemViewModel(ConditionalOrder order) { Order = order; }

    public ConditionalOrder Order { get; }
    public Guid Id => Order.Id;
    public string CardName => string.IsNullOrWhiteSpace(Order.CardName) ? Strings.Get("Common.Unknown") : Order.CardName!;
    public string RuleText => Order.Side == OrderSide.Buy
        ? Strings.Get("Orders.Buy", Formatters.Money(Order.Threshold, null))
        : Strings.Get("Orders.Sell", Formatters.Money(Order.Threshold, null));
    public string QuantityText => Strings.Get("Orders.Quantity") + " : " + Order.Quantity.ToString(CultureInfo.CurrentCulture);
    public string StatusText => Order.Status == ConditionalOrderStatus.Unknown && !string.IsNullOrWhiteSpace(Order.RawStatus)
        ? Order.RawStatus : Formatters.OrderStatus(Order.Status);
    public string StatusSymbol => Order.Status switch
    {
        ConditionalOrderStatus.Active => "●",
        ConditionalOrderStatus.Executing => "◐",
        ConditionalOrderStatus.Executed => "✔",
        ConditionalOrderStatus.Cancelled => "✖",
        ConditionalOrderStatus.Expired => "⌛",
        ConditionalOrderStatus.Rejected => "⚠",
        _ => "?"
    };
    public string DatesText
    {
        get
        {
            var parts = new List<string>();
            if (Order.CreatedAt is not null) parts.Add(Formatters.LocalDateTime(Order.CreatedAt));
            if (Order.ExpiresAt is not null) parts.Add($"→ {Formatters.LocalDateTime(Order.ExpiresAt)}");
            return string.Join(" ", parts);
        }
    }
    public string ResultText => Order.ExecutedAt is { } at
        ? $"{Strings.Get("Status.Executed")} {Formatters.LocalDateTime(at)}" + (string.IsNullOrEmpty(Order.TransactionId) ? "" : $" · {Order.TransactionId}")
        : "";
    public bool HasResult => !string.IsNullOrEmpty(ResultText);
    /// <summary>Modifiable ou annulable uniquement dans les états autorisés par le serveur (RM007, EF043).</summary>
    public bool CanModify => Order.CanModify && Order.Status == ConditionalOrderStatus.Active;
    public string AccessibleDescription => $"{CardName}, {RuleText}, {QuantityText}, {StatusText}";
}

/// <summary>Liste des ordres automatiques, modification, annulation et rafraîchissement à l'exécution (EF042 à EF044).</summary>
public sealed partial class OrdersViewModel : ViewModelBase
{
    private readonly IOrderService _orders;
    private CancellationTokenSource? _loadCts;
    private bool _operationRunning;

    public OrdersViewModel(ScreenServices services, IOrderService orders) : base(services) { _orders = orders; }

    public ObservableCollection<OrderItemViewModel> Orders { get; } = new();

    [ObservableProperty] private bool _isRefreshing;

    protected override Task OnAppearedAsync() => LoadAsync(showSpinner: Orders.Count == 0);
    protected override void Subscribe() => Services.Realtime.OrderExecuted += OnExecuted;
    protected override void Unsubscribe() => Services.Realtime.OrderExecuted -= OnExecuted;
    protected override Task ResynchronizeAsync() => LoadAsync(showSpinner: false);

    protected override void OnConnectivityRestored()
    {
        if (IsOffline || IsError) _ = LoadAsync(showSpinner: true);
    }

    private void OnExecuted(OrderExecuted e) => Services.Dispatcher.Post(async () =>
    {
        await LoadAsync(showSpinner: false);
        if (IsContent) BannerMessage = Strings.Get("Orders.ExecutedNotice");
    });

    [RelayCommand] private Task RetryAsync() => LoadAsync(showSpinner: true);
    [RelayCommand] private Task RefreshAsync() => LoadAsync(showSpinner: false);

    private async Task LoadAsync(bool showSpinner)
    {
        _loadCts?.Cancel();
        var cts = _loadCts = new CancellationTokenSource();
        if (showSpinner && Orders.Count == 0) State = ScreenState.Loading;
        IsRefreshing = true;
        try
        {
            var list = await _orders.GetOrdersAsync(cts.Token);
            if (cts.IsCancellationRequested) return;
            Orders.Clear();
            foreach (var o in list) Orders.Add(new OrderItemViewModel(o));
            if (Orders.Count == 0) SetEmpty(); else SetContent();
        }
        catch (Exception ex) when (IsCancellation(ex)) { }
        catch (Exception ex) { if (!cts.IsCancellationRequested) SetLoadError(ex, hasContent: Orders.Count > 0); }
        finally { if (ReferenceEquals(_loadCts, cts)) IsRefreshing = false; }
    }

    private async Task<bool> RunExclusiveAsync(Func<Task> operation)
    {
        if (_operationRunning) return false;
        _operationRunning = true;
        IsBusy = true;
        try { await operation(); return true; }
        finally { _operationRunning = false; IsBusy = false; }
    }

    [RelayCommand]
    private Task EditAsync(OrderItemViewModel? item) => item is null ? Task.CompletedTask : RunExclusiveAsync(async () =>
    {
        if (!item.CanModify) { await LoadAsync(showSpinner: false); return; }
        var text = await Services.Dialogs.PromptAsync(Strings.Get("Orders.Edit"),
            item.Order.Side == OrderSide.Buy ? Strings.Get("Orders.ThresholdBuy") : Strings.Get("Orders.ThresholdSell"),
            Strings.Get("Common.Confirm"), Strings.Get("Common.Cancel"), item.Order.Threshold.ToString("0.##", CultureInfo.CurrentCulture), numeric: true);
        if (text is null) return;
        if (!Formatters.TryParseAmount(text, out var threshold) || threshold <= 0)
        {
            await Services.Dialogs.AlertAsync(Strings.Get("Orders.Edit"), Strings.Get("Orders.InvalidThreshold"));
            return;
        }
        try
        {
            await _orders.UpdateAsync(item.Id, threshold, item.Order.ExpiresAt);
            await Services.Dialogs.AlertAsync(Strings.Get("Orders.Edit"), Strings.Get("Orders.Updated"));
        }
        catch (ApiException ex) { await ReportOrderErrorAsync(ex, item); }
        await LoadAsync(showSpinner: false);
    });

    [RelayCommand]
    private Task CancelOrderAsync(OrderItemViewModel? item) => item is null ? Task.CompletedTask : RunExclusiveAsync(async () =>
    {
        if (!item.CanModify) { await LoadAsync(showSpinner: false); return; }
        if (!await Services.Dialogs.ConfirmAsync(Strings.Get("Orders.CancelTitle"), Strings.Get("Orders.CancelMessage"),
                Strings.Get("Orders.Cancel"), Strings.Get("Common.Cancel"))) return;
        try
        {
            await _orders.CancelAsync(item.Id);
            await Services.Dialogs.AlertAsync(Strings.Get("Orders.CancelTitle"), Strings.Get("Orders.Cancelled"));
        }
        catch (ApiException ex) { await ReportOrderErrorAsync(ex, item); }
        await LoadAsync(showSpinner: false);
    });

    /// <summary>
    /// Annulation ou modification concurrente d'une exécution : on relit l'état final du serveur et on ne
    /// prétend jamais à une annulation réussie si l'ordre a été exécuté entre-temps (REC10, 7.3).
    /// </summary>
    private async Task ReportOrderErrorAsync(ApiException ex, OrderItemViewModel item)
    {
        await LoadAsync(showSpinner: false);
        var current = Orders.FirstOrDefault(o => o.Id == item.Id);
        if (current is { Order.Status: ConditionalOrderStatus.Executed })
            await Services.Dialogs.AlertAsync(Strings.Get("Orders.CancelTitle"), Strings.Get("Orders.AlreadyExecuted"));
        else
            await ShowActionErrorAsync(ex);
    }
}
