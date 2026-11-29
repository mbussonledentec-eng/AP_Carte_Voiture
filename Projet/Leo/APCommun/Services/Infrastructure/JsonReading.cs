namespace APCommun.Services.Infrastructure;

/// <summary>
/// Lecture tolérante du JSON de l'API : le contrat OpenAPI fourni ne décrit pas les réponses.
/// Les noms de champs sont donc recherchés par alias, sans tenir compte de la casse. Les montants sont lus en decimal (RM012)
/// et les dates interprétées en UTC (RM011).
/// </summary>
internal static class Js
{
    private static readonly string[] DefaultListNames = { "items", "data", "results", "content", "value" };

    public static JsonElement? Find(this JsonElement element, params string[] names)
    {
        if (element.ValueKind != JsonValueKind.Object) return null;
        foreach (var name in names)
            foreach (var property in element.EnumerateObject())
                if (property.Value.ValueKind != JsonValueKind.Null &&
                    string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                    return property.Value;
        return null;
    }

    public static JsonElement? Obj(this JsonElement element, params string[] names)
    {
        var v = element.Find(names);
        return v is { ValueKind: JsonValueKind.Object } ? v : null;
    }

    public static string? Str(this JsonElement element, params string[] names)
    {
        var v = element.Find(names);
        if (v is null) return null;
        return v.Value.ValueKind switch
        {
            JsonValueKind.String => v.Value.GetString(),
            JsonValueKind.Number => v.Value.GetRawText(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            _ => null
        };
    }

    public static decimal? Dec(this JsonElement element, params string[] names)
    {
        var v = element.Find(names);
        if (v is null) return null;
        var x = v.Value;
        if (x.ValueKind == JsonValueKind.Number && x.TryGetDecimal(out var d)) return d;
        if (x.ValueKind == JsonValueKind.String &&
            decimal.TryParse(x.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var s)) return s;
        return null;
    }

    public static int? Int(this JsonElement element, params string[] names)
    {
        var v = element.Find(names);
        if (v is null) return null;
        var x = v.Value;
        if (x.ValueKind == JsonValueKind.Number && x.TryGetInt32(out var i)) return i;
        if (x.ValueKind == JsonValueKind.String &&
            int.TryParse(x.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var s)) return s;
        return null;
    }

    public static long? Lng(this JsonElement element, params string[] names)
    {
        var v = element.Find(names);
        if (v is null) return null;
        var x = v.Value;
        if (x.ValueKind == JsonValueKind.Number && x.TryGetInt64(out var l)) return l;
        if (x.ValueKind == JsonValueKind.String &&
            long.TryParse(x.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var s)) return s;
        return null;
    }

    public static Guid? Uid(this JsonElement element, params string[] names)
    {
        var v = element.Find(names);
        if (v is { ValueKind: JsonValueKind.String } && Guid.TryParse(v.Value.GetString(), out var g)) return g;
        return null;
    }

    public static bool? Flag(this JsonElement element, params string[] names)
    {
        var v = element.Find(names);
        if (v is null) return null;
        return v.Value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.String when bool.TryParse(v.Value.GetString(), out var b) => b,
            _ => null
        };
    }

    public static DateTimeOffset? Date(this JsonElement element, params string[] names)
    {
        var v = element.Find(names);
        if (v is null) return null;
        if (v.Value.ValueKind == JsonValueKind.String &&
            DateTimeOffset.TryParse(v.Value.GetString(), CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var d))
            return d;
        if (v.Value.ValueKind == JsonValueKind.Number && v.Value.TryGetInt64(out var unix))
            return DateTimeOffset.FromUnixTimeSeconds(unix);
        return null;
    }

    public static IReadOnlyList<JsonElement> Items(this JsonElement root, params string[] names)
    {
        if (root.ValueKind == JsonValueKind.Array) return root.EnumerateArray().ToList();
        if (root.ValueKind == JsonValueKind.Object)
        {
            foreach (var name in names.Concat(DefaultListNames))
            {
                var v = root.Find(name);
                if (v is { ValueKind: JsonValueKind.Array } list) return list.EnumerateArray().ToList();
            }
        }
        return Array.Empty<JsonElement>();
    }
}

internal static class ApiMapper
{
    public const string DefaultCurrency = "CRD";

