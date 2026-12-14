using APCommun.Models;
using APCommun.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace APCommun.VueModels
{
    public partial class VenteViewModel : VueModeleCompte
    {
        private static readonly Color Rouge = Color.FromArgb("#F87171");
        private static readonly Color Vert = Color.FromArgb("#34D399");

        private readonly ITransactionService transactionService;
        private readonly IDialogueService dialogue;

        // Services fournis par l'injection de dépendances (MauiProgram)
        public VenteViewModel(ITransactionService transactionService, IDialogueService dialogue, ISession session)
            : base(session)
        {
            this.transactionService = transactionService;
            this.dialogue = dialogue;
        }
        private Offre? offreEnEdition;

        [ObservableProperty] private ObservableCollection<PositionPortefeuille> positions = new();
        [ObservableProperty] private PositionPortefeuille? positionChoisie;
        [ObservableProperty] private ObservableCollection<Offre> mesOffres = new();
        [ObservableProperty] private string prixTexte = "";
        [ObservableProperty] private string coursIndicatif = "";
        [ObservableProperty] private bool estOccupe;
        [ObservableProperty] private bool aucuneOffre;

        [ObservableProperty] [NotifyPropertyChangedFor(nameof(PeutChoisirCarte))] private bool enEdition;
        [ObservableProperty] private string titreFormulaire = "Créer une offre";
        [ObservableProperty] private string boutonTexte = "Publier l'offre";

        [ObservableProperty] [NotifyPropertyChangedFor(nameof(AMessage))] private string message = "";
        [ObservableProperty] private Color couleurMessage = Vert;

        [ObservableProperty] private bool aOffreASupprimer;
        [ObservableProperty] private string suppressionTexte = "";
        private Offre? offreASupprimer;

        public bool PeutChoisirCarte => !EnEdition;
        public bool AMessage => !string.IsNullOrEmpty(Message);

        partial void OnPositionChoisieChanged(PositionPortefeuille? value) =>
            CoursIndicatif = value == null ? "" : "Cours actuel : " + value.Carte.PrixAffiche;

        private void Info(string texte) { CouleurMessage = Vert; Message = texte; }
        private void Erreur(Exception ex)
        {
            if (ex is OperationCanceledException) return;   // réponse de l'ancien compte (DA-29) : rien à afficher
            CouleurMessage = Rouge;
            Message = ex is ApiException a && a.Message != a.Titre ? $"{a.Titre} — {a.Message}"
                    : ex is ApiException b ? b.Titre : ex.Message;
        }

        [RelayCommand]
        private async Task ChargerAsync()
        {
            if (EstOccupe) return;
            try
            {
                EstOccupe = true;
                Message = "";
                try
                {
                    var pos = await transactionService.RecupererPortefeuilleAsync();
                    Positions = new ObservableCollection<PositionPortefeuille>(pos);
                }
                catch (OperationCanceledException) { return; }   // compte changé pendant le chargement
                catch (Exception ex) { Erreur(ex); }

                await RechargerOffresAsync();
            }
            finally { EstOccupe = false; }
        }

        [RelayCommand]
        private async Task EnregistrerAsync()
        {
            if (EstOccupe) return;
            if (!Affichage.TryPrix(PrixTexte, out decimal prix))
            {
                Erreur(new Exception("Saisissez un prix de vente supérieur à 0."));
                return;
            }
            if (!EnEdition && PositionChoisie == null)
            {
                Erreur(new Exception("Choisissez d'abord une carte à vendre."));
                return;
            }

            // On garde l'offre ou l'exemplaire choisis AVANT la question : pendant que la boîte de dialogue
            // est ouverte, l'écran peut changer (déconnexion, autre sélection). Plus besoin de « ! ».
            Offre? offreAModifier = EnEdition ? offreEnEdition : null;
            PositionPortefeuille? positionAVendre = PositionChoisie;
            if (offreAModifier == null && positionAVendre == null) return;

            // UX006 : récapitulatif avant de publier ou modifier une offre
            string recapitulatif = offreAModifier != null
                ? string.Format(Textes.Vente_RecapModification, offreAModifier.NomCarte, Affichage.Prix(prix, offreAModifier.Devise))
                : string.Format(Textes.Vente_RecapPublication, positionAVendre!.Carte.NomComplet, Affichage.Prix(prix, positionAVendre.Carte.Devise));
            if (!await dialogue.ConfirmerAsync(Textes.Confirmation_Titre, recapitulatif, Textes.Bouton_Confirmer, Textes.Bouton_Annuler))
                return;

            try
            {
                EstOccupe = true;
                if (offreAModifier != null)
                {
                    await transactionService.ModifierOffreAsync(offreAModifier, prix);
                    Info("Offre modifiée.");
                }
                else if (positionAVendre != null)
                {
                    await transactionService.CreerOffreAsync(positionAVendre, prix);
                    Info("Offre publiée sur le marché.");
                }
                ReinitialiserFormulaire();
            }
            catch (Exception ex) { Erreur(ex); return; }
            finally { EstOccupe = false; }

            await RechargerOffresAsync();
        }

        private async Task RechargerOffresAsync()
        {
            try
            {
                var offres = await transactionService.RecupererMesOffresAsync(Positions.Select(p => p.Carte));
                MesOffres = new ObservableCollection<Offre>(offres);
                AucuneOffre = offres.Count == 0;
            }
            catch (Exception ex) { Erreur(ex); }
        }

        /// <summary>DA-29 : déconnexion → exemplaires, offres et formulaire du compte précédent effacés.</summary>
        protected override void ViderDonnees()
        {
            ReinitialiserFormulaire();
            AnnulerSuppression();
            Positions = new ObservableCollection<PositionPortefeuille>();
            MesOffres = new ObservableCollection<Offre>();
            AucuneOffre = false;
            CoursIndicatif = "";
            Message = "";
            EstOccupe = false;
        }

        private void ReinitialiserFormulaire()
        {
            offreEnEdition = null;
            EnEdition = false;
            PrixTexte = "";
            PositionChoisie = null;
            TitreFormulaire = "Créer une offre";
            BoutonTexte = "Publier l'offre";
        }

        // Appelées depuis le code-behind (boutons des lignes de la liste)
        public void Modifier(Offre offre)
        {
            offreEnEdition = offre;
            EnEdition = true;
            PrixTexte = offre.Prix.ToString("0.##", Affichage.Fr);
            CoursIndicatif = "Offre : " + offre.NomCarte;
            TitreFormulaire = "Modifier l'offre";
            BoutonTexte = "Enregistrer le nouveau prix";
            Message = "";
        }

        public void DemanderSuppression(Offre offre)
        {
            offreASupprimer = offre;
            SuppressionTexte = $"Supprimer l'offre « {offre.NomCarte} » à {offre.PrixAffiche} ?";
            AOffreASupprimer = true;
        }

        [RelayCommand]
        private void AnnulerEdition() { ReinitialiserFormulaire(); CoursIndicatif = ""; }

        [RelayCommand]
        private void AnnulerSuppression() { offreASupprimer = null; AOffreASupprimer = false; }

        [RelayCommand]
        private async Task ConfirmerSuppressionAsync()
        {
            if (offreASupprimer == null || EstOccupe) return;
            try
            {
                EstOccupe = true;
                await transactionService.SupprimerOffreAsync(offreASupprimer);
                Info("Offre supprimée.");
            }
            catch (Exception ex) { Erreur(ex); }
            finally { EstOccupe = false; offreASupprimer = null; AOffreASupprimer = false; }
            await RechargerOffresAsync();
        }
    }
}
