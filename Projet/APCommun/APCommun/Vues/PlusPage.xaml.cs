using APCommun.Services;

namespace APCommun.Vues;

public record EntreeMenu(string Emoji, string Titre, string Resume, string Details, string? Route = null);

public partial class PlusPage : ContentPage
{
    // Le portefeuille est maintenant l'onglet Garage, la connexion se fait au lancement.
    public List<EntreeMenu> Entrees { get; } = new()
    {
        new("🧾", "Historique", "Achats, ventes, réservations, cadeaux",
            "Achats · ventes · réservations · cadeaux · date · montant · statut", nameof(HistoriquePage)),
        new("🎁", "Cadeau / Transfert", "Offrir une carte à un autre joueur",
            "Sélection d'une carte · choix du bénéficiaire · confirmation du transfert", nameof(CadeauPage)),
        new("🔔", "Notifications", "Activité de votre compte",
            "Notifications reçues · ordre exécuté · achat effectué · vente effectuée · cadeau reçu · réservation expirée", nameof(NotificationsPage)),
        new("⚙️", "Paramètres", "Compte, connexions, données de l'appareil",
            "Gestion du compte · état des connexions · déconnexion", nameof(ParametresPage)),
    };

    private readonly IServiceApi api;
    private readonly ITempsReel tempsReel;

    // Services fournis par l'injection de dépendances (MauiProgram)
    public PlusPage(IServiceApi api, ITempsReel tempsReel)
    {
        InitializeComponent();
        this.api = api;
        this.tempsReel = tempsReel;
        BindingContext = this;
    }

    private async void OnDeconnexion(object? sender, EventArgs e)
    {
        bool confirme = await DisplayAlertAsync("Déconnexion", "Voulez-vous vous déconnecter ?", "Oui", "Non");
        if (!confirme) return;

        await tempsReel.ArreterAsync();
        api.Deconnexion();   // EF004 : jetons et cache privé effacés
        await Shell.Current.GoToAsync("//Connexion");
    }

    private async void OnEntreeTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Element { BindingContext: EntreeMenu entree })
        {
            if (entree.Route != null)
            {
                await Shell.Current.GoToAsync(entree.Route);
                return;
            }
            await Shell.Current.GoToAsync(nameof(BientotPage), new ShellNavigationQueryParameters
            {
                { "Emoji", entree.Emoji }, { "Titre", entree.Titre }, { "Details", entree.Details }
            });
        }
    }
}
