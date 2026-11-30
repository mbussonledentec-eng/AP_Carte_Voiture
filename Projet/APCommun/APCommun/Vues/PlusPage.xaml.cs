using APCommun.Services;

namespace APCommun.Vues;

public record EntreeMenu(string Emoji, string Titre, string Resume, string Details);

public partial class PlusPage : ContentPage
{
    // Le portefeuille est maintenant l'onglet Garage, la connexion se fait au lancement.
    public List<EntreeMenu> Entrees { get; } = new()
    {
        new("🧾", "Historique", "Achats, ventes, réservations, cadeaux",
            "Achats · ventes · réservations · cadeaux · date · montant · statut"),
        new("🎁", "Cadeau / Transfert", "Offrir une carte à un autre joueur",
            "Sélection d'une carte · choix du bénéficiaire · confirmation du transfert"),
        new("🔔", "Notifications", "Activité de votre compte",
            "Notifications reçues · ordre exécuté · achat effectué · vente effectuée · cadeau reçu · réservation expirée"),
        new("⚙️", "Paramètres", "Compte, thème",
            "Gestion du compte · thème clair / sombre (optionnel)"),
    };

    public PlusPage()
    {
        InitializeComponent();
        BindingContext = this;
    }

    private async void OnDeconnexion(object? sender, EventArgs e)
    {
        bool confirme = await DisplayAlertAsync("Déconnexion", "Voulez-vous vous déconnecter ?", "Oui", "Non");
        if (!confirme) return;

        ServiceApi.Instance.Deconnexion();
        await Shell.Current.GoToAsync("//Connexion");
    }

    private async void OnEntreeTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Element { BindingContext: EntreeMenu entree })
        {
            await Shell.Current.GoToAsync(nameof(BientotPage), new ShellNavigationQueryParameters
            {
                { "Emoji", entree.Emoji }, { "Titre", entree.Titre }, { "Details", entree.Details }
            });
        }
    }
}
