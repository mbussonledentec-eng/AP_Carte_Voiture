using APCommun.Services.Infrastructure;

namespace APCommun.Tests.Domain;

/// <summary>Couvre EF036 (messages utilisateur), RM005, RM010–RM012 (montants decimal), tolérance du mappage JSON.</summary>
public class ErrorFormattingAndMappingTests
{
    private static JsonElement Parse(string json) => JsonDocument.Parse(json).RootElement.Clone();

    // ───── Catalogue des erreurs ─────
    [Theory]
    [InlineData("InsufficientFunds", "Solde insuffisant")]
    [InlineData("insufficient_balance", "Solde insuffisant")]
    public void Insufficient_funds_has_a_clear_message(string code, string title)
    {
        var info = ErrorCatalog.Describe(new ApiException(ApiErrorKind.Conflict, "technical", 409, code));
        Assert.Equal(title, info.Title);
        Assert.False(string.IsNullOrWhiteSpace(info.RecoveryAction));
    }

    [Theory]
    [InlineData("OfferNotAvailable")]
    [InlineData("offer_sold")]
    [InlineData("ReservationExpired")]
    public void Stale_state_errors_ask_the_screen_to_refresh(string code)
    {
        Assert.True(ErrorCatalog.Describe(new ApiException(ApiErrorKind.Conflict, "x", 409, code)).RefreshRequired);
    }

    [Fact]
    public void Technical_server_messages_are_never_shown_to_the_user()
    {
        var info = ErrorCatalog.Describe(new ApiException(ApiErrorKind.Server, "System.NullReferenceException at Foo.Bar() in /srv/app.cs:42", 500));
        Assert.DoesNotContain("NullReference", info.Message);
        Assert.DoesNotContain("/srv", info.Message);
    }

    [Theory]
    [InlineData(ApiErrorKind.Network)]
    [InlineData(ApiErrorKind.Timeout)]
    [InlineData(ApiErrorKind.Unauthorized)]
    [InlineData(ApiErrorKind.Forbidden)]
    [InlineData(ApiErrorKind.NotFound)]
    [InlineData(ApiErrorKind.Validation)]
    [InlineData(ApiErrorKind.Conflict)]
    [InlineData(ApiErrorKind.RateLimited)]
    [InlineData(ApiErrorKind.Server)]
    [InlineData(ApiErrorKind.InvalidResponse)]
    public void Every_error_kind_has_a_message_and_a_recovery_action(ApiErrorKind kind)
    {
        var info = ErrorCatalog.Describe(new ApiException(kind, "x", 400));
        Assert.False(string.IsNullOrWhiteSpace(info.Title));
        Assert.False(string.IsNullOrWhiteSpace(info.Message));
        Assert.False(string.IsNullOrWhiteSpace(info.RecoveryAction));
    }

