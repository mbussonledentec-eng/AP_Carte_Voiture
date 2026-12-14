using APCommun.Models;
using APCommun.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace APCommun.VueModels
{
    /// <summary>
    /// Garage = portefeuille / collection : cartes possédées, quantités, valeur,
    /// coût d'acquisition, gain / perte et performance globale.
    /// </summary>
    public partial class GarageViewModel : VueModeleCompte
    {
        #region Attributs
        private readonly ITransactionService transactionService;
        private readonly ITempsReel tempsReel;

        // Services fournis par l'injection de dépendances (MauiProgram)
        public GarageViewModel(ITransactionService transactionService, ITempsReel tempsReel, ISession session)
            : base(session)
        {
            this.transactionService = transactionService;
            this.tempsReel = tempsReel;
        }

        [ObservableProperty] private ObservableCollection<LigneGarage> lignes = new();
        [ObservableProperty] private bool estOccupe;
        [ObservableProperty] private bool estVide;

        [ObservableProperty] [NotifyPropertyChangedFor(nameof(AMessage))] private string message = "";

        // Résumé du portefeuille
        [ObservableProperty] private string valeurTotale = "—";
        [ObservableProperty] private string coutTotal = "—";
        [ObservableProperty] private string gainTotal = "—";
        [ObservableProperty] private string performance = "";
        [ObservableProperty] private Color couleurGain = Color.FromArgb("#8B93B8");
        [ObservableProperty] private string resume = "";
        #endregion

        #region Propriétés
        public bool AMessage => !string.IsNullOrEmpty(Message);
        #endregion

        #region Commandes
        [RelayCommand]
        private async Task ChargerAsync()
        {
            if (EstOccupe) return;
            EstOccupe = true;
            Message = "";
            try
            {
                List<PositionPortefeuille> positions = await transactionService.RecupererPortefeuilleAsync();

                // Coûts absents du portefeuille → on les cherche dans l'historique des transactions.
                if (positions.Any(p => p.CoutAcquisition == null))
                {
                    Dictionary<string, decimal> couts = await transactionService.RecupererCoutsAchatAsync();
                    foreach (PositionPortefeuille p in positions)
                        if (p.CoutAcquisition == null && couts.TryGetValue(p.Id, out decimal c))
                            p.CoutAcquisition = c * p.Quantite;
                }

                // Regroupement des exemplaires d'une même carte.
                List<LigneGarage> liste = positions
                    .GroupBy(p => p.Carte.Id)
                    .Select(g => new LigneGarage
                    {
                        Carte = g.First().Carte,
                        Quantite = g.Sum(p => p.Quantite),
                        ValeurActuelle = g.Sum(p => p.ValeurActuelle ?? p.Carte.Prix * p.Quantite),
                        // Coût connu seulement si on le connaît pour tous les exemplaires.
                        CoutAcquisition = g.All(p => p.CoutAcquisition != null)
                            ? g.Sum(p => p.CoutAcquisition!.Value) : null
                    })
                    .OrderByDescending(l => l.ValeurActuelle)
                    .ToList();

                Lignes = new ObservableCollection<LigneGarage>(liste);
                EstVide = liste.Count == 0;
                CalculerResume(liste);
            }
            catch (OperationCanceledException) { /* réponse de l'ancien compte (DA-29) : ignorée */ }
            catch (Exception ex)
            {
                Message = ex is ApiException a ? a.Titre + " — " + a.Message : ex.Message;
            }
            finally
            {
                EstOccupe = false;
            }
        }
        #endregion

        #region Temps réel
        private bool actif;

        public void Activer()
        {
            if (actif) return;
            actif = true;
            tempsReel.OrdreExecuteRecu += OnChangementPortefeuille;
            tempsReel.CadeauArrive += OnChangementPortefeuille;
            tempsReel.Resynchronisation += OnChangementPortefeuille;
        }

        public void Desactiver()
        {
            if (!actif) return;
            actif = false;
            tempsReel.OrdreExecuteRecu -= OnChangementPortefeuille;
            tempsReel.CadeauArrive -= OnChangementPortefeuille;
            tempsReel.Resynchronisation -= OnChangementPortefeuille;
        }

        // EF044 / REC09 / REC12 : le portefeuille est relu dès qu'un événement le modifie
        private async void OnChangementPortefeuille(object? sender, object e) =>
            await ChargerCommand.ExecuteAsync(null);
        #endregion

        #region Méthodes
        /// <summary>DA-29 : déconnexion → plus aucune carte, valeur ni gain du compte précédent.</summary>
        protected override void ViderDonnees()
        {
            Lignes = new ObservableCollection<LigneGarage>();
            EstVide = false;
            EstOccupe = false;
            Message = "";
            ValeurTotale = "—";
            CoutTotal = "—";
            GainTotal = "—";
            Performance = "";
            CouleurGain = Color.FromArgb("#8B93B8");
            Resume = "";
        }

        private void CalculerResume(List<LigneGarage> liste)
        {
            string? devise = liste.FirstOrDefault()?.Carte.Devise;
            int exemplaires = liste.Sum(l => l.Quantite);
            Resume = $"{liste.Count} carte(s) · {exemplaires} exemplaire(s)";
            ValeurTotale = Affichage.Prix(liste.Sum(l => l.ValeurActuelle), devise);

            // Gain / perte et performance : seulement sur les cartes dont on connaît le coût.
            List<LigneGarage> connues = liste.Where(l => l.CoutAcquisition != null).ToList();
            if (connues.Count == 0)
            {
                CoutTotal = "—";
                GainTotal = "—";
                Performance = "Coût d'acquisition non disponible";
                CouleurGain = Color.FromArgb("#8B93B8");
                return;
            }

            decimal cout = connues.Sum(l => l.CoutAcquisition!.Value);
            decimal gain = connues.Sum(l => l.Gain!.Value);
            CoutTotal = Affichage.Prix(cout, devise);
            GainTotal = (gain >= 0 ? "+" : "−") + Affichage.Prix(Math.Abs(gain), devise);
            Performance = cout > 0 ? $"{gain / cout * 100:+0.0;−0.0} %" : "";
            CouleurGain = Color.FromArgb(gain > 0 ? "#34D399" : gain < 0 ? "#F87171" : "#8B93B8");
        }
        #endregion
    }
}
