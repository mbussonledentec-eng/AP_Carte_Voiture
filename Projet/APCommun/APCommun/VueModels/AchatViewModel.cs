using APCommun.Models;
using APCommun.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace APCommun.VueModels
{
    // Étapes : 0 liste des offres · 1 confirmation · 2 reçu · 3 erreur · 4 réservation confirmée
    public partial class AchatViewModel : ObservableObject, IQueryAttributable
    {
        private readonly IAuthentificationService authService;
        private readonly ICatalogueService catalogueService;
        private readonly ITransactionService transactionService;
        private readonly INavigationService navigation;
        private readonly IHorloge horloge;

        // Services fournis par l'injection de dépendances (MauiProgram)
        public AchatViewModel(IAuthentificationService authService, ICatalogueService catalogueService, ITransactionService transactionService, INavigationService navigation, IHorloge horloge)
        {
            this.authService = authService;
            this.catalogueService = catalogueService;
            this.transactionService = transactionService;
            this.navigation = navigation;
            this.horloge = horloge;
        }

        // RM006 : même clé d'idempotence tant que l'intention d'achat n'a pas reçu de réponse définitive.
        private string? cleAchat;
        private DateTime debutAchat;   // début de la tentative : sert à retrouver l'achat dans l'historique

        [ObservableProperty] private Carte carte = new();
        [ObservableProperty] private ObservableCollection<Offre> offres = new();
        [ObservableProperty] private Offre? offreChoisie;
        [ObservableProperty] private Recu? recu;
        [ObservableProperty] private Reservation? reservation;
        [ObservableProperty] private string erreurTitre = "";
        [ObservableProperty] private string erreurDetail = "";
        [ObservableProperty] private string soldeTexte = "";
        [ObservableProperty] private bool estOccupe;
        [ObservableProperty] private bool coursPerime;
        [ObservableProperty] private bool aucuneOffre;
        [ObservableProperty] private bool etapeListe = true;
        [ObservableProperty] private bool etapeConfirmation;
        [ObservableProperty] private bool etapeRecu;
        [ObservableProperty] private bool etapeErreur;
        [ObservableProperty] private bool etapeReservation;

        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.TryGetValue("Carte", out object? v) && v is Carte c)
            {
                Carte = c;
                _ = ChargerAsync();
            }
        }

        private void Aller(int etape)
        {
            EtapeListe = etape == 0;
            EtapeConfirmation = etape == 1;
            EtapeRecu = etape == 2;
            EtapeErreur = etape == 3;
            EtapeReservation = etape == 4;
        }

        private void MontrerErreur(Exception ex)
        {
            string titre = ex is ApiException a ? a.Titre : "Opération impossible";
            ErreurTitre = titre;
            string detail = ex.Message == titre ? "" : ex.Message;
            // Action de reprise du catalogue d'erreurs (ex. « Actualisez la liste des offres »).
            if (ex is ApiException api && !string.IsNullOrWhiteSpace(api.Reprise) && !detail.Contains(api.Reprise))
                detail = string.IsNullOrEmpty(detail) ? api.Reprise : detail + "\n" + api.Reprise;
            ErreurDetail = detail;
            Aller(3);
        }

        [RelayCommand]
        private async Task ChargerAsync()
        {
            try
            {
                EstOccupe = true;
                List<Offre> liste = await catalogueService.RecupererOffresAsync(Carte);
                Offres = new ObservableCollection<Offre>(liste);
                AucuneOffre = liste.Count == 0;
                await ActualiserSoldeAsync();
            }
            catch (Exception ex) { OffreChoisie = null; MontrerErreur(ex); }
            finally { EstOccupe = false; }
        }

        private async Task ActualiserSoldeAsync()
        {
            try
            {
                Moi moi = await authService.RecupererMoiAsync();
                SoldeTexte = moi.Solde is decimal s ? "Votre solde : " + Affichage.Prix(s, Carte.Devise) : "";
            }
            catch { SoldeTexte = ""; }
        }

        public string AvertissementCours => Textes.Achat_CoursPerime;

        public void Choisir(Offre offre)
        {
            if (OffreChoisie?.Id != offre.Id) cleAchat = null;   // nouvelle intention = nouvelle clé
            OffreChoisie = offre;
            CoursPerime = Carte.EstPerime;   // EF023 : prévenir si le cours de référence n'est plus à jour
            Aller(1);
        }

        [RelayCommand]
        private async Task RetourListeAsync()
        {
            OffreChoisie = null;
            Aller(0);
            await ChargerAsync();
        }

        [RelayCommand]
        private async Task ReessayerAsync()
        {
            if (OffreChoisie == null) { Aller(0); await ChargerAsync(); }
            else Aller(1);
        }

        [RelayCommand]
        private async Task ConfirmerAchatAsync()
        {
            if (OffreChoisie == null || EstOccupe) return;
            if (OffreChoisie.Expiree)
            {
                MontrerErreur(new ApiException(410, "Cette offre a expiré avant la confirmation."));
                return;
            }
            if (authService.Profil != null && authService.Profil.EstVendeur(OffreChoisie))
            {
                MontrerErreur(new ApiException(400, "Vous ne pouvez pas acheter votre propre offre."));
                return;
            }
            if (authService.Profil?.Solde is decimal solde && solde < OffreChoisie.Prix)
            {
                MontrerErreur(new ApiException(402,
                    "Il vous manque " + Affichage.Prix(OffreChoisie.Prix - solde, OffreChoisie.Devise) + " pour acheter cette offre."));
                return;
            }
            try
            {
                EstOccupe = true;
                // Nouvelle intention : on relit l'offre avant de payer (elle a pu être vendue ou changer de prix).
                // Nouvel essai après une réponse inconnue (clé gardée) : on renvoie la même demande sans relire.
                if (cleAchat == null && !await OffreToujoursValideAsync()) return;
                if (cleAchat == null) { cleAchat = Guid.NewGuid().ToString("N"); debutAchat = horloge.Maintenant; }
                Recu = await transactionService.AcheterAsync(OffreChoisie, Carte, cleAchat);
                cleAchat = null;   // succès : l'intention est terminée
                Aller(2);
                await ActualiserSoldeAsync();
            }
            catch (Exception ex)
            {
                // Section 7.3 : réponse inconnue → on interroge l'historique avant de proposer un nouvel essai.
                if (ex is ApiException { Statut: 0 or >= 500 } && await RecupererAchatDejaExecuteAsync()) return;

                // Réponse inconnue (réseau coupé, délai, 5xx) : on garde la clé pour rejouer SANS doublon.
                // Réponse définitive (4xx) : l'intention est close, la prochaine tentative aura une nouvelle clé.
                if (ex is ApiException { Statut: > 0 and < 500 }) cleAchat = null;
                if (ex is ApiException { Statut: 0 or >= 500 })
                    ex = new ApiException(((ApiException)ex).Statut,
                        "Le résultat de l'achat est inconnu. Vérifiez l'historique avant de recommencer : " +
                        "un nouvel essai ne créera pas de doublon.");
                MontrerErreur(ex);
            }
            finally { EstOccupe = false; }
        }

        /// <summary>
        /// Après une réponse inconnue, l'achat a-t-il quand même abouti ? Si oui, on affiche son reçu
        /// au lieu de proposer de payer une seconde fois (RM005, RM006, section 7.3).
        /// </summary>
        private async Task<bool> RecupererAchatDejaExecuteAsync()
        {
            if (OffreChoisie == null) return false;
            try
            {
                Recu? retrouve = await transactionService.VerifierAchatAsync(OffreChoisie, Carte, debutAchat);
                if (retrouve == null) return false;
                Recu = retrouve;
                cleAchat = null;
                Aller(2);
                await ActualiserSoldeAsync();
                return true;
            }
            catch { return false; }   // vérification impossible : on garde la clé et on propose de réessayer
        }

        /// <summary>
        /// Resynchronisation avant paiement : l'offre existe-t-elle encore, au même prix ?
        /// Évite d'acheter sur une information périmée (section 7.3).
        /// </summary>
        private async Task<bool> OffreToujoursValideAsync()
        {
            if (OffreChoisie == null) return false;
            try
            {
                List<Offre> fraiches = await catalogueService.RecupererOffresAsync(Carte);
                Offre? actuelle = fraiches.FirstOrDefault(o => o.Id == OffreChoisie.Id);
                Offres = new ObservableCollection<Offre>(fraiches);
                AucuneOffre = fraiches.Count == 0;

                if (actuelle == null)
                {
                    OffreChoisie = null;
                    MontrerErreur(new ApiException(409, Textes.Achat_OffreDisparue));
                    return false;
                }
                if (actuelle.Prix != OffreChoisie.Prix)
                {
                    string ancien = OffreChoisie.PrixAffiche;
                    OffreChoisie = actuelle;
                    MontrerErreur(new ApiException(409, string.Format(Textes.Achat_PrixChange, ancien, actuelle.PrixAffiche)));
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                MontrerErreur(ex);   // réseau coupé : on n'achète pas à l'aveugle
                return false;
            }
        }

        [RelayCommand]
        private async Task ReserverAsync()
        {
            if (OffreChoisie == null || EstOccupe) return;
            try
            {
                EstOccupe = true;
                Reservation = await transactionService.ReserverAsync(OffreChoisie);
                Aller(4);
            }
            catch (Exception ex) { MontrerErreur(ex); }
            finally { EstOccupe = false; }
        }

        [RelayCommand]
        private async Task TerminerAsync() => await navigation.RetourAsync();

        [RelayCommand]
        private async Task VoirReservationsAsync() => await navigation.AllerAsync("//ReservationsPage");
    }
}
