using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace APCommun.VueModeles;

public sealed record SortOption(string Label, string? Value);

/// <summary>
/// Catalogue : recherche temporisée, filtres combinables, tri conservé à la pagination, annulation d'une recherche remplacée,
/// mise à jour des cours en temps réel et reprise après erreur (EF010 à EF015, UX007).
/// </summary>
public sealed partial class CatalogViewModel : ViewModelBase
{
    private readonly ICatalogService _catalog;
    private readonly HashSet<Guid> _seen = new();
    private readonly SortedSet<string> _rarities = new(StringComparer.OrdinalIgnoreCase);
    private CancellationTokenSource? _loadCts;
    private CancellationTokenSource? _debounceCts;
    private int _page = 1;
    private bool _loadedOnce;
    private bool _suppressReload;

    public CatalogViewModel(ScreenServices services, ICatalogService catalog) : base(services)
    {
        _catalog = catalog;
        SortOptions = new[]
        {
            new SortOption(Strings.Get("Catalog.SortPriceDesc"), "price_desc"),
            new SortOption(Strings.Get("Catalog.SortPriceAsc"), "price_asc"),
            new SortOption(Strings.Get("Catalog.SortRarity"), "rarity"),
            new SortOption(Strings.Get("Catalog.SortName"), "name"),
        };
        _selectedSort = SortOptions[0];
    }

    public ObservableCollection<CardItemViewModel> Cards { get; } = new();
    public ObservableCollection<string> ActiveFilters { get; } = new();
    public IReadOnlyList<SortOption> SortOptions { get; }

    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private string _brandFilter = "";
    [ObservableProperty] private string _modelFilter = "";
    [ObservableProperty] private string? _rarityFilter;
    [ObservableProperty] private SortOption _selectedSort;
    [ObservableProperty] private bool _hasMore;
    [ObservableProperty] private bool _isLoadingMore;
    [ObservableProperty] private bool _loadMoreFailed;
    [ObservableProperty] private bool _isRefreshing;
    [ObservableProperty] private bool _filtersVisible;

    public bool HasActiveFilters => ActiveFilters.Count > 0;

    // ───────── Cycle de vie ─────────
    protected override async Task OnAppearedAsync()
    {
        if (_loadedOnce) { UpdateStale(); return; } // UX007 : on reprend l'exploration sans recommencer la recherche
        await ReloadAsync(showSpinner: true);
    }

    protected override void Subscribe() => Services.Realtime.QuoteUpdated += OnQuote;
    protected override void Unsubscribe() => Services.Realtime.QuoteUpdated -= OnQuote;

    protected override void OnDisappeared()
    {
        _debounceCts?.Cancel();
    }

    protected override void OnRealtimeStateChangedCore(RealtimeState state) => UpdateStale();

    protected override Task ResynchronizeAsync() => ResyncPricesAsync();

    protected override void OnConnectivityRestored()
    {
        if (IsOffline || IsError) _ = ReloadAsync(showSpinner: true);
    }

    private void UpdateStale()
    {
        var stale = !IsRealtimeLive;
        foreach (var item in Cards) item.IsStale = stale;
    }

    private void OnQuote(Quote quote) => Services.Dispatcher.Post(() =>
    {
        foreach (var item in Cards.Where(c => c.Id == quote.CardId)) { item.ApplyQuote(quote); item.IsStale = false; }
    });

    // ───────── Filtres, recherche, tri ─────────
    partial void OnSearchTextChanged(string value) => ScheduleReload();
    partial void OnBrandFilterChanged(string value) { RebuildChips(); ScheduleReload(); }
    partial void OnModelFilterChanged(string value) { RebuildChips(); ScheduleReload(); }
    partial void OnRarityFilterChanged(string? value) { RebuildChips(); ScheduleReload(0); }
    partial void OnSelectedSortChanged(SortOption value) => ScheduleReload(0);

    /// <summary>Temporisation : pas de requête à chaque frappe (EF011). Une nouvelle saisie annule l'attente précédente.</summary>
    private void ScheduleReload(int? delayMs = null)
    {
        if (_suppressReload || !IsActive && !_loadedOnce) return;
        _debounceCts?.Cancel();
        var cts = _debounceCts = new CancellationTokenSource();
        var delay = delayMs is { } d ? TimeSpan.FromMilliseconds(d) : Services.Options.SearchDebounce;
        _ = Task.Run(async () =>
        {
            try
            {
                if (delay > TimeSpan.Zero) await Task.Delay(delay, cts.Token);
                if (cts.IsCancellationRequested) return;
                Services.Dispatcher.Post(() => _ = ReloadAsync(showSpinner: false));
            }
            catch (OperationCanceledException) { /* recherche remplacée */ }
        });
    }

    private void RebuildChips()
    {
        ActiveFilters.Clear();
        if (!string.IsNullOrWhiteSpace(BrandFilter)) ActiveFilters.Add($"{Strings.Get("Catalog.FilterBrand")} : {BrandFilter.Trim()}");
        if (!string.IsNullOrWhiteSpace(ModelFilter)) ActiveFilters.Add($"{Strings.Get("Catalog.FilterModel")} : {ModelFilter.Trim()}");
        if (!string.IsNullOrWhiteSpace(RarityFilter)) ActiveFilters.Add($"{Strings.Get("Catalog.FilterRarity")} : {Formatters.Rarity(RarityFilter)}");
        OnPropertyChanged(nameof(HasActiveFilters));
    }

    [RelayCommand]
    private void ToggleFilters() => FiltersVisible = !FiltersVisible;