    private static string CardName(JsonElement card)
    {
        var brand = card.Str("brand", "make") ?? "";
        var model = card.Str("model") ?? "";
        var variant = card.Str("variant", "version");
        return $"{brand} {model} {variant}".Trim();
    }

    private static string? NameOf(JsonElement card) => card.ValueKind == JsonValueKind.Object ? CardName(card) : null;

    // ───── Authentification ─────
    public static AuthTokens? ToTokens(JsonElement e, DateTimeOffset? now = null)
    {
        var root = e.Obj("data") ?? e;
        var access = root.Str("accessToken", "token", "jwt", "access_token");
        if (string.IsNullOrWhiteSpace(access)) return null;
        var refresh = root.Str("refreshToken", "refresh_token");
        var expires = root.Date("expiresAt", "expiration");
        if (expires is null && now is not null && root.Int("expiresIn", "expires_in") is { } seconds)
            expires = now.Value.AddSeconds(seconds);
        return new AuthTokens(access, refresh, expires);
    }

    public static UserProfile ToProfile(JsonElement e, string? fallbackUsername = null)
    {
        var root = e.Obj("user", "profile") ?? e;
        var username = root.Str("username", "userName", "login") ?? fallbackUsername ?? "";
        return new UserProfile(
            root.Str("id", "userId"),
            username,
            root.Str("displayName", "name") ?? username,
            root.Dec("balance", "solde", "credits"),
            root.Str("currency") ?? DefaultCurrency);
    }

    // ───── Catalogue ─────
    public static Card ToCard(JsonElement e)
    {
        var q = e.Obj("quote", "currentQuote") ?? default;
        return new Card(
            e.Uid("id", "cardId") ?? Guid.Empty,
            e.Str("brand", "make") ?? "",
            e.Str("model") ?? "",
            e.Str("variant", "version"),
            e.Int("year"),
            e.Str("rarity", "rarityLevel"),
            e.Int("circulation", "inCirculation", "copiesInCirculation"),
            e.Str("imageUrl", "image", "imageUri"),
            e.Dec("price", "currentPrice", "value") ?? q.Dec("price"),
            e.Dec("change", "variation", "priceChange") ?? q.Dec("change"),
            e.Dec("changePercent", "variationPercent") ?? q.Dec("changePercent"),
            e.Str("currency") ?? q.Str("currency") ?? DefaultCurrency,
            e.Date("updatedAt", "timestamp", "lastUpdate") ?? q.Date("timestamp", "updatedAt"));
    }

    public static PagedResult<Card> ToCardPage(JsonElement root, int page, int pageSize)
    {
        var items = root.Items("cards").Select(ToCard).Where(c => c.Id != Guid.Empty).ToList();
        var total = root.Int("total", "totalCount", "totalItems");
        var totalPages = root.Int("totalPages", "pageCount");
        bool hasMore;
        if (root.Flag("hasMore", "hasNext", "hasNextPage") is { } flag) hasMore = flag;
        else if (total is { } t) hasMore = (long)page * pageSize < t;
        else if (totalPages is { } tp) hasMore = page < tp;
        else hasMore = items.Count >= pageSize;
        return new PagedResult<Card>(items, page, pageSize, total, hasMore);
    }

    public static Quote? ToQuote(JsonElement e, Guid? defaultCardId, DateTimeOffset? fallbackTime = null)
    {
        var price = e.Dec("price", "value", "close", "amount");
        if (price is null) return null;
        return new Quote(
            e.Uid("cardId", "id") ?? defaultCardId ?? Guid.Empty,
            price.Value,
            e.Dec("change", "variation", "delta"),
            e.Dec("changePercent", "variationPercent"),
            e.Str("currency") ?? DefaultCurrency,
            e.Date("timestamp", "updatedAt", "date", "time", "at") ?? fallbackTime ?? DateTimeOffset.UtcNow,
            e.Lng("version", "sequence", "seq"));
    }

