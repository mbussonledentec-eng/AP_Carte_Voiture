using APCommun.Models;

namespace APCommun.Services
{
    /// <summary>
    /// Canal temps réel (section 7.2). Les événements sont toujours déclenchés sur le thread
    /// d'interface : un ViewModel peut modifier ses propriétés directement dans le gestionnaire.
    /// Implémentation : <see cref="ServiceTempsReel"/> (SignalR).
    /// </summary>
    public interface ITempsReel
    {
        EtatTempsReel Etat { get; }

        /// <summary>Heure du dernier événement reçu (sert à savoir si le flux est vivant).</summary>
        DateTime DernierEvenement { get; }

        event EventHandler<EtatTempsReel>? EtatChange;
        event EventHandler<CoursRecu>? CoursMisAJour;
        event EventHandler<OffreModifiee>? OffreMiseAJour;
        event EventHandler<ReservationModifiee>? ReservationMiseAJour;
        event EventHandler<OrdreExecute>? OrdreExecuteRecu;
        event EventHandler<CadeauRecu>? CadeauArrive;

        /// <summary>
        /// Déclenché après chaque (re)connexion : les écrans rechargent leur état par REST
        /// avant de reprendre les événements, pour ne rien rater pendant la coupure.
        /// </summary>
        event EventHandler? Resynchronisation;

        /// <summary>Ouvre la connexion (après authentification). Sans effet si elle est déjà ouverte.</summary>
        Task DemarrerAsync();

        /// <summary>Ferme la connexion (déconnexion, application en arrière-plan).</summary>
        Task ArreterAsync();
    }
}
