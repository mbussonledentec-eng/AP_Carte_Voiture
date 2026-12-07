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
        new("⚙️", "Paramètres", "Thème, déconnexion",
            "Changer le thème · déconnexion", nameof(ParametresPage)),
    };

    // La session est fournie par l'injection de dépendances (MauiProgram).
    public PlusPage(Session session)
    {
        InitializeComponent();
        BindingContext = this;
        ProfilJoueur.BindingContext = session;   // carte « profil » : nom et identifiant du joueur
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
