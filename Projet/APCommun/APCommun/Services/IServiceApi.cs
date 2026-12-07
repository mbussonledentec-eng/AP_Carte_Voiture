using APCommun.Models;
using System.Collections.ObjectModel;

namespace APCommun.Services
{
    // Contrats du client REST (section 13 : services derrière des interfaces testables).
    // Un écran ne dépend que du domaine dont il a besoin : pour le tester, on remplace
    // seulement cette petite interface par un double, et non une API de 35 méthodes.
    // Implémentation unique : ServiceApi.

    /// <summary>Connexion, session, profil et solde.</summary>
    public interface IAuthentificationService
    {
        bool EstAuthentifie { get; }
        Moi? Profil { get; }

        /// <summary>
        /// EF003 / REC15 : la session ouverte ne peut plus être renouvelée (renouvellement refusé).
        /// L'application revient alors à l'écran de connexion (abonnement dans App.xaml.cs).
        /// </summary>
        event EventHandler? SessionExpiree;

        Task SeConnecterAsync(string identifiant, string motDePasse);
        Task InscriptionAsync(string username, string displayName, string password);
        Task<bool> RestaurerSessionAsync();
        Task<bool> AssurerAuthentificationAsync();
        void Deconnexion();
        Task<Moi> RecupererMoiAsync();

        /// <summary>Relit le solde affiché en haut à droite (au plus une fois toutes les 5 secondes).</summary>
        Task ActualiserSoldeAsync();

        /// <summary>Jeton d'accès valide (renouvelé si besoin), utilisé par le canal temps réel.</summary>
        Task<string?> ObtenirJetonAsync();
    }

    /// <summary>Catalogue, fiche d'une carte, cours et offres.</summary>
    public interface ICatalogueService
    {
        Dictionary<Guid, Carte> CartesConnues { get; }
        Task<(List<Carte> Items, int TotalPages)> RecupererPageCartesAsync(int page, int taille = 20, CancellationToken annulation = default);
        Task<List<Carte>> RecupererCartesAsync(CancellationToken annulation = default);
        Task<DetailCarte> RecupererDetailAsync(Carte carte, CancellationToken annulation = default);
        Task<CoursCarte?> RecupererCoursAsync(Guid idCarte, CancellationToken annulation = default);
        Task<List<Offre>> RecupererOffresAsync(Carte carte, CancellationToken annulation = default);
    }

    /// <summary>Achat, réservation, portefeuille et vente.</summary>
    public interface ITransactionService
    {
        Task<Recu> AcheterAsync(Offre offre, Carte? carte, string cleIdempotence);

        /// <summary>
        /// Section 7.3 (réponse de transaction inconnue) : relit l'historique pour savoir si l'achat a bien eu lieu
        /// avant de proposer un nouvel essai. Renvoie le reçu reconstitué, ou null si aucun achat n'est trouvé.
        /// </summary>
        Task<Recu?> VerifierAchatAsync(Offre offre, Carte? carte, DateTime depuis);
        Task<Reservation> ReserverAsync(Offre offre);
        Task<List<Reservation>> RecupererReservationsAsync();
        Task AnnulerReservationAsync(Reservation r);

        Task<List<PositionPortefeuille>> RecupererPortefeuilleAsync();
        Task<Dictionary<string, decimal>> RecupererCoutsAchatAsync();
        Task<ObservableCollection<CartePossedee>> RecupererCartesPossedeesAsync();
        Task<List<Offre>> RecupererMesOffresAsync(IEnumerable<Carte> cartes);
        Task CreerOffreAsync(PositionPortefeuille position, decimal prix);
        Task ModifierOffreAsync(Offre offre, decimal prix);
        Task SupprimerOffreAsync(Offre offre);
    }

    /// <summary>Ordres automatiques (achat / vente à seuil).</summary>
    public interface IOrdreService
    {
        Task<List<OrdreAuto>> RecupererOrdresAsync();
        Task CreerOrdreAsync(Carte carte, PositionPortefeuille? copie, bool achat, decimal seuil, DateTime expiration, int quantite = 1);
        Task ModifierOrdreAsync(OrdreAuto ordre, decimal seuil, DateTime expiration);
        Task AnnulerOrdreAsync(OrdreAuto ordre);
    }

    /// <summary>Historique, notifications et cadeaux.</summary>
    public interface IActiviteService
    {
        Task<List<LigneHistorique>> RecupererHistoriqueAsync();
        Task<List<NotificationApi>> RecupererNotificationsAsync();
        Task MarquerNotificationLueAsync(NotificationApi notification);
        Task OffrirCarteAsync(PositionPortefeuille position, string destinataire, string cleIdempotence);
    }

    /// <summary>Ensemble des contrats, implémenté par ServiceApi (utilisé seulement pour l'enregistrement).</summary>
    public interface IServiceApi : IAuthentificationService, ICatalogueService, ITransactionService, IOrdreService, IActiviteService
    {
    }
}
