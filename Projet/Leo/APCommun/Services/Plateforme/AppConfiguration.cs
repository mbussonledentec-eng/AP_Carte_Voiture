using System.Text.Json;
using APCommun.Services.Infrastructure;

namespace APCommun.Services.Plateforme;

/// <summary>
/// Charge appsettings.json puis appsettings.{Environnement}.json (Development, Test, Demonstration) : les adresses et délais
/// changent sans modifier le code métier (13.3). Aucun secret n'est stocké dans ces fichiers.
/// </summary>
public static class AppConfiguration
{
#if DEBUG
    public const string EnvironmentName = "Development";
#else
    public const string EnvironmentName = "Demonstration";
#endif

    private sealed class Root { public ApiOptions? Api { get; set; } }

    public static async Task<ApiOptions> LoadAsync()
    {
        var options = new ApiOptions { Environment = EnvironmentName };
        await MergeAsync("appsettings.json", options);
        await MergeAsync($"appsettings.{EnvironmentName}.json", options);
        options.Validate(); // refuse HTTP hors environnement local explicitement autorisé (section 12)
        return options;
    }

    private static async Task MergeAsync(string fileName, ApiOptions target)
    {
        try
        {
            await using var stream = await FileSystem.OpenAppPackageFileAsync(fileName);
            using var doc = await JsonDocument.ParseAsync(stream);
            if (!doc.RootElement.TryGetProperty("Api", out var api)) return;
            // Fusion champ par champ : seules les valeurs présentes dans le fichier écrasent les valeurs par défaut.
            JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(api.GetRawText())?.ToList().ForEach(pair => Apply(target, pair.Key, pair.Value));
        }
        catch (FileNotFoundException) { /* fichier d'environnement optionnel */ }
    }

    private static void Apply(ApiOptions o, string name, JsonElement v)
    {
        switch (name)
        {
            case nameof(ApiOptions.BaseUrl): o.BaseUrl = v.GetString() ?? o.BaseUrl; break;
            case nameof(ApiOptions.HubPath): o.HubPath = v.GetString() ?? o.HubPath; break;
            case nameof(ApiOptions.TimeoutSeconds): o.TimeoutSeconds = v.GetInt32(); break;
            case nameof(ApiOptions.MaxGetRetries): o.MaxGetRetries = v.GetInt32(); break;
            case nameof(ApiOptions.RetryDelayMs): o.RetryDelayMs = v.GetInt32(); break;
            case nameof(ApiOptions.SearchDebounceMs): o.SearchDebounceMs = v.GetInt32(); break;
            case nameof(ApiOptions.ValuationRefreshMs): o.ValuationRefreshMs = v.GetInt32(); break;
            case nameof(ApiOptions.PageSize): o.PageSize = v.GetInt32(); break;
            case nameof(ApiOptions.ReservationMinutes): o.ReservationMinutes = v.GetInt32(); break;
            case nameof(ApiOptions.AllowInsecureLocalhost): o.AllowInsecureLocalhost = v.GetBoolean(); break;
            case nameof(ApiOptions.IdempotencyHeader): o.IdempotencyHeader = v.GetString() ?? o.IdempotencyHeader; break;
            case nameof(ApiOptions.CorrelationHeader): o.CorrelationHeader = v.GetString() ?? o.CorrelationHeader; break;
        }
    }
}
