namespace APCommun.Services.Infrastructure;

/// <summary>
/// Configuration centralisée (section 13.3) : adresse, délais, en-têtes. Chargée depuis appsettings*.json côté application.
/// Aucun secret ici : l'API n'exige aucune clé applicative.
/// </summary>
public sealed class ApiOptions
{
    public string BaseUrl { get; set; } = "https://api-cartes-g4.fldsio.com/";
    public string HubPath { get; set; } = "hubs/market";
    public int TimeoutSeconds { get; set; } = 15;
    public int MaxGetRetries { get; set; } = 1;
    public int RetryDelayMs { get; set; } = 400;
    public int SearchDebounceMs { get; set; } = 400;
    public int ValuationRefreshMs { get; set; } = 1500;
    public int PageSize { get; set; } = 20;
    public int ReservationMinutes { get; set; } = 5;
    public bool AllowInsecureLocalhost { get; set; }
    public string IdempotencyHeader { get; set; } = "Idempotency-Key";
    public string CorrelationHeader { get; set; } = "X-Correlation-Id";
    public string Environment { get; set; } = "Demonstration";

    public Uri BaseUri => new(BaseUrl.EndsWith('/') ? BaseUrl : BaseUrl + "/");
    public Uri HubUri => new(BaseUri, HubPath);
    public TimeSpan Timeout => TimeSpan.FromSeconds(TimeoutSeconds);
    public TimeSpan RetryDelay => TimeSpan.FromMilliseconds(RetryDelayMs);
    public TimeSpan SearchDebounce => TimeSpan.FromMilliseconds(SearchDebounceMs);
    public TimeSpan ValuationRefresh => TimeSpan.FromMilliseconds(ValuationRefreshMs);

    /// <summary>Refuse les connexions non chiffrées hors environnement local documenté (section 12).</summary>
    public void Validate()
    {
        var uri = BaseUri;
        if (uri.Scheme == Uri.UriSchemeHttps) return;
        var local = uri.IsLoopback || uri.Host == "10.0.2.2";
        if (uri.Scheme == Uri.UriSchemeHttp && local && AllowInsecureLocalhost) return;
        throw new InvalidOperationException("L'adresse de l'API doit utiliser HTTPS (HTTP n'est toléré que pour un environnement local explicitement autorisé).");
    }
}
