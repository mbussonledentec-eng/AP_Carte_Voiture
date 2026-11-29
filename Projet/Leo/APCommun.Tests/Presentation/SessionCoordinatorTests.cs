using APCommun.Services.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;

namespace APCommun.Tests.Presentation;

/// <summary>Couvre EF003–EF004 et ENF010 : cycle de vie de la session et du flux temps réel.</summary>
public class SessionCoordinatorTests
{
    private static (SessionCoordinator Coord, SessionManager Session, FakeRealtime Rt, FakeNavigation Nav, FakeDialogs Dialogs) Create()
    {
        var session = new SessionManager(new FakeSecureStore(), new InMemoryCacheStore());
        var rt = new FakeRealtime();
        var nav = new FakeNavigation();
        var dialogs = new FakeDialogs();
        return (new SessionCoordinator(session, rt, nav, dialogs, NullLogger<SessionCoordinator>.Instance), session, rt, nav, dialogs);
    }

    [Fact]
    public async Task Realtime_starts_after_authentication()
    {
        var (_, session, rt, _, _) = Create();
        await session.SetTokensAsync("a", "r");
        await session.SetUserAsync(new UserProfile("1", "alice", "Alice", 10m, "CRD"));
        await Waiter.UntilAsync(() => rt.StartCount == 1);
    }

    [Fact]
    public async Task Session_expiry_stops_realtime_returns_to_login_and_informs_the_user()
    {
        var (_, session, rt, nav, dialogs) = Create();
        await session.SetTokensAsync("a", "r");
        await session.ClearAsync(expired: true);
        await Waiter.UntilAsync(() => dialogs.Alerts.Count == 1);
        Assert.Equal(1, rt.StopCount);
        Assert.Contains("login", nav.Calls);
    }

    [Fact]
    public async Task Voluntary_logout_returns_to_login_without_an_expiry_message()
    {
        var (_, session, _, nav, dialogs) = Create();
        await session.SetTokensAsync("a", "r");
        await session.ClearAsync(expired: false);
        await Waiter.UntilAsync(() => nav.Calls.Contains("login"));
        Assert.Empty(dialogs.Alerts);
    }

    [Fact]
    public async Task Background_stops_the_stream_and_foreground_restarts_it_only_with_a_session()
    {
        var (coord, session, rt, _, _) = Create();
        await coord.OnForegroundAsync();
        Assert.Equal(0, rt.StartCount);                                     // pas de session : pas de flux

        await session.SetTokensAsync("a", "r");
        await coord.OnBackgroundAsync();
        Assert.Equal(1, rt.StopCount);                                      // ENF010 : coupé en arrière-plan
        await coord.OnForegroundAsync();
        Assert.Equal(1, rt.StartCount);
    }
}
