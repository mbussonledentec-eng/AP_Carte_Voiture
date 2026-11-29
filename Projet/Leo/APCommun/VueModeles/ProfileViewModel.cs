using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace APCommun.VueModeles;

/// <summary>Profil, solde, état du temps réel et déconnexion (EF004). La déconnexion efface jetons et cache privé.</summary>
public sealed partial class ProfileViewModel : ViewModelBase
{
    private readonly IAuthService _auth;

    public ProfileViewModel(ScreenServices services, IAuthService auth) : base(services)
    {
        _auth = auth;
        SetContent();
    }

    [ObservableProperty] private string _displayName = "";
    [ObservableProperty] private string _username = "";
    [ObservableProperty] private string _balanceText = "—";

    protected override async Task OnAppearedAsync()
    {
        Apply(Services.Session.CurrentUser);
        try { Apply(await _auth.RefreshProfileAsync()); }
        catch (Exception) { /* profil conservé : seul le solde peut être périmé */ }
    }

    private void Apply(UserProfile? user)
    {
        if (user is null) return;
        DisplayName = user.DisplayName;
        Username = user.Username;
        BalanceText = Formatters.Money(user.Balance, user.Currency);
    }

    [RelayCommand]
    private async Task LogoutAsync()
    {
        if (!await Services.Dialogs.ConfirmAsync(Strings.Get("Common.Logout"), Strings.Get("Common.Logout") + " ?",
                Strings.Get("Common.Logout"), Strings.Get("Common.Cancel"))) return;
        await _auth.LogoutAsync(); // la session notifie le coordinateur : retour à la connexion, pile de navigation vidée
    }
}
