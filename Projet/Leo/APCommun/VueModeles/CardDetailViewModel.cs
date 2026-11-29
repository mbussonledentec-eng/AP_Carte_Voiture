using System.Collections.ObjectModel;
using APCommun.Services.Infrastructure;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace APCommun.VueModeles;

public sealed record HistoryRange(string Label, int Points);

/// <summary>
/// Fiche carte : cours en temps réel, historique, offres, achat, vente, réservation, ordres et cadeau.
/// Chaque opération transactionnelle est confirmée avant envoi, protégée contre la double soumission et accompagnée d'une
/// clé d'idempotence réutilisée tant que le résultat reste inconnu (EF030 à EF036, RM005, RM006, section 7.3).
/// </summary>
public sealed partial class CardDetailViewModel : ViewModelBase, IParameterReceiver
{
    private readonly ICatalogService _catalog;
    private readonly IMarketService _market;
    private readonly IPortfolioService _portfolio;
    private readonly IdempotencyKeys _keys;
    private readonly ITicker _ticker;
    private readonly HashSet<Guid> _expiryHandled = new();
    private CancellationTokenSource? _loadCts;
    private Guid _loadedCardId;
    private bool _operationRunning;

    public CardDetailViewModel(ScreenServices services, ICatalogService catalog, IMarketService market,
        IPortfolioService portfolio, IdempotencyKeys keys, ITicker ticker) : base(services)
    {
        _catalog = catalog; _market = market; _portfolio = portfolio; _keys = keys; _ticker = ticker;
        Ranges = new[] { new HistoryRange("20", 20), new HistoryRange("50", 50), new HistoryRange("100", 100) };
        _selectedRange = Ranges[1];
        Header = new CardItemViewModel(new Card(Guid.Empty, "", "", null, null, null, null, null, null, null, null, "", null));
        _ticker.Tick += OnTick;
    }

    public Guid CardId { get; private set; }
    public CardItemViewModel Header { get; private set; }
    public ObservableCollection<OfferItemViewModel> Offers { get; } = new();
    public IReadOnlyList<HistoryRange> Ranges { get; }

    [ObservableProperty] private string? _year;
    [ObservableProperty] private string? _circulationText;
    [ObservableProperty] private string? _variant;
    [ObservableProperty] private HistoryRange _selectedRange;
    [ObservableProperty] private IReadOnlyList<Quote> _historyPoints = Array.Empty<Quote>();
    [ObservableProperty] private string _historyBounds = "";
    [ObservableProperty] private string _historyRangeText = "";
    [ObservableProperty] private bool _historyUnavailable;

    public bool HasOffers => Offers.Count > 0;
    public bool HasHistory => HistoryPoints.Count > 1;
    public bool HasYear => !string.IsNullOrWhiteSpace(Year);
    public bool HasCirculation => !string.IsNullOrWhiteSpace(CirculationText);
    public bool HasVariant => !string.IsNullOrWhiteSpace(Variant);
    public string LiveBadge => Header.HasPrice ? (IsRealtimeLive ? $"● {Strings.Get("Card.Live")}" : $"○ {Strings.Get("Card.Stale")}") : "";

    // ───────── Paramètres de navigation ─────────
    public void ApplyParameters(IDictionary<string, object> parameters)
    {
        if (parameters.TryGetValue("cardId", out var raw) && Guid.TryParse(raw?.ToString(), out var id)) CardId = id;
    }

    // ───────── Cycle de vie ─────────
    protected override async Task OnAppearedAsync()
    {
        _ticker.Start();
        if (CardId == Guid.Empty) { SetEmpty(); return; }
        if (_loadedCardId == CardId && IsContent)
        {
            await LoadOffersAsync(quiet: true); // revalidation au retour sur l'écran
            return;
        }
        await LoadAllAsync(initial: true);
    }

    protected override void OnDisappeared() => _ticker.Stop();

    protected override void Subscribe()
    {
        Services.Realtime.QuoteUpdated += OnQuote;
        Services.Realtime.OfferUpdated += OnOffer;
        Services.Realtime.ReservationUpdated += OnReservation;
    }

    protected override void Unsubscribe()
    {
        Services.Realtime.QuoteUpdated -= OnQuote;
        Services.Realtime.OfferUpdated -= OnOffer;
        Services.Realtime.ReservationUpdated -= OnReservation;
    }

    protected override void OnRealtimeStateChangedCore(RealtimeState state)
    {
        Header.IsStale = state != RealtimeState.Connected;
        OnPropertyChanged(nameof(LiveBadge));
    }

