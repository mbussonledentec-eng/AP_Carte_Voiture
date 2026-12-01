using APCommun.Models;
using System.Collections.ObjectModel;

namespace APCommun.Services
{
    /// <summary>
    /// Contrat du client REST de l'API (section 13 : services derrière des interfaces testables).
    /// Les ViewModels ne connaissent que cette interface : on peut la remplacer par un double de test
    /// ou par un serveur simulé sans toucher au code des écrans.
    /// Implémentation : <see cref="ServiceApi"/>.
    /// </summary>
    public interface IServiceApi
    {
        #region Session
        bool EstAuthentifie { get; }
        Moi? Profil { get; }
        Dictionary<Guid, Carte> CartesConnues { get; }

        Task SeConnecterAsync(string identifiant, string motDePasse);
        Task InscriptionAsync(string username, string displayName, string password);
        Task<bool> RestaurerSessionAsync();
        Task<bool> AssurerAuthentificationAsync();
        void Deconnexion();
        Task<Moi> RecupererMoiAsync();

        /// <summary>Jeton d'accès valide (renouvelé si besoin), utilisé par le canal temps réel.</summary>
        Task<string?> ObtenirJetonAsync();
        #endregion

        #region Catalogue et fiche
        Task<(List<Carte> Items, int TotalPages)> RecupererPageCartesAsync(int page, int taille = 20);
        Task<List<Carte>> RecupererCartesAsync();
        Task<DetailCarte> RecupererDetailAsync(Carte carte);
        Task<CoursCarte?> RecupererCoursAsync(Guid idCarte);
        Task<List<Offre>> RecupererOffresAsync(Carte carte);
        #endregion

        #region Achat et réservation
        Task<Recu> AcheterAsync(Offre offre, Carte? carte, string cleIdempotence);
        Task<Reservation> ReserverAsync(Offre offre);
        Task<List<Reservation>> RecupererReservationsAsync();
        Task AnnulerReservationAsync(Reservation r);
        #endregion

        #region Portefeuille et vente
        Task<List<PositionPortefeuille>> RecupererPortefeuilleAsync();
        Task<Dictionary<string, decimal>> RecupererCoutsAchatAsync();
        Task<ObservableCollection<CartePossedee>> RecupererCartesPossedeesAsync();
        Task<List<Offre>> RecupererMesOffresAsync(IEnumerable<Carte> cartes);
        Task CreerOffreAsync(PositionPortefeuille position, decimal prix);
        Task ModifierOffreAsync(Offre offre, decimal prix);
        Task SupprimerOffreAsync(Offre offre);
        #endregion

        #region Ordres automatiques
        Task<List<OrdreAuto>> RecupererOrdresAsync();
        Task CreerOrdreAsync(Carte carte, PositionPortefeuille? copie, bool achat, decimal seuil, DateTime expiration);
        Task ModifierOrdreAsync(OrdreAuto ordre, decimal seuil, DateTime expiration);
        Task AnnulerOrdreAsync(OrdreAuto ordre);
        #endregion

        #region Activité et cadeau
        Task<List<LigneHistorique>> RecupererHistoriqueAsync();
        Task<List<NotificationApi>> RecupererNotificationsAsync();
        Task MarquerNotificationLueAsync(NotificationApi notification);
        Task OffrirCarteAsync(PositionPortefeuille position, string destinataire, string cleIdempotence);
        #endregion
    }
}