    // ───── Montants et formats ─────
    [Theory]
    [InlineData("12,50", "fr-FR", 12.50)]
    [InlineData("12.50", "en-US", 12.50)]
    [InlineData("1250,75", "fr-FR", 1250.75)]
    public void Amounts_are_parsed_as_decimal_with_the_device_culture(string text, string culture, double expected)
    {
        CultureInfo.CurrentCulture = new CultureInfo(culture);
        Assert.True(Formatters.TryParseAmount(text, out var value));
        Assert.Equal((decimal)expected, value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData(null)]
    public void Invalid_amounts_are_rejected(string? text)
    {
        Assert.False(Formatters.TryParseAmount(text, out _));
    }

    [Fact]
    public void Money_formatting_is_exact_with_decimals_and_has_no_float_error()
    {
        CultureInfo.CurrentCulture = new CultureInfo("en-US");
        Assert.Equal("0.30 CRD", Formatters.Money(0.1m + 0.2m, "CRD"));
        Assert.Equal("—", Formatters.Money(null, "CRD"));
    }

    [Fact]
    public void Variation_is_never_conveyed_by_color_alone()
    {
        Assert.Equal("▲", Formatters.Direction(1m));
        Assert.Equal("▼", Formatters.Direction(-1m));
        Assert.NotEqual(Formatters.DirectionLabel(1m), Formatters.DirectionLabel(-1m));
    }

    // ───── Mappage JSON tolérant ─────
    [Fact]
    public void Tokens_are_read_from_alternative_field_names_and_wrappers()
    {
        var tokens = ApiMapper.ToTokens(Parse("""{"data":{"token":"abc","refresh_token":"def","expiresIn":3600}}"""), TestData.T0);
        Assert.NotNull(tokens);
        Assert.Equal("abc", tokens!.AccessToken);
        Assert.Equal("def", tokens.RefreshToken);
        Assert.Equal(TestData.T0.AddHours(1), tokens.ExpiresAt);
    }

    [Fact]
    public void Response_without_token_is_not_a_login()
    {
        Assert.Null(ApiMapper.ToTokens(Parse("""{"message":"ok"}""")));
    }

    [Fact]
    public void Card_with_missing_optional_fields_is_still_displayable()
    {
        var card = ApiMapper.ToCard(Parse("""{"id":"00000000-0000-0000-0000-00000000000a","brand":"Alpha","model":"A1"}"""));
        Assert.Equal("Alpha A1", card.DisplayName);
        Assert.Null(card.Price);
        Assert.Equal(TestData.CardA, card.Id);
    }

    [Fact]
    public void Price_is_read_as_decimal_without_precision_loss()
    {
        var card = ApiMapper.ToCard(Parse("""{"id":"00000000-0000-0000-0000-00000000000a","brand":"A","model":"B","price":1234.56}"""));
        Assert.Equal(1234.56m, card.Price);
    }

    [Fact]
    public void Quote_without_a_price_is_ignored_and_without_timestamp_gets_a_fallback()
    {
        Assert.Null(ApiMapper.ToQuote(Parse("""{"cardId":"00000000-0000-0000-0000-00000000000a"}"""), null));
        var q = ApiMapper.ToQuote(Parse("""{"price":10.5}"""), TestData.CardA, TestData.T0);
        Assert.Equal(TestData.CardA, q!.CardId);
        Assert.Equal(TestData.T0, q.Timestamp);
    }

    // ───── RM005 : réussite d'une transaction ─────
    [Fact]
    public void Receipt_is_a_success_only_with_a_positive_final_status_and_a_transaction_id()
    {
        Assert.True(ApiMapper.ToReceipt(Parse("""{"transactionId":"t1","status":"succeeded"}""")).IsSuccess);
        Assert.False(ApiMapper.ToReceipt(Parse("""{"transactionId":"t1","status":"processing"}""")).IsSuccess);
        Assert.False(ApiMapper.ToReceipt(Parse("""{"status":"succeeded"}""")).IsSuccess);
        Assert.False(ApiMapper.ToReceipt(Parse("""{"transactionId":"t1","status":"failed"}""")).IsSuccess);
    }

    [Theory]
    [InlineData("active", OfferStatus.Active)]
    [InlineData("RESERVED", OfferStatus.Reserved)]
    [InlineData("sold", OfferStatus.Sold)]
    [InlineData("something-new", OfferStatus.Unknown)]
    public void Offer_status_is_parsed_and_unknown_values_do_not_crash(string raw, OfferStatus expected)
    {
        Assert.Equal(expected, StatusParser.Offer(raw));
    }

    [Fact]
    public void Engaged_copies_cannot_be_offered_twice()
    {
        Assert.True(new PortfolioCopy(Guid.NewGuid(), "1", "on_sale").IsEngaged);
        Assert.True(new PortfolioCopy(Guid.NewGuid(), "1", "reserved").IsEngaged);
        Assert.False(new PortfolioCopy(Guid.NewGuid(), "1", "owned").IsEngaged);
    }
}