    /// <summary>Après reconnexion : l'état de référence est rechargé par REST avant de reprendre les événements (7.2).</summary>
    protected override Task ResynchronizeAsync() => CardId == Guid.Empty ? Task.CompletedTask : LoadAllAsync(initial: false);

    protected override void OnConnectivityRestored()
    {
        if ((IsOffline || IsError) && CardId != Guid.Empty) _ = LoadAllAsync(initial: true);
    }

    // ───────── Chargement ─────────
    [RelayCommand]
    private Task RetryAsync() => LoadAllAsync(initial: true);

    [RelayCommand]
    private Task RefreshAsync() => LoadAllAsync(initial: false);

    private async Task LoadAllAsync(bool initial)
    {
        _loadCts?.Cancel();
        var cts = _loadCts = new CancellationTokenSource();
        var ct = cts.Token;
        var id = CardId;
        if (initial && !IsContent) State = ScreenState.Loading;

        var cardTask = _catalog.GetCardAsync(id, ct);
        var quotesTask = _catalog.GetQuotesAsync(id, SelectedRange.Points, ct);
        var offersTask = _catalog.GetOffersAsync(id, ct);

        try
        {
            var card = await cardTask;
            if (ct.IsCancellationRequested) return;
            ApplyCard(card);
            _loadedCardId = id;
            SetContent();
        }
        catch (Exception ex) when (IsCancellation(ex)) { return; }
        catch (Exception ex)
        {
            if (ct.IsCancellationRequested) return;
            SetLoadError(ex, hasContent: IsContent && _loadedCardId == id);
        }

        try
        {
            var history = await quotesTask;
            if (!ct.IsCancellationRequested) ApplyHistory(history);
        }
        catch (Exception ex) when (IsCancellation(ex)) { return; }
        catch (Exception) { HistoryUnavailable = true; }

        try
        {
            var offers = await offersTask;
            if (!ct.IsCancellationRequested) ApplyOffers(offers);
        }
        catch (Exception ex) when (IsCancellation(ex)) { return; }
        catch (Exception ex) { if (IsContent) BannerMessage = ErrorCatalog.Describe(ex).Message; }
    }

    private void ApplyCard(Card card)
    {
        Header.Apply(card);
        Header.IsStale = !IsRealtimeLive;
        Year = card.Year is { } y ? Strings.Get("Card.Year", y) : null;
        CirculationText = card.Circulation is { } c ? Strings.Get("Card.Circulation", c.ToString("N0", CultureInfo.CurrentCulture)) : null;
        Variant = string.IsNullOrWhiteSpace(card.Variant) ? null : card.Variant;
        OnPropertyChanged(nameof(Header));
        OnPropertyChanged(nameof(HasYear));
        OnPropertyChanged(nameof(HasCirculation));
        OnPropertyChanged(nameof(HasVariant));
        OnPropertyChanged(nameof(LiveBadge));
    }

    private void ApplyHistory(QuoteHistory history)
    {
        HistoryUnavailable = false;
        HistoryPoints = history.Points;
        if (history.Points.Count > 0)
        {
            var min = history.Points.Min(p => p.Price);
            var max = history.Points.Max(p => p.Price);
            var currency = history.Points[^1].Currency;
            HistoryBounds = $"{Formatters.Money(min, currency)} – {Formatters.Money(max, currency)}";
            HistoryRangeText = $"{Formatters.LocalDateTime(history.Points[0].Timestamp)} → {Formatters.LocalDateTime(history.Points[^1].Timestamp)}";
        }
        else { HistoryBounds = ""; HistoryRangeText = ""; }
        // Fiche sans prix propre : on retient le dernier cours de l'historique, avec son horodatage.
        if (!Header.HasPrice && history.Current is { } current) Header.ApplyQuote(current);
        OnPropertyChanged(nameof(HasHistory));
        OnPropertyChanged(nameof(LiveBadge));
    }

    partial void OnSelectedRangeChanged(HistoryRange value)
    {
        if (CardId != Guid.Empty && IsActive) _ = ReloadHistoryAsync();
    }

    private async Task ReloadHistoryAsync()
    {
        try { ApplyHistory(await _catalog.GetQuotesAsync(CardId, SelectedRange.Points)); }
        catch (Exception) { HistoryUnavailable = true; }
    }

    private async Task LoadOffersAsync(bool quiet = false)
    {
        try { ApplyOffers(await _catalog.GetOffersAsync(CardId)); }
        catch (Exception ex) when (!quiet) { BannerMessage = ErrorCatalog.Describe(ex).Message; }
        catch (Exception) { /* revalidation silencieuse */ }
    }

