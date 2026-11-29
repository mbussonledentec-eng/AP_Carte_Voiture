using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace APCommun.VueModeles;

/// <summary>Position du portefeuille. Tous les montants viennent du serveur : aucun recalcul local (RM010, RM012).</summary>
public sealed class PositionItemViewModel
{
    public PositionItemViewModel(PortfolioPosition position) { Position = position; }

    public PortfolioPosition Position { get; }
    public Guid CardId => Position.CardId;
    public string Name => Position.Name;
    public string? ImageUrl => Position.ImageUrl;
    public string QuantityText => Strings.Get("Portfolio.Quantity", Position.Quantity);

    /// <summary>Coût nul ou absent : libellé explicite, pas de pourcentage trompeur (EF052).</summary>
    public bool HasCost => Position.AcquisitionCost is > 0;
    public string CostText => HasCost ? Formatters.Money(Position.AcquisitionCost, Position.Currency) : Strings.Get("Portfolio.CostUnknown");
    public string ValueText => Formatters.Money(Position.CurrentValue, Position.Currency);
    public string GainText => $"{Formatters.Direction(Position.Gain)} {Formatters.SignedMoney(Position.Gain, Position.Currency)}";
    public string GainPercentText => HasCost ? Formatters.SignedPercent(Position.GainPercent) : "—";
    public string GainLabel => Formatters.DirectionLabel(Position.Gain);

    public string AccessibleDescription =>
        $"{Name}, {QuantityText}, {Strings.Get("Portfolio.Cost")} {CostText}, {Strings.Get("Portfolio.Value")} {ValueText}, {GainLabel} {GainText}" +
        (HasCost ? $", {GainPercentText}" : "");
}

/// <summary>
/// Portefeuille : valeur actuelle, coût, gain ou perte par position et au total (EF050 à EF053).
/// La valorisation est relue auprès du serveur après un cours, un ordre exécuté ou un cadeau reçu ; elle n'est jamais calculée ici.
/// </summary>
public sealed partial class PortfolioViewModel : ViewModelBase
{
    private readonly IPortfolioService _portfolio;
    private CancellationTokenSource? _loadCts;
    private CancellationTokenSource? _debounceCts;

    public PortfolioViewModel(ScreenServices services, IPortfolioService portfolio) : base(services)
    {
        _portfolio = portfolio;
    }

    public ObservableCollection<PositionItemViewModel> Positions { get; } = new();

    [ObservableProperty] private string _totalValueText = "—";
    [ObservableProperty] private string _totalCostText = "—";
    [ObservableProperty] private string _performanceText = "—";
    [ObservableProperty] private string _performancePercentText = "—";
    [ObservableProperty] private string _performanceLabel = "";
    [ObservableProperty] private string _updatedText = "";
    [ObservableProperty] private bool _isRefreshing;
    [ObservableProperty] private string _accessibleSummary = "";

    protected override async Task OnAppearedAsync()
    {
        if (Positions.Count == 0 && _portfolio.TryGetCachedPortfolio() is { } cached) Apply(cached);
        await LoadAsync(showSpinner: Positions.Count == 0);
    }

    protected override void Subscribe()
    {
        Services.Realtime.QuoteUpdated += OnQuote;
        Services.Realtime.OrderExecuted += OnOrderExecuted;
        Services.Realtime.GiftReceived += OnGiftReceived;
        Services.Realtime.OfferUpdated += OnOfferUpdated;
    }

    protected override void Unsubscribe()
    {
        Services.Realtime.QuoteUpdated -= OnQuote;
        Services.Realtime.OrderExecuted -= OnOrderExecuted;
        Services.Realtime.GiftReceived -= OnGiftReceived;
        Services.Realtime.OfferUpdated -= OnOfferUpdated;
    }

    protected override void OnDisappeared() => _debounceCts?.Cancel();

    protected override Task ResynchronizeAsync() => LoadAsync(showSpinner: false);

