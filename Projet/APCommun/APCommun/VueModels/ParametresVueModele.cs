using Microsoft.Maui.Networking;
using APCommun.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace APCommun.VueModels;

/// <summary>Paramètres : changer le thème (UX008) et se déconnecter (EF004).</summary>
public partial class ParametresVueModele : ObservableObject
{
    #region Attributs
    private readonly IAuthentificationService authService;
    private readonly ITempsReel tempsReel;
    private readonly INavigationService navigation;
    private readonly IDialogueService dialogue;
    private readonly IConnectivity connectivity;

    [ObservableProperty] private string texteTheme = "";
    [ObservableProperty] private bool estOccupe;
    #endregion

    // Services fournis par l'injection de dépendances (MauiProgram)
    public ParametresVueModele(IAuthentificationService authService, ITempsReel tempsReel, INavigationService navigation, IDialogueService dialogue, IConnectivity connectivity)
    {
        this.authService = authService;
        this.tempsReel = tempsReel;
        MettreAJourTexteTheme();
        this.navigation = navigation;
        this.dialogue = dialogue;
        this.connectivity = connectivity;
    }

    #region Méthodes
    private void MettreAJourTexteTheme() =>
        TexteTheme = ServiceTheme.EstClair ? Textes.Theme_Clair : Textes.Theme_Sombre;
    #endregion

    #region Commandes
    /// <summary>UX008 : bascule entre le thème clair et le thème sombre (choix mémorisé).</summary>
    [RelayCommand]
    private void ChangerTheme()
    {
        ServiceTheme.Basculer();
        MettreAJourTexteTheme();
    }

    /// <summary>EF004 : confirmation, arrêt du temps réel, jetons et cache effacés, retour à la connexion.</summary>
    [RelayCommand]
    private async Task SeDeconnecterAsync()
    {
        if (EstOccupe) return;
        bool confirme = await dialogue.ConfirmerAsync(
            Textes.Deconnexion_Titre, Textes.Deconnexion_Question,
            Textes.Deconnexion_Oui, Textes.Bouton_Annuler);
        if (!confirme) return;

        EstOccupe = true;
        try
        {
            // EF004 : la déconnexion a lieu même si l'arrêt du temps réel échoue.
            try { await tempsReel.ArreterAsync(); }
            catch (Exception ex) { Journal.Erreur("Arrêt du temps réel", ex); }
            authService.Deconnexion();
            // Navigation absolue : le bouton retour ne rouvre pas un écran authentifié
            await navigation.AllerAsync("//Connexion");
        }
        finally { EstOccupe = false; }
    }
    #endregion
}
