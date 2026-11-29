namespace APCommun.Services.Infrastructure;

/// <summary>
/// Cache local limité, en mémoire et isolé par compte (section 12) : un changement de compte ou une déconnexion le vide.
/// Aucune donnée n'est écrite sur disque : durée de conservation = durée du processus.
/// </summary>
public sealed class InMemoryCacheStore : ICacheStore
{
    private readonly object _lock = new();
    private readonly Dictionary<string, object> _items = new();
    private string? _scope;

    public void SetScope(string? accountKey)
    {
        lock (_lock)
        {
            var next = accountKey?.Trim().ToLowerInvariant();
            if (!string.Equals(_scope, next, StringComparison.Ordinal)) _items.Clear();
            _scope = next;
        }
    }

    public T? Get<T>(string key) where T : class
    {
        lock (_lock) return _scope is not null && _items.TryGetValue(key, out var v) ? v as T : null;
    }

    public void Set<T>(string key, T value) where T : class
    {
        lock (_lock) { if (_scope is not null) _items[key] = value; }
    }

    public void Clear() { lock (_lock) _items.Clear(); }
}
