using APCommun.Models;
using APCommun.Services;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Networking;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace APCommun.VueModels;

/// <summary>
/// Paramètres : compte connecté, état des connexions, données conservées sur l'appareil,
/// déconnexion (EF004).
/// </summary>
public partial class ParametresVueModele : ObservableObject
{
    #region Attributs
    private readonly IServiceApi api;
    private readonly ITempsReel tempsReel;

    [ObservableProperty] private string nomCompte = "";
    [ObservableProperty] private string identifiantCompte = "";
    [ObservableProperty] private string soldeTexte = "—";
    [ObservableProperty] private string reseauTexte = "";
    [ObservableProperty] private string tempsReelTexte = "";
    [ObservableProperty] private bool estOccupe;
    [ObservableProperty] private string texteTheme = "";
    #endregion

    // Services fournis par l'injection de dépendances (MauiProgram)
    public ParametresVueModele(IServiceApi api, ITempsReel tempsReel)
    {
        this.api = api;
        this.tempsReel = tempsReel;
    }

    #region Propriétés
    public string AdresseApi => ConfigurationApi.UrlBase;
    public string Version => $"Version {AppInfo.Current.VersionString}";
    #endregion

    #region Méthodes
    /// <summary>Relit le compte et l'état des connexions (appelé à l'affichage de la page).</summary>
    public async Task ChargerAsync()
    {
        MettreAJourTexteTheme();
        await Session.Instance.ActualiserAsync();
        NomCompte = string.IsNullOrEmpty(Session.Instance.NomAffiche) ? "—" : Session.Instance.NomAffiche;
        IdentifiantCompte = string.IsNullOrEmpty(Session.Instance.Identifiant) ? "—" : "@" + Session.Instance.Identifiant;
        SoldeTexte = Session.Instance.SoldeAffiche;

        ReseauTexte = Connectivity.Current.NetworkAccess == NetworkAccess.Internet
            ? Textes.Reseau_Connecte
            : Textes.Reseau_HorsLigne;

        TempsReelTexte = tempsReel.Etat switch
        {
            EtatTempsReel.Connecte => Textes.TempsReel_Connecte,
            EtatTempsReel.Connexion => Textes.TempsReel_Connexion,
            EtatTempsReel.Reconnexion => Textes.TempsReel_Reconnexion,
            _ => Textes.TempsReel_Arrete
        };
    }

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
    [RelayCommand]
    private async Task SeDeconnecterAsync()
    {
        if (EstOccupe) return;
        bool confirme = await Shell.Current.DisplayAlertAsync(
            Textes.Deconnexion_Titre, Textes.Deconnexion_Question,
            Textes.Deconnexion_Oui, Textes.Bouton_Annuler);
        if (!confirme) return;

        EstOccupe = true;
        try
        {
            await tempsReel.ArreterAsync();
            api.Deconnexion();   // EF004 : jetons et cache privé effacés
            // Navigation absolue : le bouton retour ne rouvre pas un écran authentifié
            await Shell.Current.GoToAsync("//Connexion");
        }
        finally { EstOccupe = false; }
    }
    #endregion
}
