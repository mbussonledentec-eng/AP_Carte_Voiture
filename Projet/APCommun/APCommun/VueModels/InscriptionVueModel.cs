using APCommun.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace APCommun.VueModels;

// Repris de la page d'inscription de Manoa, branché sur ServiceApi.
public partial class InscriptionVueModel : ObservableObject
{
    #region Attributs

    private readonly IAuthentificationService authService;
    private readonly ITempsReel tempsReel;
    private readonly INavigationService navigation;

    // Services fournis par l'injection de dépendances (MauiProgram)
    public InscriptionVueModel(IAuthentificationService authService, ITempsReel tempsReel, INavigationService navigation)
    {
        this.authService = authService;
        this.tempsReel = tempsReel;
        this.navigation = navigation;
    }

    [ObservableProperty] private string username = "";
    [ObservableProperty] private string displayName = "";
    [ObservableProperty] private string password = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AMessage))]
    private string message = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstDisponible))]
    private bool estOccupe;

    #endregion

    #region Proprietes

    public bool EstDisponible => !EstOccupe;
    public bool AMessage => !string.IsNullOrEmpty(Message);

    #endregion

    #region Commandes

    [RelayCommand]
    private async Task InscriptionAsync()
    {
        if (EstOccupe)
            return;

        if (string.IsNullOrWhiteSpace(Username) ||
            string.IsNullOrWhiteSpace(DisplayName) ||
            string.IsNullOrWhiteSpace(Password))
        {
            Message = "Remplissez les trois champs.";
            return;
        }

        EstOccupe = true;
        Message = "";
        try
        {
            await authService.InscriptionAsync(Username.Trim(), DisplayName.Trim(), Password);

            // Compte créé : on connecte directement le joueur.
            await authService.SeConnecterAsync(Username.Trim(), Password);
            Password = "";
            await tempsReel.DemarrerAsync();
            await navigation.AllerAsync("//CartePage");
        }
        catch (Exception ex)
        {
            Message = ex.Message;
        }
        finally
        {
            EstOccupe = false;
        }
    }

    [RelayCommand]
    private async Task RetourAsync()
    {
        await navigation.RetourAsync();
    }

    #endregion
}
