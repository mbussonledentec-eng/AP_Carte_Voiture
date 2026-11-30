using APManoa.Services;
using APManoa.Vue;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace APManoa.VueModel;

public partial class ProfilVueModel : ObservableObject
{
    [RelayCommand]
    private void ChangerTheme()
    {
        Application.Current!.UserAppTheme =
            Application.Current.UserAppTheme ==
            AppTheme.Dark
            ? AppTheme.Light
            : AppTheme.Dark;
    }

    [RelayCommand]
    private async Task Deconnexion()
    {
        AuthService.Instance.Deconnexion();

        Application.Current!.MainPage =
        new NavigationPage(
            new ConnexionPage());
    }
}