    [RelayCommand]
    private async Task ChooseRarityAsync()
    {
        var labels = new List<string> { Strings.Get("Catalog.ClearFilters") };
        labels.AddRange(_rarities.Select(Formatters.Rarity));
        var choice = await Services.Dialogs.ChooseAsync(Strings.Get("Catalog.FilterRarity"), labels, Strings.Get("Common.Cancel"));
        if (choice is null) return;
        RarityFilter = choice == 0 ? null : _rarities.ElementAt(choice.Value - 1);
    }

    [RelayCommand]
    private async Task ChooseSortAsync()
    {
        var choice = await Services.Dialogs.ChooseAsync(Strings.Get("Catalog.Sort"), SortOptions.Select(s => s.Label).ToList(), Strings.Get("Common.Cancel"));
        if (choice is { } i) SelectedSort = SortOptions[i];
    }

    /// <summary>Réinitialise tous les filtres en une seule requête (EF012, EF015).</summary>
    [RelayCommand]
    private async Task ClearFiltersAsync()
    {
        _suppressReload = true;
        try { SearchText = ""; BrandFilter = ""; ModelFilter = ""; RarityFilter = null; }
        finally { _suppressReload = false; }
        _debounceCts?.Cancel();
        await ReloadAsync(showSpinner: true);
    }

    // ───────── Chargement ─────────
    private CardQuery BuildQuery(int page) => new(
        Clean(SearchText), Clean(BrandFilter), Clean(ModelFilter), Clean(RarityFilter), SelectedSort.Value, page, Services.Options.PageSize);

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    [RelayCommand]
    private Task RefreshAsync() => ReloadAsync(showSpinner: false);

    [RelayCommand]
    private Task RetryAsync() => ReloadAsync(showSpinner: true);

    private async Task ReloadAsync(bool showSpinner)
    {
        // Une recherche plus récente annule la précédente (7.1) : sa réponse tardive est ignorée.
        _loadCts?.Cancel();
        var cts = _loadCts = new CancellationTokenSource();
        var ct = cts.Token;
        var query = BuildQuery(1);

        if (Cards.Count == 0 || showSpinner)
        {
            var cached = _catalog.TryGetCached(query);
            if (cached is not null && Cards.Count == 0) ReplaceCards(cached); // cache : affichage immédiat, rafraîchi ensuite
            else if (Cards.Count == 0) State = ScreenState.Loading;
        }
        IsRefreshing = true;
        try
        {
            var page = await _catalog.GetCardsAsync(query, ct);
            if (ct.IsCancellationRequested) return;
            _loadedOnce = true;
            _page = 1;
            ReplaceCards(page);
            LoadMoreFailed = false;
        }
        catch (Exception ex) when (IsCancellation(ex)) { /* remplacée par une recherche plus récente */ }
        catch (Exception ex)
        {
            if (ct.IsCancellationRequested) return;
            SetLoadError(ex, hasContent: Cards.Count > 0);
        }
        finally { if (ReferenceEquals(_loadCts, cts)) IsRefreshing = false; }
    }

    private void ReplaceCards(PagedResult<Card> page)
    {
        Cards.Clear();
        _seen.Clear();
        AddCards(page.Items);
        HasMore = page.HasMore;
        if (Cards.Count == 0) SetEmpty(); else SetContent();
        UpdateStale();
    }

    private void AddCards(IEnumerable<Card> cards)
    {
        foreach (var card in cards)
        {
            if (!string.IsNullOrWhiteSpace(card.Rarity)) _rarities.Add(card.Rarity!);
            if (!_seen.Add(card.Id)) continue; // aucun doublon à la pagination (EF014)
            Cards.Add(new CardItemViewModel(card) { IsStale = !IsRealtimeLive });
        }
    }

    [RelayCommand]
    private async Task LoadMoreAsync()
    {
        if (IsLoadingMore || !HasMore || Cards.Count == 0) return;
        var cts = _loadCts ??= new CancellationTokenSource();
        var ct = cts.Token;
        IsLoadingMore = true;
        LoadMoreFailed = false;
        try
        {
            var next = _page + 1;
            var page = await _catalog.GetCardsAsync(BuildQuery(next), ct);
            if (ct.IsCancellationRequested) return;
            _page = next; // la page n'avance qu'en cas de succès : reprise possible après erreur
            AddCards(page.Items);
            HasMore = page.HasMore;
        }
        catch (Exception ex) when (IsCancellation(ex)) { }
        catch (Exception ex)
        {
            LoadMoreFailed = true;
            SetLoadError(ex, hasContent: true);
        }
        finally { IsLoadingMore = false; }
    }

    /// <summary>Après reconnexion : réalignement des cours sur l'état de référence REST sans perdre la position de liste (7.2).</summary>
    private async Task ResyncPricesAsync()
    {
        if (Cards.Count == 0) { if (IsOffline || IsError) await ReloadAsync(showSpinner: true); return; }
        try
        {
            var page = await _catalog.GetCardsAsync(BuildQuery(1));
            foreach (var card in page.Items)
                foreach (var item in Cards.Where(c => c.Id == card.Id)) item.Apply(card);
            UpdateStale();
        }
        catch (Exception) { /* les valeurs restent signalées comme périmées tant que le flux n'est pas rétabli */ }
    }

    [RelayCommand]
    private Task OpenCardAsync(CardItemViewModel? item) =>
        item is null ? Task.CompletedTask
            : Services.Navigation.GoToAsync("card", new Dictionary<string, object> { ["cardId"] = item.Id });
}
