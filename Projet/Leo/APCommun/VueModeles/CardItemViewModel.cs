using CommunityToolkit.Mvvm.ComponentModel;

namespace APCommun.VueModeles;

/// <summary>Carte affichée dans le catalogue : le prix affiché est la dernière valeur serveur reçue avec son horodatage (RM001).</summary>
public sealed partial class CardItemViewModel : ObservableObject
{
    public CardItemViewModel(Card card) { Apply(card); }

    public Guid Id { get; private set; }
    [ObservableProperty] private string _name = "";
    [ObservableProperty] private string _brand = "";
    [ObservableProperty] private string _model = "";
    [ObservableProperty] private string _rarityText = "—";
    [ObservableProperty] private string? _imageUrl;
    [ObservableProperty] private decimal? _price;
    [ObservableProperty] private string _currency = "";
    [ObservableProperty] private decimal? _change;
    [ObservableProperty] private decimal? _changePercent;
    [ObservableProperty] private DateTimeOffset? _updatedAt;
    [ObservableProperty] private bool _isStale;

    public bool HasPrice => Price is not null;
    public string PriceText => Formatters.Money(Price, Currency);
    public string ChangeText => $"{Formatters.Direction(Change ?? ChangePercent)} {(ChangePercent is not null ? Formatters.SignedPercent(ChangePercent) : Formatters.SignedMoney(Change, Currency))}";
    public string UpdatedText => Strings.Get("Card.UpdatedAt", Formatters.LocalTime(UpdatedAt));
    public string StaleText => IsStale && HasPrice ? Strings.Get("Card.Stale") : "";
    public bool ShowStale => IsStale && HasPrice;

    /// <summary>Description lue par le lecteur d'écran (UX004) : nom, rareté, cours, variation et fraîcheur.</summary>
    public string AccessibleDescription =>
        $"{Name}, {Strings.Get("Catalog.FilterRarity")} {RarityText}, {Strings.Get("Card.Price")} {PriceText}, " +
        $"{Formatters.DirectionLabel(Change ?? ChangePercent)} {ChangeText}" + (ShowStale ? $", {Strings.Get("Card.Stale")}" : "");

    public void Apply(Card card)
    {
        Id = card.Id;
        Name = card.DisplayName;
        Brand = card.Brand;
        Model = card.Model;
        RarityText = Formatters.Rarity(card.Rarity);
        ImageUrl = card.ImageUrl;
        Currency = card.Currency;
        Price = card.Price;
        Change = card.Change;
        ChangePercent = card.ChangePercent;
        UpdatedAt = card.UpdatedAt;
        Refresh();
    }

    public void ApplyQuote(Quote quote)
    {
        // Les événements peuvent arriver dans le désordre : seul un horodatage non antérieur est appliqué (section 17.2).
        if (UpdatedAt is { } current && quote.Timestamp < current) return;
        Price = quote.Price;
        Currency = quote.Currency;
        Change = quote.Change;
        ChangePercent = quote.ChangePercent;
        UpdatedAt = quote.Timestamp;
        Refresh();
    }

    private void Refresh()
    {
        OnPropertyChanged(nameof(HasPrice));
        OnPropertyChanged(nameof(PriceText));
        OnPropertyChanged(nameof(ChangeText));
        OnPropertyChanged(nameof(UpdatedText));
        OnPropertyChanged(nameof(StaleText));
        OnPropertyChanged(nameof(ShowStale));
        OnPropertyChanged(nameof(AccessibleDescription));
    }

    partial void OnIsStaleChanged(bool value) => Refresh();
}
