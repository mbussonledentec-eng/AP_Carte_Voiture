namespace APCommun.Vues;

public record EntreeMenu(string Emoji, string Titre, string Resume, string Details);

public partial class PlusPage : ContentPage
{
    public List<EntreeMenu> Entrees { get; } = new()
    {
        new("💼", "Portefeuille", "Collection, valeur, gains et pertes",
            "Toutes les cartes possédées · quantité ou exemplaires · valeur actuelle · coût d'acquisition · gain / perte · performance globale du portefeuille"),
        new("🧾", "Historique", "Achats, ventes, réservations, cadeaux",
            "Achats · ventes · réservations · cadeaux · date · montant · statut"),
        new("🎁", "Cadeau / Transfert", "Offrir une carte à un autre joueur",
            "Sélection d'une carte · choix du bénéficiaire · confirmation du transfert"),
        new("🔔", "Notifications", "Activité de votre compte",
            "Notifications reçues · ordre exécuté · achat effectué · vente effectuée · cadeau reçu · réservation expirée"),
        new("⚙️", "Paramètres", "Compte, déconnexion, thème",
            "Déconnexion · gestion du compte · thème clair / sombre (optionnel)"),
        new("🔐", "Connexion", "Session et jeton",
            "Identifiant / mot de passe · connexion · déconnexion · gestion de session et renouvellement du jeton"),
    };

    public PlusPage()
    {
        InitializeComponent();
        BindingContext = this;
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
