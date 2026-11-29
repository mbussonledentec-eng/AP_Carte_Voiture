using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace APCommun.VueModeles;

public sealed class TransactionItemViewModel
{
    public TransactionItemViewModel(TransactionRecord record) { Record = record; }

    public TransactionRecord Record { get; }
    public Guid? CardId => Record.CardId;

    public string TypeText
    {
        get
        {
            var t = (Record.Type ?? "").ToLowerInvariant();
            if (t.Contains("gift") || t.Contains("cadeau")) return "Cadeau";
            if (t.Contains("reserv")) return "Réservation";
            if (t.Contains("sell") || t.Contains("sale") || t.Contains("vente")) return "Vente";
            if (t.Contains("buy") || t.Contains("purchase") || t.Contains("achat")) return "Achat";
            return string.IsNullOrWhiteSpace(Record.Type) ? Strings.Get("Common.Unknown") : Record.Type;
        }
    }
    public string CardText => string.IsNullOrWhiteSpace(Record.CardName) ? "—" : Record.CardName!;
    public string DateText => Formatters.LocalDateTime(Record.Date);
    public string StatusText => Record.Status == TransactionStatus.Unknown && !string.IsNullOrWhiteSpace(Record.RawStatus)
        ? Record.RawStatus : Formatters.TransactionStatus(Record.Status);
    public string AmountText => Record.Amount is null ? "" : Formatters.Money(Record.Amount, Record.Currency);
    public bool HasAmount => Record.Amount is not null;
    public string CounterpartyText => Record.Counterparty ?? "";
    public bool HasCounterparty => !string.IsNullOrWhiteSpace(Record.Counterparty);
    public string AccessibleDescription => $"{TypeText}, {CardText}, {DateText}, {StatusText}" + (HasAmount ? $", {AmountText}" : "");
}

public sealed partial class NotificationItemViewModel : ObservableObject
{
    public NotificationItemViewModel(AppNotification notification)
    {
        Notification = notification;
        _isRead = notification.IsRead;
    }

    public AppNotification Notification { get; }
    public Guid Id => Notification.Id;
    public string Message => string.IsNullOrWhiteSpace(Notification.Message) ? Notification.Type : Notification.Message;
    public string DateText => Formatters.LocalDateTime(Notification.CreatedAt);

    [ObservableProperty] [NotifyPropertyChangedFor(nameof(ReadText), nameof(CanMarkRead))] private bool _isRead;
    public string ReadText => IsRead ? Strings.Get("Activity.Read") : Strings.Get("Activity.Unread");
    public bool CanMarkRead => !IsRead;
    public string AccessibleDescription => $"{Message}, {DateText}, {ReadText}";
}

/// <summary>Historique chronologique des opérations et notifications (EF062 à EF064, EF054 via le filtre par carte).</summary>
public sealed partial class ActivityViewModel : ViewModelBase, IParameterReceiver
{
    private readonly IPortfolioService _portfolio;
    private readonly INotificationService _notifications;
    private readonly HashSet<string> _seen = new();
    private CancellationTokenSource? _loadCts;
    private Guid? _cardFilter;
    private int _page = 1;
    private bool _loadedOnce;

    public ActivityViewModel(ScreenServices services, IPortfolioService portfolio, INotificationService notifications) : base(services)
    {
        _portfolio = portfolio; _notifications = notifications;
    }

    public ObservableCollection<TransactionItemViewModel> Transactions { get; } = new();
    public ObservableCollection<NotificationItemViewModel> Notifications { get; } = new();

    [ObservableProperty] private bool _showNotifications;
    [ObservableProperty] private bool _hasMore;
    [ObservableProperty] private bool _isLoadingMore;
    [ObservableProperty] private bool _isRefreshing;
    [ObservableProperty] private string _filterText = "";

    public bool HasFilter => _cardFilter is not null;
    public bool ShowTransactions => !ShowNotifications;
    public int UnreadCount => Notifications.Count(n => !n.IsRead);
    public string NotificationsTabText => UnreadCount > 0 ? $"{Strings.Get("Activity.Notifications")} ({UnreadCount})" : Strings.Get("Activity.Notifications");
    public bool NoNotifications => Notifications.Count == 0;
    public bool NoTransactions => Transactions.Count == 0;

    partial void OnShowNotificationsChanged(bool value) => OnPropertyChanged(nameof(ShowTransactions));

    public void ApplyParameters(IDictionary<string, object> parameters)
    {
        _cardFilter = parameters.TryGetValue("cardId", out var id) && Guid.TryParse(id?.ToString(), out var g) ? g : null;
        FilterText = parameters.TryGetValue("cardName", out var name) && _cardFilter is not null ? $"{Strings.Get("Portfolio.History")} : {name}" : "";
        _loadedOnce = false;
        OnPropertyChanged(nameof(HasFilter));
    }

    protected override Task OnAppearedAsync() => LoadAsync(showSpinner: !_loadedOnce);

