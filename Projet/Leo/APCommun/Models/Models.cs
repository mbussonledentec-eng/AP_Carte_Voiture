namespace APCommun.Models;

// ───────── États (section 8.2 du cahier des charges) ─────────
public enum ScreenState { Loading, Content, Empty, Error, Offline }
public enum RealtimeState { Disconnected, Connecting, Connected, Reconnecting, Stopped }
public enum OfferStatus { Draft, Active, Reserved, Sold, Withdrawn, Expired, Unknown }
public enum OrderSide { Buy, Sell }
public enum ConditionalOrderStatus { Active, Executing, Executed, Cancelled, Expired, Rejected, Unknown }
public enum TransactionStatus { Requested, Processing, Succeeded, Failed, Unknown }

// ───────── Modèle de domaine (indépendant du transport JSON) ─────────
public sealed record Card(
    Guid Id, string Brand, string Model, string? Variant, int? Year, string? Rarity, int? Circulation,
    string? ImageUrl, decimal? Price, decimal? Change, decimal? ChangePercent, string Currency,
    DateTimeOffset? UpdatedAt)
{
    public string DisplayName => string.IsNullOrWhiteSpace(Variant)
        ? $"{Brand} {Model}".Trim()
        : $"{Brand} {Model} {Variant}".Trim();
}

public sealed record Quote(
    Guid CardId, decimal Price, decimal? Change, decimal? ChangePercent, string Currency,
    DateTimeOffset Timestamp, long? Version);

public sealed record QuoteHistory(Quote? Current, IReadOnlyList<Quote> Points);

public sealed record Offer(
    Guid Id, Guid CardId, Guid? CopyId, decimal Price, string Currency, string? SellerId, string? SellerName,
    OfferStatus Status, string RawStatus, DateTimeOffset? CreatedAt, long? Version,
    Guid? ReservationId, DateTimeOffset? ReservationExpiresAt, string? ReservedBy);

public sealed record Reservation(Guid Id, Guid OfferId, string Status, DateTimeOffset? ExpiresAt);

public sealed record TransactionReceipt(
    string? TransactionId, TransactionStatus Status, string RawStatus, decimal? Amount, string? Currency,
    DateTimeOffset? Date)
{
    /// <summary>RM005 : réussite = statut final positif ET identifiant de transaction.</summary>
    public bool IsSuccess => Status == TransactionStatus.Succeeded && !string.IsNullOrWhiteSpace(TransactionId);
}

public sealed record PortfolioCopy(Guid Id, string? Number, string? State)
{
    /// <summary>Exemplaire déjà engagé (vente, réservation, ordre) : RM003 / EF061.</summary>
    public bool IsEngaged
    {
        get
        {
            if (string.IsNullOrWhiteSpace(State)) return false;
            var s = State.ToLowerInvariant();
            return s.Contains("sale") || s.Contains("reserv") || s.Contains("order") || s.Contains("lock") || s.Contains("engag");
        }
    }
}

public sealed record PortfolioPosition(
    Guid CardId, string Name, string? ImageUrl, int Quantity, decimal? AcquisitionCost, decimal? CurrentValue,
    decimal? Gain, decimal? GainPercent, string Currency, IReadOnlyList<PortfolioCopy> Copies);

public sealed record Portfolio(
    decimal? TotalValue, decimal? TotalCost, decimal? Gain, decimal? GainPercent, string Currency,
    IReadOnlyList<PortfolioPosition> Positions);

public sealed record TransactionRecord(
    string Id, string Type, Guid? CardId, string? CardName, decimal? Amount, string? Currency, string RawStatus,
    TransactionStatus Status, DateTimeOffset? Date, string? Counterparty);

public sealed record ConditionalOrder(
    Guid Id, OrderSide Side, Guid CardId, string? CardName, Guid? CopyId, decimal Threshold, int Quantity,
    DateTimeOffset? ExpiresAt, ConditionalOrderStatus Status, string RawStatus, DateTimeOffset? CreatedAt,
    DateTimeOffset? ExecutedAt, string? TransactionId, bool CanModify);

public sealed record NewOrder(
    OrderSide Side, Guid CardId, Guid? CopyId, decimal Threshold, int Quantity, DateTimeOffset? ExpiresAt);

public sealed record AppNotification(
    Guid Id, string Type, string Message, DateTimeOffset? CreatedAt, bool IsRead, string? TransactionId);

public sealed record UserProfile(string? Id, string Username, string DisplayName, decimal? Balance, string Currency);

public sealed record AuthTokens(string AccessToken, string? RefreshToken, DateTimeOffset? ExpiresAt);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int? Total, bool HasMore);

public sealed record CardQuery(
    string? Search, string? Brand, string? Model, string? Rarity, string? Sort, int Page, int PageSize)
{
    public string CacheKey => $"cards:{Search}|{Brand}|{Model}|{Rarity}|{Sort}|{PageSize}";
}

// ───────── Événements temps réel (annexe A) ─────────
public sealed record OfferUpdate(Guid OfferId, Guid CardId, string? Status, decimal? Price, long? Version);
public sealed record ReservationUpdate(Guid ReservationId, Guid? OfferId, string? Status, DateTimeOffset? ExpiresAt);
public sealed record OrderExecuted(Guid OrderId, string? TransactionId, string? Status, DateTimeOffset? ExecutedAt);
public sealed record GiftReceived(string? GiftId, Guid? CardId, string? Sender, DateTimeOffset? ReceivedAt);

// ───────── Interprétation tolérante des libellés de statut ─────────
public static class StatusParser
{
    private static string Norm(string? s) =>
        s is null ? "" : new string(s.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();

    public static OfferStatus Offer(string? raw) => Norm(raw) switch
    {
        "active" or "available" or "open" or "onsale" or "listed" => OfferStatus.Active,
        "reserved" => OfferStatus.Reserved,
        "sold" or "completed" => OfferStatus.Sold,
        "withdrawn" or "cancelled" or "canceled" or "removed" => OfferStatus.Withdrawn,
        "expired" => OfferStatus.Expired,
        "draft" => OfferStatus.Draft,
        _ => OfferStatus.Unknown
    };

    public static TransactionStatus Transaction(string? raw) => Norm(raw) switch
    {
        "success" or "succeeded" or "successful" or "completed" or "done" or "ok" or "executed" or "confirmed" => TransactionStatus.Succeeded,
        "failed" or "rejected" or "error" or "refused" or "declined" => TransactionStatus.Failed,
        "pending" or "processing" or "inprogress" => TransactionStatus.Processing,
        "requested" or "created" => TransactionStatus.Requested,
        _ => TransactionStatus.Unknown
    };

    public static ConditionalOrderStatus Order(string? raw) => Norm(raw) switch
    {
        "active" or "open" or "pending" or "waiting" => ConditionalOrderStatus.Active,
        "executing" or "inprogress" or "processing" => ConditionalOrderStatus.Executing,
        "executed" or "filled" or "completed" or "done" => ConditionalOrderStatus.Executed,
        "cancelled" or "canceled" => ConditionalOrderStatus.Cancelled,
        "expired" => ConditionalOrderStatus.Expired,
        "rejected" or "failed" => ConditionalOrderStatus.Rejected,
        _ => ConditionalOrderStatus.Unknown
    };

    public static OrderSide Side(string? raw) => Norm(raw) switch
    {
        "sell" or "sale" or "vente" => OrderSide.Sell,
        _ => OrderSide.Buy
    };

    public static bool IsInactiveReservation(string? raw) =>
        Norm(raw) is "cancelled" or "canceled" or "expired" or "confirmed" or "rejected" or "completed";
}