    protected override void OnConnectivityRestored()
    {
        if (IsOffline || IsError) _ = LoadAsync(showSpinner: true);
    }

    private void OnQuote(Quote quote) => Services.Dispatcher.Post(() =>
    {
        // Un cours ne concerne le portefeuille que s'il porte sur une carte possédée.
        if (Positions.Any(p => p.CardId == quote.CardId)) ScheduleRefresh();
    });

    private void OnOrderExecuted(OrderExecuted e) => Services.Dispatcher.Post(ScheduleRefresh);
    private void OnGiftReceived(GiftReceived e) => Services.Dispatcher.Post(ScheduleRefresh);
    private void OnOfferUpdated(OfferUpdate e) => Services.Dispatcher.Post(ScheduleRefresh);

    /// <summary>Regroupe les rafraîchissements rapprochés (une rafale de cours = une seule relecture).</summary>
    private void ScheduleRefresh()
    {
        _debounceCts?.Cancel();
        var cts = _debounceCts = new CancellationTokenSource();
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(Services.Options.ValuationRefresh, cts.Token);
                Services.Dispatcher.Post(() => _ = LoadAsync(showSpinner: false));
            }
            catch (OperationCanceledException) { }
        });
    }

    [RelayCommand]
    private Task RetryAsync() => LoadAsync(showSpinner: true);

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync(showSpinner: false);

    private async Task LoadAsync(bool showSpinner)
    {
        _loadCts?.Cancel();
        var cts = _loadCts = new CancellationTokenSource();
        if (showSpinner && Positions.Count == 0) State = ScreenState.Loading;
        IsRefreshing = true;
        try
        {
            var portfolio = await _portfolio.GetPortfolioAsync(cts.Token);
            if (cts.IsCancellationRequested) return;
            Apply(portfolio);
        }
        catch (Exception ex) when (IsCancellation(ex)) { }
        catch (Exception ex) { if (!cts.IsCancellationRequested) SetLoadError(ex, hasContent: Positions.Count > 0); }
        finally { if (ReferenceEquals(_loadCts, cts)) IsRefreshing = false; }
    }

    private void Apply(Portfolio portfolio)
    {
        Positions.Clear();
        foreach (var position in portfolio.Positions) Positions.Add(new PositionItemViewModel(position));

        TotalValueText = Formatters.Money(portfolio.TotalValue, portfolio.Currency);
        TotalCostText = portfolio.TotalCost is > 0 ? Formatters.Money(portfolio.TotalCost, portfolio.Currency) : Strings.Get("Portfolio.CostUnknown");
        PerformanceText = $"{Formatters.Direction(portfolio.Gain)} {Formatters.SignedMoney(portfolio.Gain, portfolio.Currency)}";
        PerformancePercentText = portfolio.TotalCost is > 0 ? Formatters.SignedPercent(portfolio.GainPercent) : "—";
        PerformanceLabel = Formatters.DirectionLabel(portfolio.Gain);
        UpdatedText = Strings.Get("Card.UpdatedAt", Formatters.LocalTime(Services.Clock.UtcNow));
        AccessibleSummary = $"{Strings.Get("Portfolio.TotalValue")} {TotalValueText}, {Strings.Get("Portfolio.Performance")} {PerformanceLabel} {PerformanceText} {PerformancePercentText}";

        if (Positions.Count == 0) SetEmpty(); else SetContent();
    }

    [RelayCommand]
    private Task OpenCardAsync(PositionItemViewModel? item) =>
        item is null ? Task.CompletedTask
            : Services.Navigation.GoToAsync("card", new Dictionary<string, object> { ["cardId"] = item.CardId });

    /// <summary>Historique des transactions liées à une carte (EF054).</summary>
    [RelayCommand]
    private Task ShowHistoryAsync(PositionItemViewModel? item) =>
        item is null ? Task.CompletedTask
            : Services.Navigation.GoToAsync("activity", new Dictionary<string, object> { ["cardId"] = item.CardId, ["cardName"] = item.Name });
}
