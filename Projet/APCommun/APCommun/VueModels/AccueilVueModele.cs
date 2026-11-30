using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AtelierCartes.VuesModeles;

public partial class AccueilVueModele : ObservableObject
{
    #region Attributs
    [ObservableProperty] private string valeurAffichee = "0,00";
    [ObservableProperty] private int nombreCartes;
    #endregion

    #region Commandes
    [RelayCommand]
    private async Task AllerVersAsync(string route)
    {
        await Shell.Current.GoToAsync(route);
    }

    [RelayCommand]
    private async Task SeDeconnecterAsync()
    {
        await Shell.Current.GoToAsync("//connexion");
    }
    #endregion
}