    protected override void Subscribe()
    {
        Services.Realtime.OrderExecuted += OnOrderExecuted;
        Services.Realtime.GiftReceived += OnGiftReceived;
    }

    protected override void Unsubscribe()
    {
        Services.Realtime.OrderExecuted -= OnOrderExecuted;
        Services.Realtime.GiftReceived -= OnGiftReceived;
    }

    protected override Task ResynchronizeAsync() => LoadAsync(showSpinner: false);

    protected override void OnConnectivityRestored()
    {
        if (IsOffline || IsError) _ = LoadAsync(showSpinner: true);
    }

    private void OnOrderExecuted(OrderExecuted e) => Services.Dispatcher.Post(() => _ = LoadAsync(showSpinner: false));

    private void OnGiftReceived(GiftReceived e) => Services.Dispatcher.Post(async () =>
    {
        await LoadAsync(showSpinner: false);
        if (IsContent || IsEmpty) BannerMessage = Strings.Get("Activity.GiftReceived");
    });

    [RelayCommand] private Task RetryAsync() => LoadAsync(showSpinner: true);
    [RelayCommand] private Task RefreshAsync() => LoadAsync(showSpinner: false);

    [RelayCommand] private void ShowTransactionTab() => ShowNotifications = false;
    [RelayCommand] private void ShowNotificationTab() => ShowNotifications = true;

    [RelayCommand]
    private async Task ClearFilterAsync()
    {
        _cardFilter = null;
        FilterText = "";
        OnPropertyChanged(nameof(HasFilter));
        await LoadAsync(showSpinner: true);
    }

    private async Task LoadAsync(bool showSpinner)
    {
        _loadCts?.Cancel();
        var cts = _loadCts = new CancellationTokenSource();
        var ct = cts.Token;
        if (showSpinner && Transactions.Count == 0 && Notifications.Count == 0) State = ScreenState.Loading;
        IsRefreshing = true;
        try
        {
            var txTask = _portfolio.GetTransactionsAsync(1, Services.Options.PageSize, ct);
            // Les notifications sont secondaires : leur échec ne bloque pas l'historique.
            var notifTask = _notifications.GetAsync(ct);

            var page = await txTask;
            if (ct.IsCancellationRequested) return;
            _page = 1;
            Transactions.Clear();
            _seen.Clear();
            AddTransactions(page.Items);
            HasMore = page.HasMore;

            try
            {
                var notes = await notifTask;
                if (!ct.IsCancellationRequested)
                {
                    Notifications.Clear();
                    foreach (var n in notes) Notifications.Add(new NotificationItemViewModel(n));
                }
            }
            catch (Exception ex) when (IsCancellation(ex)) { return; }
            catch (Exception) { /* notifications indisponibles : l'historique reste affiché */ }

            _loadedOnce = true;
            RaiseCounts();
            if (Transactions.Count == 0 && Notifications.Count == 0) SetEmpty(); else SetContent();
        }
        catch (Exception ex) when (IsCancellation(ex)) { }
        catch (Exception ex) { if (!ct.IsCancellationRequested) SetLoadError(ex, hasContent: Transactions.Count > 0 || Notifications.Count > 0); }
        finally { if (ReferenceEquals(_loadCts, cts)) IsRefreshing = false; }
    }

    private void AddTransactions(IEnumerable<TransactionRecord> records)
    {
        foreach (var r in records)
        {
            if (_cardFilter is { } filter && r.CardId != filter) continue;
            var key = string.IsNullOrEmpty(r.Id) ? $"{r.Type}|{r.CardId}|{r.Date:O}|{r.Amount}" : r.Id;
            if (!_seen.Add(key)) continue; // aucun doublon à la pagination
            Transactions.Add(new TransactionItemViewModel(r));
        }
    }

    [RelayCommand]
    private async Task LoadMoreAsync()
    {
        if (IsLoadingMore || !HasMore) return;
        IsLoadingMore = true;
        try
        {
            var next = _page + 1;
            var page = await _portfolio.GetTransactionsAsync(next, Services.Options.PageSize);
            _page = next;
            AddTransactions(page.Items);
            HasMore = page.HasMore;
            RaiseCounts();
        }
        catch (Exception ex) { SetLoadError(ex, hasContent: true); }
        finally { IsLoadingMore = false; }
    }

    [RelayCommand]
    private async Task MarkReadAsync(NotificationItemViewModel? item)
    {
        if (item is null || item.IsRead) return;
        try
        {
            await _notifications.MarkReadAsync(item.Id);
            item.IsRead = true;
            RaiseCounts();
        }
        catch (ApiException ex) { await ShowActionErrorAsync(ex); }
    }

    private void RaiseCounts()
    {
        OnPropertyChanged(nameof(UnreadCount));
        OnPropertyChanged(nameof(NotificationsTabText));
        OnPropertyChanged(nameof(NoNotifications));
        OnPropertyChanged(nameof(NoTransactions));
    }
}
