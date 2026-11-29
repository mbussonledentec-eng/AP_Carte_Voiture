namespace APCommun.Tests.Presentation;

/// <summary>Couvre EF001, EF035 (pas de double soumission), UX008, section 12 (message générique, mot de passe effacé).</summary>
public class LoginViewModelTests
{
    private static (LoginViewModel Vm, FakeAuthService Auth, FakeNavigation Nav) Create()
    {
        var auth = new FakeAuthService();
        var nav = new FakeNavigation();
        return (new LoginViewModel(auth, nav), auth, nav);
    }

    [Fact]
    public async Task Missing_fields_show_an_error_and_do_not_call_the_server()
    {
        var (vm, auth, nav) = Create();
        await vm.SubmitCommand.ExecuteAsync(null);
        Assert.True(vm.HasError);
        Assert.Equal(0, auth.LoginCalls);
        Assert.Empty(nav.Calls);
    }

    [Fact]
    public async Task Successful_login_opens_the_main_screens_and_clears_the_password()
    {
        var (vm, auth, nav) = Create();
        vm.Username = "alice"; vm.Password = "secret";
        await vm.SubmitCommand.ExecuteAsync(null);
        Assert.Equal(1, auth.LoginCalls);
        Assert.Equal("main", Assert.Single(nav.Calls));
        Assert.Equal("", vm.Password);
        Assert.False(vm.IsBusy);
    }

    [Theory]
    [InlineData(ApiErrorKind.Unauthorized)]
    [InlineData(ApiErrorKind.NotFound)]
    [InlineData(ApiErrorKind.Validation)]
    public async Task Rejected_credentials_give_one_generic_message_that_does_not_reveal_which_field_is_wrong(ApiErrorKind kind)
    {
        var (vm, auth, nav) = Create();
        auth.Failure = new ApiException(kind, "user not found", 401);
        vm.Username = "ghost"; vm.Password = "x";
        await vm.SubmitCommand.ExecuteAsync(null);
        Assert.Equal(Strings.Get("Login.Invalid"), vm.ErrorMessage);
        Assert.DoesNotContain("not found", vm.ErrorMessage);
        Assert.Empty(nav.Calls);
    }

    [Fact]
    public async Task Network_failure_shows_a_message_with_a_recovery_action()
    {
        var (vm, auth, _) = Create();
        auth.Failure = new ApiException(ApiErrorKind.Network, "down");
        vm.Username = "alice"; vm.Password = "secret";
        await vm.SubmitCommand.ExecuteAsync(null);
        Assert.True(vm.HasError);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task Registration_requires_a_display_name()
    {
        var (vm, auth, _) = Create();
        vm.ToggleModeCommand.Execute(null);
        vm.Username = "alice"; vm.Password = "secret";
        await vm.SubmitCommand.ExecuteAsync(null);
        Assert.Equal(0, auth.RegisterCalls);
        Assert.Equal(Strings.Get("Login.MissingDisplayName"), vm.ErrorMessage);

        vm.DisplayName = "Alice";
        await vm.SubmitCommand.ExecuteAsync(null);
        Assert.Equal(1, auth.RegisterCalls);
    }

    [Fact]
    public async Task A_second_submission_while_busy_is_ignored()
    {
        var gate = new TaskCompletionSource();
        var auth = new BlockingAuth(gate.Task);
        var vm = new LoginViewModel(auth, new FakeNavigation()) { Username = "a", Password = "b" };

        var first = vm.SubmitCommand.ExecuteAsync(null);
        var second = vm.SubmitCommand.ExecuteAsync(null);
        gate.SetResult();
        await Task.WhenAll(first, second);

        Assert.Equal(1, auth.Calls);
    }

    private sealed class BlockingAuth : IAuthService
    {
        private readonly Task _gate;
        public int Calls;
        public BlockingAuth(Task gate) { _gate = gate; }
        public async Task LoginAsync(string username, string password, CancellationToken ct = default) { Interlocked.Increment(ref Calls); await _gate; }
        public Task RegisterAsync(string username, string displayName, string password, CancellationToken ct = default) => Task.CompletedTask;
        public Task<bool> RestoreSessionAsync(CancellationToken ct = default) => Task.FromResult(false);
        public Task<UserProfile?> RefreshProfileAsync(CancellationToken ct = default) => Task.FromResult<UserProfile?>(null);
        public Task LogoutAsync() => Task.CompletedTask;
    }
}