    public static QuoteHistory ToHistory(JsonElement root, Guid cardId)
    {
        var points = new List<Quote>();
        Quote? current = null;
        if (root.ValueKind == JsonValueKind.Array)
        {
            points = root.EnumerateArray().Select(x => ToQuote(x, cardId)).OfType<Quote>().ToList();
        }
        else if (root.ValueKind == JsonValueKind.Object)
        {
            var list = root.Items("history", "quotes", "points", "prices");
            points = list.Select(x => ToQuote(x, cardId)).OfType<Quote>().ToList();
            var cur = root.Obj("current", "latest", "quote");
            current = cur is not null ? ToQuote(cur.Value, cardId) : (list.Count == 0 ? ToQuote(root, cardId) : null);
        }
        points = points.OrderBy(p => p.Timestamp).ToList();
        current ??= points.LastOrDefault();
        return new QuoteHistory(current, points);
    }

    public static Offer ToOffer(JsonElement e, Guid? defaultCardId = null)
    {
        var reservation = e.Obj("reservation", "activeReservation") ?? default;
        var seller = e.Obj("seller", "owner") ?? default;
        var copy = e.Obj("copy") ?? default;
        var card = e.Obj("card") ?? default;
        var raw = e.Str("status", "state") ?? "";
        return new Offer(
            e.Uid("id", "offerId") ?? Guid.Empty,
            e.Uid("cardId") ?? card.Uid("id") ?? defaultCardId ?? Guid.Empty,
            e.Uid("copyId") ?? copy.Uid("id"),
            e.Dec("price", "amount") ?? 0m,
            e.Str("currency") ?? DefaultCurrency,
            e.Str("sellerId", "ownerId") ?? seller.Str("id"),
            e.Str("sellerName", "sellerUsername") ?? seller.Str("username", "displayName") ?? e.Str("seller"),
            StatusParser.Offer(raw),
            raw,
            e.Date("createdAt"),
            e.Lng("version"),
            e.Uid("reservationId") ?? reservation.Uid("id"),
            e.Date("reservationExpiresAt") ?? reservation.Date("expiresAt"),
            e.Str("reservedBy", "reservedByUsername") ?? reservation.Str("buyerId", "userId", "buyer", "username"));
    }

    public static Reservation ToReservation(JsonElement e, Guid offerId)
    {
        var r = e.Obj("reservation") ?? e;
        return new Reservation(
            r.Uid("id", "reservationId") ?? Guid.Empty,
            offerId,
            r.Str("status", "state") ?? "active",
            r.Date("expiresAt", "expiration"));
    }

    // ───── Transactions ─────
    public static TransactionReceipt ToReceipt(JsonElement e)
    {
        var t = e.Obj("transaction") ?? e;
        var id = t.Str("transactionId", "id");
        var raw = t.Str("status", "state") ?? "";
        // Statut absent mais identifiant présent et réponse 2xx : considéré réussi (hypothèse documentée).
        var status = string.IsNullOrEmpty(raw)
            ? (string.IsNullOrWhiteSpace(id) ? TransactionStatus.Unknown : TransactionStatus.Succeeded)
            : StatusParser.Transaction(raw);
        return new TransactionReceipt(id, status, raw, t.Dec("amount", "price", "total"), t.Str("currency"),
            t.Date("createdAt", "date", "timestamp", "executedAt"));
    }

    public static TransactionRecord ToTransaction(JsonElement e)
    {
        var card = e.Obj("card") ?? default;
        var raw = e.Str("status", "state") ?? "";
        return new TransactionRecord(
            e.Str("id", "transactionId") ?? "",
            e.Str("type", "kind") ?? "",
            e.Uid("cardId") ?? card.Uid("id"),
            e.Str("cardName") ?? NameOf(card),
            e.Dec("amount", "price", "total"),
            e.Str("currency"),
            raw,
            StatusParser.Transaction(raw),
            e.Date("createdAt", "date", "timestamp", "executedAt"),
            e.Str("counterparty", "counterpartyName", "otherParty", "sender", "recipient", "recipientUsername"));
    }

    // ───── Portefeuille ─────
    public static Portfolio ToPortfolio(JsonElement e)
    {
        var currency = e.Str("currency") ?? DefaultCurrency;
        var positions = e.Items("positions", "holdings", "cards", "entries").Select(p => ToPosition(p, currency)).ToList();
        ReadPerformance(e, out var gain, out var percent);
        return new Portfolio(
            e.Dec("totalValue", "currentValue", "value", "total"),
            e.Dec("totalCost", "acquisitionCost", "cost", "totalAcquisitionCost"),
            gain, percent, currency, positions);
    }

