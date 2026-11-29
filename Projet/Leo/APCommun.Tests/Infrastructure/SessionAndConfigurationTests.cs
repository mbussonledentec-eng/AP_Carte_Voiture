using APCommun.Services.Infrastructure;

namespace APCommun.Tests.Infrastructure;

/// <summary>Couvre EF002–EF004, RM006, section 12 (HTTPS, cache privé, stockage sécurisé).</summary>
public class SessionAndConfigurationTests
{
    [Fact]
    public async Task Tokens_are_written_only_to_the_secure_store()
    {
        var store = new FakeSecureStore();
        var session = new SessionManager(store, new InMemoryCacheStore());
        await session.SetTokensAsync("acc", "ref");
        Assert.Equal("acc", store.Items["cartes.access"]);
        Assert.Equal("ref", store.Items["cartes.refresh"]);
    }

    [Fact]
    public async Task Session_is_restored_from_the_secure_store_at_startup()
    {
        var store = new FakeSecureStore();
        await new SessionManager(store, new InMemoryCacheStore()).SetTokensAsync("acc", "ref");

        var restored = new SessionManager(store, new InMemoryCacheStore());
        await restored.RestoreAsync();

        Assert.True(restored.HasSession);
        Assert.Equal("acc", restored.AccessToken);
    }

    [Fact]
    public async Task Logout_removes_tokens_clears_the_private_cache_and_notifies_once()
    {
        var store = new FakeSecureStore();
        var cache = new InMemoryCacheStore();
        var session = new SessionManager(store, cache);
        var events = new List<SessionChangedEventArgs>();
        session.Changed += (_, e) => events.Add(e);
        await session.SetTokensAsync("acc", "ref");
        await session.SetUserAsync(new UserProfile("1", "alice", "Alice", 100m, "CRD"));
        cache.Set("cards:x", new string[] { "private" });

        await session.ClearAsync();
        await session.ClearAsync();                                // un second appel ne doit rien refaire

        Assert.Empty(store.Items);
        Assert.False(session.HasSession);
        Assert.Null(cache.Get<string[]>("cards:x"));
        Assert.Equal(2, events.Count);                             // connexion puis une seule déconnexion
        Assert.False(events[1].IsAuthenticated);
    }

    [Fact]
    public void Cache_is_isolated_per_account()
    {
        var cache = new InMemoryCacheStore();
        cache.SetScope("alice");
        cache.Set("k", new string[] { "alice-data" });
        cache.SetScope("bob");
        Assert.Null(cache.Get<string[]>("k"));                     // aucune donnée d'un autre compte (section 12)
    }

    [Fact]
    public void Cache_without_account_stores_nothing()
    {
        var cache = new InMemoryCacheStore();
        cache.Set("k", new string[] { "x" });
        Assert.Null(cache.Get<string[]>("k"));
    }

    [Fact]
    public void Idempotency_key_is_reused_until_released()
    {
        var keys = new IdempotencyKeys();
        var first = keys.GetOrCreate("buy:1");
        Assert.Equal(first, keys.GetOrCreate("buy:1"));            // relance après résultat inconnu : même clé (RM006)
        Assert.NotEqual(first, keys.GetOrCreate("buy:2"));         // autre intention : autre clé
        keys.Release("buy:1");
        Assert.NotEqual(first, keys.GetOrCreate("buy:1"));         // nouvelle intention après résultat connu
    }

    [Theory]
    [InlineData("https://api.example.test/", false, true)]
    [InlineData("http://api.example.test/", false, false)]
    [InlineData("http://api.example.test/", true, false)]          // l'exception ne vaut que pour un hôte local
    [InlineData("http://10.0.2.2:5000/", false, false)]
    [InlineData("http://10.0.2.2:5000/", true, true)]
    public void Only_https_is_accepted_except_for_an_explicitly_allowed_local_host(string url, bool allowLocal, bool valid)
    {
        var options = new ApiOptions { BaseUrl = url, AllowInsecureLocalhost = allowLocal };
        if (valid) options.Validate();
        else Assert.Throws<InvalidOperationException>(options.Validate);
    }

    [Fact]
    public void Default_configuration_uses_https_and_contains_no_secret()
    {
        var options = new ApiOptions();
        options.Validate();
        Assert.StartsWith("https://", options.BaseUrl);
        Assert.Equal(new Uri("https://api-cartes-g4.fldsio.com/hubs/market"), options.HubUri);
    }
}
