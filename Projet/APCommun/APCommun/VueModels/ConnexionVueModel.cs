using APCommun.Services;
using APCommun.Vues;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace APCommun.VueModels;

// Repris de la page de connexion de Manoa, branché sur ServiceApi.
public partial class ConnexionVueModel : ObservableObject
{
    #region Attributs

    private readonly IAuthentificationService authService;
    private readonly ITempsReel tempsReel;
    private readonly INavigationService navigation;

    // Services fournis par l'injection de dépendances (MauiProgram)
    public ConnexionVueModel(IAuthentificationService authService, ITempsReel tempsReel, INavigationService navigation)
    {
        this.authService = authService;
        this.tempsReel = tempsReel;
        this.navigation = navigation;
    }

    [ObservableProperty]
    private string identifiant = "";

    [ObservableProperty]
    private string motDePasse = "";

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
    private async Task SeConnecterAsync()
    {
        if (EstOccupe)
            return;

        if (string.IsNullOrWhiteSpace(Identifiant) ||
            string.IsNullOrWhiteSpace(MotDePasse))
        {
            Message = "Saisissez votre identifiant et votre mot de passe.";
            return;
        }

        EstOccupe = true;
        Message = "";
        try
        {
            await authService.SeConnecterAsync(Identifiant.Trim(), MotDePasse);
            MotDePasse = "";
            await tempsReel.DemarrerAsync();   // section 7.2 : connexion temps réel après authentification
            // Ouvre l'application (barre d'onglets), onglet Marché.
            await navigation.AllerAsync("//CartePage");
        }
        catch (Exception erreur)
        {
            Message = erreur.Message;
        }
        finally
        {
            EstOccupe = false;
        }
    }

    /// <summary>REC01 : au lancement, reprend la session mémorisée sans repasser par le formulaire.</summary>
    public async Task RestaurerSessionAsync()
    {
        if (EstOccupe || authService.EstAuthentifie) return;
        EstOccupe = true;
        try
        {
            if (await authService.RestaurerSessionAsync())
            {
                await tempsReel.DemarrerAsync();
                await navigation.AllerAsync("//CartePage");
            }
        }
        finally { EstOccupe = false; }
    }

    [RelayCommand]
    private async Task InscriptionAsync()
    {
        Message = "";
        await navigation.AllerAsync(nameof(InscriptionPage));
    }

    #endregion
}
