using APCommun.Models;
using System.ComponentModel;

namespace APCommun.Services
{
    /// <summary>
    /// Joueur connecté (nom, solde) et bandeaux d'état, fournis par l'injection de dépendances.
    /// Implémentation : <see cref="Session"/>.
    /// </summary>
    public interface ISession : INotifyPropertyChanged
    {
        decimal? Solde { get; }
        string SoldeAffiche { get; }
        string NomAffiche { get; }
        string Identifiant { get; }
        string EtatConnexionTexte { get; }
        string Alerte { get; }

        /// <summary>Numéro de la session, augmenté à chaque <see cref="Vider"/> (DA-29).</summary>
        int Generation { get; }

        /// <summary>Envoyé à la fin de <see cref="Vider"/> : les écrans effacent les données du compte.</summary>
        event EventHandler? Videe;

        void MettreAJour(Moi moi);

        /// <summary>Vrai si le solde n'a pas été relu depuis <paramref name="delai"/>.</summary>
        bool ActualisationDue(TimeSpan delai);

        void MettreAJourConnexion(bool reseauDisponible, EtatTempsReel etatTempsReel, bool authentifie);
        void AfficherAlerte(string texte);
        void Vider();
    }
}
