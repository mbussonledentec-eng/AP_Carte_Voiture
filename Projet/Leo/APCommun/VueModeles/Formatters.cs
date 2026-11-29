namespace APCommun.VueModeles;

/// <summary>
/// Mise en forme des montants, variations et dates avec la culture de l'appareil (ENF009, RM011, RM012).
/// L'état d'une variation n'est jamais porté par la couleur seule : signe, symbole et libellé (UX003).
/// </summary>
public static class Formatters
{
    public static string Money(decimal? value, string? currency)
    {
        if (value is null) return "—";
        var text = value.Value.ToString("N2", CultureInfo.CurrentCulture);
        return string.IsNullOrWhiteSpace(currency) ? text : $"{text} {currency}";
    }

    public static string SignedMoney(decimal? value, string? currency)
    {
        if (value is null) return "—";
        var text = value.Value.ToString("+#,##0.00;-#,##0.00;0.00", CultureInfo.CurrentCulture);
        return string.IsNullOrWhiteSpace(currency) ? text : $"{text} {currency}";
    }

    public static string SignedPercent(decimal? value) =>
        value is null ? "—" : value.Value.ToString("+#,##0.00;-#,##0.00;0.00", CultureInfo.CurrentCulture) + " %";

    public static string Direction(decimal? value) => value switch
    {
        null => "■",
        > 0 => "▲",
        < 0 => "▼",
        _ => "■"
    };

    public static string DirectionLabel(decimal? value) => value switch
    {
        null => Strings.Get("Portfolio.Flat"),
        > 0 => Strings.Get("Portfolio.Gain"),
        < 0 => Strings.Get("Portfolio.Loss"),
        _ => Strings.Get("Portfolio.Flat")
    };

    public static string LocalDateTime(DateTimeOffset? value) =>
        value is null ? "—" : value.Value.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);

    public static string LocalTime(DateTimeOffset? value) =>
        value is null ? "—" : value.Value.ToLocalTime().ToString("T", CultureInfo.CurrentCulture);

    public static string Remaining(TimeSpan span)
    {
        if (span <= TimeSpan.Zero) return "00:00";
        return span.TotalHours >= 1
            ? $"{(int)span.TotalHours:00}:{span.Minutes:00}:{span.Seconds:00}"
            : $"{span.Minutes:00}:{span.Seconds:00}";
    }

    public static string Rarity(string? rarity)
    {
        if (string.IsNullOrWhiteSpace(rarity)) return "—";
        var key = "Rarity." + char.ToUpperInvariant(rarity[0]) + rarity[1..].ToLowerInvariant();
        var label = Strings.Get(key);
        return label == key ? rarity : label;
    }

    public static string OrderStatus(ConditionalOrderStatus status) => Strings.Get("Status." + status switch
    {
        ConditionalOrderStatus.Active => "Active",
        ConditionalOrderStatus.Executing => "Executing",
        ConditionalOrderStatus.Executed => "Executed",
        ConditionalOrderStatus.Cancelled => "Cancelled",
        ConditionalOrderStatus.Expired => "Expired",
        ConditionalOrderStatus.Rejected => "Rejected",
        _ => "Unknown"
    });

    public static string TransactionStatus(TransactionStatus status) => Strings.Get("Status." + status switch
    {
        Models.TransactionStatus.Succeeded => "Succeeded",
        Models.TransactionStatus.Failed => "Failed",
        Models.TransactionStatus.Processing => "Processing",
        Models.TransactionStatus.Requested => "Requested",
        _ => "Unknown"
    });

    public static string OfferStatus(OfferStatus status) => Strings.Get("Status." + status switch
    {
        Models.OfferStatus.Active => "OfferActive",
        Models.OfferStatus.Reserved => "OfferReserved",
        Models.OfferStatus.Sold => "OfferSold",
        Models.OfferStatus.Withdrawn => "OfferWithdrawn",
        Models.OfferStatus.Expired => "OfferExpired",
        Models.OfferStatus.Draft => "OfferDraft",
        _ => "Unknown"
    });

    /// <summary>Lit un montant saisi par l'utilisateur avec la culture de l'appareil, puis la culture invariante (RM012 : decimal).</summary>
    public static bool TryParseAmount(string? text, out decimal value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var t = text.Trim();
        return decimal.TryParse(t, NumberStyles.Number, CultureInfo.CurrentCulture, out value) ||
               decimal.TryParse(t, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }
}