    private static void ReadPerformance(JsonElement e, out decimal? gain, out decimal? percent)
    {
        var perf = e.Obj("performance") ?? default;
        gain = e.Dec("gain", "gainLoss", "profitLoss", "pnl", "totalGain") ?? perf.Dec("absolute", "amount", "value", "gain");
        percent = e.Dec("gainPercent", "gainLossPercent", "performancePercent", "pnlPercent", "percent")
                  ?? perf.Dec("percent", "relative", "percentage");
    }

    private static PortfolioPosition ToPosition(JsonElement p, string defaultCurrency)
    {
        var card = p.Obj("card") ?? default;
        var copies = p.Items("copies", "instances").Select(c => new PortfolioCopy(
            c.Uid("id", "copyId") ?? Guid.Empty, c.Str("number", "serialNumber", "copyNumber"), c.Str("state", "status")))
            .Where(c => c.Id != Guid.Empty).ToList();
        ReadPerformance(p, out var gain, out var percent);
        return new PortfolioPosition(
            p.Uid("cardId") ?? card.Uid("id") ?? Guid.Empty,
            p.Str("name", "cardName") ?? NameOf(card) ?? "",
            p.Str("imageUrl") ?? card.Str("imageUrl", "image"),
            p.Int("quantity", "count") ?? (copies.Count > 0 ? copies.Count : 1),
            p.Dec("acquisitionCost", "cost", "totalCost", "purchasePrice"),
            p.Dec("currentValue", "value", "totalValue", "price"),
            gain, percent,
            p.Str("currency") ?? defaultCurrency,
            copies);
    }

    // ───── Ordres conditionnels ─────
    public static ConditionalOrder ToOrder(JsonElement e)
    {
        var card = e.Obj("card") ?? default;
        var raw = e.Str("status", "state") ?? "";
        var status = StatusParser.Order(raw);
        return new ConditionalOrder(
            e.Uid("id", "orderId") ?? Guid.Empty,
            StatusParser.Side(e.Str("type", "side")),
            e.Uid("cardId") ?? card.Uid("id") ?? Guid.Empty,
            e.Str("cardName") ?? NameOf(card),
            e.Uid("copyId"),
            e.Dec("threshold", "price", "targetPrice") ?? 0m,
            e.Int("quantity") ?? 1,
            e.Date("expiresAt", "expiration"),
            status, raw,
            e.Date("createdAt"),
            e.Date("executedAt"),
            e.Str("transactionId"),
            e.Flag("canModify", "modifiable") ?? status == ConditionalOrderStatus.Active);
    }

    // ───── Notifications ─────
    public static AppNotification ToNotification(JsonElement e) => new(
        e.Uid("id") ?? Guid.Empty,
        e.Str("type", "kind") ?? "",
        e.Str("message", "text", "title") ?? "",
        e.Date("createdAt", "date", "timestamp"),
        e.Flag("read", "isRead") ?? false,
        e.Str("transactionId"));

    // ───── Événements temps réel ─────
    public static OfferUpdate? ToOfferUpdate(JsonElement e)
    {
        var id = e.Uid("offerId", "id");
        return id is null ? null : new OfferUpdate(id.Value, e.Uid("cardId") ?? Guid.Empty, e.Str("status"), e.Dec("price"), e.Lng("version"));
    }

    public static ReservationUpdate? ToReservationUpdate(JsonElement e)
    {
        var id = e.Uid("reservationId", "id");
        return id is null ? null : new ReservationUpdate(id.Value, e.Uid("offerId"), e.Str("status"), e.Date("expiresAt"));
    }

    public static OrderExecuted? ToOrderExecuted(JsonElement e)
    {
        var id = e.Uid("orderId", "id");
        return id is null ? null : new OrderExecuted(id.Value, e.Str("transactionId"), e.Str("status"), e.Date("executedAt"));
    }

    public static GiftReceived ToGiftReceived(JsonElement e) =>
        new(e.Str("giftId", "id"), e.Uid("cardId"), e.Str("sender"), e.Date("receivedAt"));
}