    private void ApplyOffers(IReadOnlyList<Offer> offers)
    {
        var me = Services.Session.CurrentUser;
        Offers.Clear();
        _expiryHandled.Clear();
        foreach (var offer in offers.Where(o => o.Status != OfferStatus.Draft))
        {
            var known = _market.GetKnownReservation(offer.Id);
            // Une réservation locale devenue inactive côté serveur est oubliée.
            if (known is not null && offer.Status != OfferStatus.Reserved) { _market.ForgetReservation(offer.Id); known = null; }
            Offers.Add(new OfferItemViewModel(offer, me, known, Services.Clock));
        }
        OnPropertyChanged(nameof(HasOffers));
    }

    // ───────── Événements temps réel (ramenés sur le thread d'interface) ─────────
    private void OnQuote(Quote quote) => Services.Dispatcher.Post(() =>
    {
        if (quote.CardId != CardId) return;
        Header.ApplyQuote(quote);
        Header.IsStale = false;
        var points = HistoryPoints.ToList();
        if (points.Count == 0 || quote.Timestamp > points[^1].Timestamp)
        {
            points.Add(quote);
            if (points.Count > SelectedRange.Points) points.RemoveAt(0);
            HistoryPoints = points;
            OnPropertyChanged(nameof(HasHistory));
        }
        OnPropertyChanged(nameof(LiveBadge));
    });

    private void OnOffer(OfferUpdate update) => Services.Dispatcher.Post(() =>
    {
        var item = Offers.FirstOrDefault(o => o.Id == update.OfferId);
        if (item is null && update.CardId != CardId) return;
        item?.ApplyUpdate(update);
        _ = LoadOffersAsync(quiet: true); // synchronisation de référence : l'offre devenue indisponible est retirée ou marquée
    });

    private void OnReservation(ReservationUpdate update) => Services.Dispatcher.Post(() =>
    {
        var item = Offers.FirstOrDefault(o => o.ReservationId == update.ReservationId || (update.OfferId is { } oid && o.Id == oid));
        if (item is null) return;
        if (StatusParser.IsInactiveReservation(update.Status))
        {
            _market.ForgetReservation(item.Id);
            _ = LoadOffersAsync(quiet: true); // RM004 : état courant obtenu avant toute confirmation
        }
        else item.ApplyReservation(update);
    });

    private void OnTick() => Services.Dispatcher.Post(() =>
    {
        foreach (var item in Offers.ToList())
        {
            item.Tick();
            if (item.IsReservationExpired && _expiryHandled.Add(item.Id))
            {
                _market.ForgetReservation(item.Id);
                _ = LoadOffersAsync(quiet: true);
            }
        }
    });

    // ───────── Opérations transactionnelles ─────────
    /// <summary>Exécute une opération en exclusion mutuelle : un seul envoi à la fois (EF035).</summary>
    private async Task<bool> RunExclusiveAsync(Func<Task> operation)
    {
        if (_operationRunning) return false;
        _operationRunning = true;
        IsBusy = true;
        try { await operation(); return true; }
        finally { _operationRunning = false; IsBusy = false; }
    }

    [RelayCommand]
    private Task BuyAsync(OfferItemViewModel? offer) => offer is null ? Task.CompletedTask : RunExclusiveAsync(async () =>
    {
        if (!offer.CanBuy) { await LoadOffersAsync(); return; }
        var confirmed = await Services.Dialogs.ConfirmAsync(Strings.Get("Buy.ConfirmTitle"),
            Strings.Get("Buy.ConfirmMessage", Header.Name, offer.PriceText), Strings.Get("Buy.Accept"), Strings.Get("Common.Cancel"));
        if (!confirmed) return;

        var intent = $"buy:{offer.Id}";
        var key = _keys.GetOrCreate(intent); // la même clé tant que le résultat est inconnu
        try
        {
            var receipt = await _market.BuyAsync(offer.Id, key);
            if (receipt.IsSuccess)
            {
                _keys.Release(intent);
                var amount = Formatters.Money(receipt.Amount ?? offer.Price, receipt.Currency ?? offer.Currency);
                await Services.Dialogs.AlertAsync(Strings.Get("Buy.SuccessTitle"), Strings.Get("Buy.SuccessMessage", Header.Name, amount, receipt.TransactionId));
                await RefreshAfterTransactionAsync();
            }
            else if (receipt.Status == TransactionStatus.Failed)
            {
                _keys.Release(intent);
                await Services.Dialogs.AlertAsync(Strings.Get("Buy.ConfirmTitle"), Strings.Get("Buy.NotConfirmed", receipt.RawStatus));
                await LoadOffersAsync();
            }
            else
            {
                // RM005 : pas de statut final positif avec identifiant : on ne l'annonce pas comme réussi.
                await Services.Dialogs.AlertAsync(Strings.Get("Buy.ConfirmTitle"), Strings.Get("Buy.Unknown"));
                await RefreshAfterTransactionAsync();
            }
        }
        catch (ApiException ex) when (ex.IsOutcomeUnknown)
        {
            // Réponse inconnue : on garde la clé, on relit l'état serveur ; une relance reste idempotente (7.3).
            await Services.Dialogs.AlertAsync(Strings.Get("Buy.ConfirmTitle"), Strings.Get("Buy.Unknown"));
            await RefreshAfterTransactionAsync();
        }
        catch (ApiException ex)
        {
            _keys.Release(intent);
            await ShowActionErrorAsync(ex);
            if (ErrorCatalog.Describe(ex).RefreshRequired) await LoadOffersAsync(); // prix modifié, offre indisponible, conflit
        }
    });

