using APCommun.Services.Infrastructure;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace APCommun.VueModeles;

/// <summary>
/// Création d'un ordre automatique d'achat (cours ≤ seuil) ou de vente (cours ≥ seuil). Seuil, quantité et expiration sont
/// validés avant envoi ; seuls les exemplaires possédés et éligibles sont proposés pour une vente (EF040, EF041).
/// </summary>
public sealed partial class OrderEditorViewModel : ViewModelBase, IParameterReceiver
{
    private readonly IOrderService _orders;
    private readonly IPortfolioService _portfolio;
    private readonly IdempotencyKeys _keys;
    private List<PortfolioCopy> _copies = new();
    private bool _loaded;

    public OrderEditorViewModel(ScreenServices services, IOrderService orders, IPortfolioService portfolio, IdempotencyKeys keys)
        : base(services)
    {
        _orders = orders; _portfolio = portfolio; _keys = keys;
    }

    public Guid CardId { get; private set; }
    public OrderSide Side { get; private set; } = OrderSide.Buy;

    [ObservableProperty] private string _cardName = "";
    [ObservableProperty] private string _thresholdText = "";
    [ObservableProperty] private string _quantityText = "1";
    [ObservableProperty] private string _expiryDaysText = "";
    [ObservableProperty] private string _validationMessage = "";
    [ObservableProperty] private IReadOnlyList<string> _copyLabels = Array.Empty<string>();
    [ObservableProperty] private int _selectedCopyIndex = -1;

    public bool IsSell => Side == OrderSide.Sell;
    public bool IsBuy => Side == OrderSide.Buy;
    public bool HasValidationMessage => !string.IsNullOrEmpty(ValidationMessage);
    public string Title => IsSell ? Strings.Get("Card.CreateSellOrder") : Strings.Get("Card.CreateBuyOrder");
    public string ThresholdLabel => IsSell ? Strings.Get("Orders.ThresholdSell") : Strings.Get("Orders.ThresholdBuy");
    public string EmptyText => Strings.Get("Card.NoCopies");

    partial void OnValidationMessageChanged(string value) => OnPropertyChanged(nameof(HasValidationMessage));

    public void ApplyParameters(IDictionary<string, object> parameters)
    {
        if (parameters.TryGetValue("cardId", out var id) && Guid.TryParse(id?.ToString(), out var cardId)) CardId = cardId;
        if (parameters.TryGetValue("cardName", out var name)) CardName = name?.ToString() ?? "";
        if (parameters.TryGetValue("side", out var side)) Side = StatusParser.Side(side?.ToString());
        if (parameters.TryGetValue("price", out var price) && !string.IsNullOrWhiteSpace(price?.ToString()) &&
            decimal.TryParse(price!.ToString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var p))
            ThresholdText = p.ToString("0.##", CultureInfo.CurrentCulture);
        _loaded = false;
        OnPropertyChanged(nameof(IsSell));
        OnPropertyChanged(nameof(IsBuy));
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(ThresholdLabel));
    }

    protected override async Task OnAppearedAsync()
    {
        if (_loaded) return;
        if (!IsSell) { SetContent(); _loaded = true; return; }

        State = ScreenState.Loading;
        try
        {
            var portfolio = await _portfolio.GetPortfolioAsync();
            _copies = portfolio.Positions.Where(p => p.CardId == CardId).SelectMany(p => p.Copies).Where(c => !c.IsEngaged).ToList();
            CopyLabels = _copies.Select((c, i) => c.Number is { Length: > 0 } n ? $"#{n}" : $"#{i + 1}").ToList();
            SelectedCopyIndex = _copies.Count > 0 ? 0 : -1;
            _loaded = true;
            if (_copies.Count == 0) SetEmpty(); else SetContent();
        }
        catch (Exception ex) { SetLoadError(ex, hasContent: false); }
    }

    [RelayCommand]
    private Task RetryAsync() { _loaded = false; return OnAppearedAsync(); }

    private bool Validate(out decimal threshold, out int quantity, out DateTimeOffset? expiry, out Guid? copyId)
    {
        threshold = 0; quantity = 1; expiry = null; copyId = null;
        if (!Formatters.TryParseAmount(ThresholdText, out threshold) || threshold <= 0)
        { ValidationMessage = Strings.Get("Orders.InvalidThreshold"); return false; }

        if (IsBuy)
        {
            if (!int.TryParse(QuantityText?.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out quantity) || quantity < 1)
            { ValidationMessage = Strings.Get("Orders.InvalidQuantity"); return false; }
        }
        else
        {
            if (SelectedCopyIndex < 0 || SelectedCopyIndex >= _copies.Count)
            { ValidationMessage = Strings.Get("Card.NoCopies"); return false; }
            copyId = _copies[SelectedCopyIndex].Id;
            quantity = 1; // un ordre de vente porte sur un exemplaire précis
        }

        if (!string.IsNullOrWhiteSpace(ExpiryDaysText))
        {
            if (!int.TryParse(ExpiryDaysText.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out var days) || days < 1)
            { ValidationMessage = Strings.Get("Orders.InvalidExpiry"); return false; }
            expiry = Services.Clock.UtcNow.AddDays(days);
        }
        ValidationMessage = "";
        return true;
    }

    /// <summary>Désactivée pendant l'envoi : pas de double création (EF035).</summary>
    [RelayCommand]
    private async Task SubmitAsync()
    {
        if (!Validate(out var threshold, out var quantity, out var expiry, out var copyId)) return;

        IsBusy = true;
        var intent = $"order:{Side}:{CardId}:{copyId}:{threshold.ToString(CultureInfo.InvariantCulture)}:{quantity}:{ExpiryDaysText?.Trim()}";
        try
        {
            await _orders.CreateAsync(new NewOrder(Side, CardId, copyId, threshold, quantity, expiry), _keys.GetOrCreate(intent));
            _keys.Release(intent);
            await Services.Dialogs.AlertAsync(Title, Strings.Get("Orders.Created"));
            await Services.Navigation.GoBackAsync();
        }
        catch (ApiException ex) when (ex.IsOutcomeUnknown)
        {
            // Résultat inconnu : la clé est conservée, une nouvelle validation ne créera pas de doublon.
            await ShowActionErrorAsync(ex);
        }
        catch (ApiException ex)
        {
            _keys.Release(intent);
            await ShowActionErrorAsync(ex);
        }
        finally { IsBusy = false; }
    }
}
