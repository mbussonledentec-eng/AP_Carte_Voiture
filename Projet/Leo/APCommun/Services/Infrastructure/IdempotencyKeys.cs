namespace APCommun.Services.Infrastructure;

/// <summary>
/// Une clé d'idempotence par intention utilisateur (RM006). Tant que le résultat reste inconnu (réseau, délai, 5xx),
/// la même clé est réutilisée : la relance ne peut pas créer de seconde transaction.
/// </summary>
public sealed class IdempotencyKeys
{
    private readonly Dictionary<string, string> _keys = new();

    public string GetOrCreate(string intent)
    {
        lock (_keys)
        {
            if (!_keys.TryGetValue(intent, out var key)) _keys[intent] = key = Guid.NewGuid().ToString("N");
            return key;
        }
    }

    public void Release(string intent) { lock (_keys) _keys.Remove(intent); }
}
