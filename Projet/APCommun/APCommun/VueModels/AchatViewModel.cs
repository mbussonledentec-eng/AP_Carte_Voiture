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

        // Services fournis par l'injection de dépendances (MauiProgram)
        public AchatViewModel(IAuthentificationService authService, ICatalogueService catalogueService, ITransactionService transactionService, INavigationService navigation)
        {
            this.authService = authService;
            this.catalogueService = catalogueService;
            this.transactionService = transactionService;
            this.navigation = navigation;
        }

        // RM006 : même clé d'idempotence tant que l'intention d'achat n'a pas reçu de réponse définitive.
        private string? cleAchat;

        // Vrai dès qu'une demande de cette intention est restée sans réponse : un refus reçu ensuite
        // ne prouve pas que l'achat a échoué (la première demande a pu aboutir).
        private bool demandeSansReponse;

        /// <summary>
        /// DA-27 : attente avant de renvoyer automatiquement la même demande d'achat quand la réponse
        /// est perdue. Réglable par les tests (InternalsVisibleTo) pour ne pas les ralentir.
        /// </summary>
        internal TimeSpan DelaiRejeu { get; set; } = TimeSpan.FromSeconds(1);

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
            if (ex is OperationCanceledException) return;   // compte changé (DA-29) : la page va être fermée
            string titre = ex is ApiException a ? a.Titre : "Opération impossible";
            ErreurTitre = titre;
            string detail = ex.Message == titre ? "" : ex.Message;
            // Action de reprise du catalogue d'erreurs (ex. « Actualisez la liste des offres »).
            if (ex is ApiException api && !string.IsNullOrWhiteSpace(api.Reprise) && !detail.Contains(api.Reprise))
                detail = string.IsNullOrEmpty(detail) ? api.Reprise : detail + "\n" + api.Reprise;
            ErreurDetail = detail;
            Aller(3);
        }

        private void MontrerErreur(string titre, string detail)
        {
            ErreurTitre = titre;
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
                if (cleAchat == null)
                {
                    if (!await OffreToujoursValideAsync()) return;
                    cleAchat = Guid.NewGuid().ToString("N");
                    demandeSansReponse = false;
                }
                Recu = await AcheterAvecRejeuAsync(OffreChoisie, cleAchat);
                cleAchat = null;   // succès : l'intention est terminée
                Aller(2);
                await ActualiserSoldeAsync();
            }
            catch (Exception ex)
            {
                if (EstReponseInconnue(ex))
                {
                    // Toujours pas de réponse après le rejeu : on garde la clé. « Réessayer » renverra
                    // exactement la même demande, que le serveur ne peut pas exécuter deux fois (RM006).
                    MontrerErreur(Textes.Achat_NonConfirme, Textes.Achat_ResultatInconnu);
                    return;
                }

                // Réponse définitive (4xx) : l'intention est close, la prochaine tentative aura une nouvelle clé.
                cleAchat = null;
                // Refus reçu APRÈS une demande restée sans réponse : la première a pu aboutir.
                // On ne devine pas en cherchant dans l'historique (risque de confusion entre deux offres
                // semblables) : on le dit clairement (DA-27).
                if (demandeSansReponse && ex is ApiException { Statut: 404 or 409 or 410 } refus)
                    MontrerErreur(refus.Titre, Textes.Achat_PeutEtreDejaAchete);
                else
                    MontrerErreur(ex);
            }
            finally { EstOccupe = false; }
        }

        /// <summary>
        /// DA-27 / RM006 : envoie l'achat. Si la réponse est perdue (réseau coupé, délai dépassé, 5xx, statut
        /// « en attente »), renvoie UNE fois la même demande avec la MÊME clé d'idempotence : le serveur
        /// renvoie alors le résultat de la première demande, donc le reçu exact de CETTE offre.
        /// </summary>
        private async Task<Recu> AcheterAvecRejeuAsync(Offre offre, string cle)
        {
            try
            {
                return await transactionService.AcheterAsync(offre, Carte, cle);
            }
            catch (Exception ex) when (EstReponseInconnue(ex))
            {
                demandeSansReponse = true;   // la première demande est peut-être arrivée au serveur
                await Task.Delay(DelaiRejeu);
                return await transactionService.AcheterAsync(offre, Carte, cle);
            }
        }

        /// <summary>Réponse inconnue : on ne sait pas si le serveur a exécuté la demande (section 7.3).</summary>
        private static bool EstReponseInconnue(Exception ex) =>
            ex is ApiException { Statut: 0 or >= 500 };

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