    [RelayCommand]
    private Task ReserveAsync(OfferItemViewModel? offer) => offer is null ? Task.CompletedTask : RunExclusiveAsync(async () =>
    {
        if (!offer.CanReserve) { await LoadOffersAsync(); return; }
        var intent = $"reserve:{offer.Id}";
        var key = _keys.GetOrCreate(intent);
        try
        {
            await _market.ReserveAsync(offer.Id, key);
            _keys.Release(intent);
            await Services.Dialogs.AlertAsync(Strings.Get("Card.Reserve"), Strings.Get("Reserve.Success"));
            await LoadOffersAsync();
        }
        catch (ApiException ex) when (ex.IsOutcomeUnknown)
        {
            await ShowActionErrorAsync(ex);
            await LoadOffersAsync(quiet: true);
        }
        catch (ApiException ex)
        {
            _keys.Release(intent);
            await ShowActionErrorAsync(ex);
            if (ErrorCatalog.Describe(ex).RefreshRequired) await LoadOffersAsync();
        }
    });

    [RelayCommand]
    private Task CancelReservationAsync(OfferItemViewModel? offer) => offer?.ReservationId is not { } reservationId
        ? Task.CompletedTask
        : RunExclusiveAsync(async () =>
        {
            try
            {
                await _market.CancelReservationAsync(reservationId);
                await Services.Dialogs.AlertAsync(Strings.Get("Card.CancelReservation"), Strings.Get("Reserve.Cancelled"));
            }
            catch (ApiException ex) { await ShowActionErrorAsync(ex); }
            await RefreshAfterTransactionAsync(); // EF034 : offre et portefeuille resynchronisés
        });

    [RelayCommand]
    private Task EditOfferAsync(OfferItemViewModel? offer) => offer is null ? Task.CompletedTask : RunExclusiveAsync(async () =>
    {
        if (!offer.CanEdit) { await LoadOffersAsync(); return; }
        var text = await Services.Dialogs.PromptAsync(Strings.Get("Offer.Edit"), Strings.Get("Sell.PriceMessage", offer.Currency),
            Strings.Get("Common.Confirm"), Strings.Get("Common.Cancel"), offer.Price.ToString("0.##", CultureInfo.CurrentCulture), numeric: true);
        if (text is null) return;
        if (!Formatters.TryParseAmount(text, out var price) || price <= 0)
        {
            await Services.Dialogs.AlertAsync(Strings.Get("Offer.Edit"), Strings.Get("Sell.Invalid"));
            return;
        }
        try
        {
            await _market.UpdateOfferAsync(offer.Id, price);
            await Services.Dialogs.AlertAsync(Strings.Get("Offer.Edit"), Strings.Get("Offer.Updated"));
        }
        catch (ApiException ex) { await ShowActionErrorAsync(ex); }
        await LoadOffersAsync();
    });

    [RelayCommand]
    private Task WithdrawOfferAsync(OfferItemViewModel? offer) => offer is null ? Task.CompletedTask : RunExclusiveAsync(async () =>
    {
        if (!offer.CanWithdraw) { await LoadOffersAsync(); return; }
        if (!await Services.Dialogs.ConfirmAsync(Strings.Get("Offer.Withdraw"), Strings.Get("Offer.WithdrawConfirm"),
                Strings.Get("Offer.Withdraw"), Strings.Get("Common.Cancel"))) return;
        try
        {
            await _market.WithdrawOfferAsync(offer.Id);
            await Services.Dialogs.AlertAsync(Strings.Get("Offer.Withdraw"), Strings.Get("Offer.Withdrawn"));
        }
        catch (ApiException ex) { await ShowActionErrorAsync(ex); }
        await LoadOffersAsync();
    });

