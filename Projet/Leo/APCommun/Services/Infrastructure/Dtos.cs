namespace APCommun.Services.Infrastructure;

// Objets d'échange : un record par schéma de requête de l'OpenAPI fourni (openapi/v1.json).
// Les réponses ne sont pas typées par le contrat : elles sont lues par ApiMapper.
internal sealed record LoginRequest(string Username, string Password);
internal sealed record RegisterRequest(string Username, string DisplayName, string Password);
internal sealed record RefreshRequest(string RefreshToken);
internal sealed record BuyRequest(Guid OfferId);
internal sealed record CreateOfferRequest(Guid CopyId, decimal Price);
internal sealed record UpdateOfferRequest(decimal Price);
internal sealed record CreateReservationRequest(int DurationMinutes);
internal sealed record GiftRequest(Guid CopyId, string RecipientUsername);
internal sealed record CreateConditionalOrderRequest(string Type, Guid CardId, Guid? CopyId, decimal Threshold, int Quantity, DateTimeOffset? ExpiresAt);
internal sealed record UpdateConditionalOrderRequest(decimal? Threshold, DateTimeOffset? ExpiresAt);
