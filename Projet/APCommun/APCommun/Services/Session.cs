using APCommun.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace APCommun.Services
{
    /// <summary>
    /// Joueur connecté : nom et solde, affichés en haut à droite de chaque page (BarreTitre).
    /// Une seule instance pour toute l'application, créée par l'injection de dépendances.
    /// Le code la reçoit par son constructeur (ISession) ; les composants XAML la récupèrent
    /// auprès du conteneur (voir Vues/LiaisonSession.cs). Aucune instance statique.
    /// </summary>
    public partial class Session : ObservableObject, ISession
    {
        #region Attributs
        private readonly IHorloge horloge;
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

        #region Événements
        /// <summary>
        /// Prévient que la session vient d'être vidée (déconnexion ou session expirée).
        /// Les ViewModels des onglets, qui restent en mémoire, effacent alors les données du compte.
        /// </summary>
        public event EventHandler? Videe;
        #endregion

        #region Constructeurs
        public Session(IHorloge horloge) { this.horloge = horloge; }
        #endregion

        #region Propriétés
        public bool AEtatConnexion => !string.IsNullOrEmpty(EtatConnexionTexte);
        public bool AAlerte => !string.IsNullOrEmpty(Alerte);

        public string SoldeAffiche => Solde is decimal s ? Affichage.Prix(s, null) : "—";

        /// <summary>
        /// Numéro de la session : il augmente à chaque déconnexion. ServiceApi le note avant chaque
        /// requête ; s'il a changé quand la réponse arrive, la réponse vient de l'ancien compte et
        /// elle est ignorée (DA-29).
        /// </summary>
        public int Generation { get; private set; }
        #endregion

        #region Méthodes
        /// <summary>Appelé par ServiceApi à chaque lecture de /auth/me.</summary>
        public void MettreAJour(Moi moi)
        {
            Solde = moi.Solde;
            NomAffiche = moi.DisplayName ?? moi.Username ?? "";
            Identifiant = moi.Username ?? "";
            derniereMiseAJour = horloge.Maintenant;
        }

        /// <summary>Vrai si le solde n'a pas été relu depuis <paramref name="delai"/> (la lecture est faite par IAuthentificationService).</summary>
        public bool ActualisationDue(TimeSpan delai) => horloge.Maintenant - derniereMiseAJour >= delai;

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
            Generation++;   // les réponses encore en route pour l'ancien compte seront ignorées
            minuteurAlerte?.Cancel();
            Solde = null;
            NomAffiche = "";
            Identifiant = "";
            derniereMiseAJour = DateTime.MinValue;
            Alerte = "";
            EtatConnexionTexte = "";
            Videe?.Invoke(this, EventArgs.Empty);
        }
        #endregion
    }
}
