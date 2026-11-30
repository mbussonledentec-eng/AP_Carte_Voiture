using APCommun.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace APCommun.Services
{
    /// <summary>
    /// Joueur connecté : nom et solde, affichés en haut à droite de chaque page (BarreTitre).
    /// Une seule instance pour toute l'application.
    /// </summary>
    public partial class Session : ObservableObject
    {
        #region Attributs
        private static Session instance = new Session();
        private DateTime derniereMiseAJour = DateTime.MinValue;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(SoldeAffiche))]
        private double? solde;

        [ObservableProperty] private string nomAffiche = "";
        [ObservableProperty] private string identifiant = "";
        #endregion

        #region Constructeurs
        private Session() { }
        #endregion

        #region Propriétés
        public static Session Instance => instance;

        public string SoldeAffiche => Solde is double s ? Affichage.Prix(s, null) : "—";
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

        /// <summary>Relit le solde (au plus une fois toutes les 5 secondes).</summary>
        public async Task ActualiserAsync()
        {
            if (!ServiceApi.Instance.EstAuthentifie) return;
            if (DateTime.Now - derniereMiseAJour < TimeSpan.FromSeconds(5)) return;
            try { await ServiceApi.Instance.RecupererMoiAsync(); }
            catch { /* le solde garde sa dernière valeur */ }
        }

        public void Vider()
        {
            Solde = null;
            NomAffiche = "";
            Identifiant = "";
            derniereMiseAJour = DateTime.MinValue;
        }
        #endregion
    }
}
