using APCommun.Services;
using APCommun.Vues;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace APCommun.VueModels;

// Repris de la page de connexion de Manoa, branché sur ServiceApi.
public partial class ConnexionVueModel : ObservableObject
{
    #region Attributs

    private ServiceApi serviceApi = ServiceApi.Instance;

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
            await serviceApi.SeConnecterAsync(Identifiant.Trim(), MotDePasse);
            MotDePasse = "";
            // Ouvre l'application (barre d'onglets), onglet Marché.
            await Shell.Current.GoToAsync("//CartePage");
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

    [RelayCommand]
    private async Task InscriptionAsync()
    {
        Message = "";
        await Shell.Current.GoToAsync(nameof(InscriptionPage));
    }

    #endregion
}
