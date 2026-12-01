using APCommun.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace APCommun.Services
{
    /// <summary>
    /// Joueur connecté : nom et solde, affichés en haut à droite de chaque page (BarreTitre).
    /// Une seule instance pour toute l'application : le code la reçoit par l'injection de
    /// dépendances (ISession) ; le XAML la lit avec {x:Static services:Session.Instance},
    /// car une vue XAML n'a pas de constructeur injecté. C'est le même objet.
    /// </summary>
    public partial class Session : ObservableObject, ISession
    {
        #region Attributs
        private static Session instance = new Session();
        private DateTime derniereMiseAJour = DateTime.MinValue;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(SoldeAffiche))]
        private decimal? solde;

        [ObservableProperty] private string nomAffiche = "";
        [ObservableProperty] private string identifiant = "";

        // Bandeau d'état en haut des pages : hors ligne ou temps réel interrompu (UX002, EF023)
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(AEtatConnexion))]
        private string etatConnexionTexte = "";

        // Bandeau d'alerte en bas des pages : ordre exécuté, cadeau reçu… (EF044, EF063)
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(AAlerte))]
        private string alerte = "";

        private CancellationTokenSource? minuteurAlerte;
        #endregion

        #region Constructeurs
        private Session() { }
        #endregion

        #region Propriétés
        public static Session Instance => instance;

        public bool AEtatConnexion => !string.IsNullOrEmpty(EtatConnexionTexte);
        public bool AAlerte => !string.IsNullOrEmpty(Alerte);

        public string SoldeAffiche => Solde is decimal s ? Affichage.Prix(s, null) : "—";
        #endregion

        #region Méthodes
        /// <summary>Appelé par ServiceApi à chaque lecture de /auth/me.</summary>
        public void MettreAJour(Moi moi)
        {
            Solde = moi.Solde;
            NomAffiche = moi.DisplayName ?? moi.Username ?? "";
            Identifiant = moi.Username ?? "";
            derniereMiseAJour = DateTime.Now;
        }

        /// <summary>Vrai si le solde n'a pas été relu depuis <paramref name="delai"/> (la lecture est faite par IAuthentificationService).</summary>
        public bool ActualisationDue(TimeSpan delai) => DateTime.Now - derniereMiseAJour >= delai;

        /// <summary>
        /// Met à jour le bandeau d'état. Texte + symbole, pas seulement une couleur (UX003).
        /// </summary>
        public void MettreAJourConnexion(bool reseauDisponible, EtatTempsReel etatTempsReel, bool authentifie)
        {
            if (!reseauDisponible)
                EtatConnexionTexte = Textes.Bandeau_HorsLigne;
            else if (authentifie && etatTempsReel is EtatTempsReel.Reconnexion or EtatTempsReel.Deconnecte)
                EtatConnexionTexte = Textes.Bandeau_TempsReelInterrompu;
            else
                EtatConnexionTexte = "";
        }

        /// <summary>Affiche une alerte pendant quelques secondes.</summary>
        public async void AfficherAlerte(string texte)
        {
            minuteurAlerte?.Cancel();
            minuteurAlerte = new CancellationTokenSource();
            CancellationToken jeton = minuteurAlerte.Token;

            Alerte = texte;
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(6), jeton);
                Alerte = "";
            }
            catch (TaskCanceledException) { /* une nouvelle alerte a remplacé celle-ci */ }
        }

        public void Vider()
        {
            Solde = null;
            NomAffiche = "";
            Identifiant = "";
            derniereMiseAJour = DateTime.MinValue;
            Alerte = "";
            EtatConnexionTexte = "";
        }
        #endregion
    }
}