    // ───────── Vente et cadeau : exemplaires éligibles du portefeuille ─────────
    private async Task<PortfolioCopy?> PickOwnCopyAsync()
    {
        Portfolio portfolio;
        try { portfolio = await _portfolio.GetPortfolioAsync(); }
        catch (ApiException ex) { await ShowActionErrorAsync(ex); return null; }

        var copies = portfolio.Positions.Where(p => p.CardId == CardId).SelectMany(p => p.Copies).ToList();
        var eligible = copies.Where(c => !c.IsEngaged).ToList();
        if (eligible.Count == 0)
        {
            await Services.Dialogs.AlertAsync(Strings.Get("Card.Sell"), copies.Count > 0 ? Strings.Get("Gift.Engaged") : Strings.Get("Card.NoCopies"));
            return null;
        }
        if (eligible.Count == 1) return eligible[0];
        var labels = eligible.Select((c, i) => c.Number is { Length: > 0 } n ? $"#{n}" : $"#{i + 1}").ToList();
        var choice = await Services.Dialogs.ChooseAsync(Strings.Get("Card.Sell"), labels, Strings.Get("Common.Cancel"));
        return choice is { } index ? eligible[index] : null;
    }

    [RelayCommand]
    private Task SellAsync() => RunExclusiveAsync(async () =>
    {
        var copy = await PickOwnCopyAsync();
        if (copy is null) return;
        var currency = string.IsNullOrEmpty(Header.Currency) ? ApiMapper.DefaultCurrency : Header.Currency;
        var text = await Services.Dialogs.PromptAsync(Strings.Get("Sell.PriceTitle", Header.Name), Strings.Get("Sell.PriceMessage", currency),
            Strings.Get("Common.Confirm"), Strings.Get("Common.Cancel"), Header.Price?.ToString("0.##", CultureInfo.CurrentCulture), numeric: true);
        if (text is null) return;
        if (!Formatters.TryParseAmount(text, out var price) || price <= 0)
        {
            await Services.Dialogs.AlertAsync(Strings.Get("Card.Sell"), Strings.Get("Sell.Invalid"));
            return;
        }
        if (!await Services.Dialogs.ConfirmAsync(Strings.Get("Sell.ConfirmTitle"),
                Strings.Get("Sell.ConfirmMessage", Header.Name, Formatters.Money(price, currency)), Strings.Get("Sell.Accept"), Strings.Get("Common.Cancel"))) return;

        var intent = $"sell:{copy.Id}:{price.ToString(CultureInfo.InvariantCulture)}";
        try
        {
            await _market.CreateOfferAsync(copy.Id, price, _keys.GetOrCreate(intent));
            _keys.Release(intent);
            await Services.Dialogs.AlertAsync(Strings.Get("Card.Sell"), Strings.Get("Sell.Success"));
            await LoadOffersAsync();
        }
        catch (ApiException ex) when (ex.IsOutcomeUnknown)
        {
            await ShowActionErrorAsync(ex);
            await LoadOffersAsync(quiet: true);
        }
        catch (ApiException ex)
        {
            _keys.Release(intent);
            await ShowActionErrorAsync(ex);
            await LoadOffersAsync(quiet: true);
        }
    });

    [RelayCommand]
    private Task GiftAsync() => RunExclusiveAsync(async () =>
    {
        var copy = await PickOwnCopyAsync();
        if (copy is null) return;
        await Services.Navigation.GoToAsync("gift", new Dictionary<string, object>
        {
            ["copyId"] = copy.Id, ["cardName"] = Header.Name, ["cardId"] = CardId
        });
    });

    [RelayCommand]
    private Task CreateBuyOrderAsync() => OpenOrderEditorAsync("buy");

    [RelayCommand]
    private Task CreateSellOrderAsync() => OpenOrderEditorAsync("sell");

    private Task OpenOrderEditorAsync(string side) => Services.Navigation.GoToAsync("orderEditor", new Dictionary<string, object>
    {
        ["cardId"] = CardId, ["cardName"] = Header.Name, ["side"] = side, ["price"] = Header.Price?.ToString(CultureInfo.InvariantCulture) ?? ""
    });

    private async Task RefreshAfterTransactionAsync()
    {
        await LoadOffersAsync(quiet: true);
        try { await _portfolio.GetPortfolioAsync(); } catch (Exception) { /* le portefeuille sera relu à son affichage */ }
    }
}
