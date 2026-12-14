using APCommun.Models;
using APCommun.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace APCommun.VueModels
{
    public partial class OrdresViewModel : VueModeleCompte
    {
        private const string Achat = "Achat automatique";
        private const string Vente = "Vente automatique";
        private static readonly Color Rouge = Color.FromArgb("#F87171");
        private static readonly Color Vert = Color.FromArgb("#34D399");

        private readonly IAuthentificationService authService;
        private readonly ICatalogueService catalogueService;
        private readonly ITransactionService transactionService;
        private readonly IOrdreService ordreService;
        private readonly ITempsReel tempsReel;
        private readonly IHorloge horloge;
        private readonly IDialogueService dialogue;

        // Services fournis par l'injection de dépendances (MauiProgram)
        public OrdresViewModel(IAuthentificationService authService, ICatalogueService catalogueService, ITransactionService transactionService,
                               IOrdreService ordreService, ITempsReel tempsReel, IHorloge horloge, IDialogueService dialogue,
                               ISession session)
            : base(session)
        {
            this.dialogue = dialogue;
            this.authService = authService;
            this.catalogueService = catalogueService;
            this.transactionService = transactionService;
            this.ordreService = ordreService;
            this.tempsReel = tempsReel;
            this.horloge = horloge;
            DateExpiration = horloge.Aujourdhui.AddDays(7);
        }
        private OrdreAuto? ordreEnEdition;

        public IReadOnlyList<string> Types { get; } = new[] { Achat, Vente };

        [ObservableProperty] private ObservableCollection<OrdreAuto> ordres = new();
        [ObservableProperty] private ObservableCollection<Carte> cartesDisponibles = new();

        [ObservableProperty] private ObservableCollection<PositionPortefeuille> exemplaires = new();
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(AfficherChoixAchat))]
        [NotifyPropertyChangedFor(nameof(AfficherChoixVente))]
        private string? typeChoisi = Achat;
        [ObservableProperty] private Carte? carteChoisie;
        [ObservableProperty] private PositionPortefeuille? exemplaireChoisi;
        [ObservableProperty] private string infoEdition = "";
        [ObservableProperty] private string seuilTexte = "";
        [ObservableProperty] private string quantiteTexte = "1";   // EF040 : nombre de cartes visées par un ordre d'achat
        [ObservableProperty] private DateTime dateExpiration;   // initialisée dans le constructeur (horloge injectée)

        [ObservableProperty] private string aideSeuil = "L'ordre achète automatiquement quand le cours passe sous le seuil.";
        [ObservableProperty] private string titreFormulaire = "Nouvel ordre automatique";
        [ObservableProperty] private string boutonTexte = "Créer l'ordre";
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(AfficherChoixAchat))]
        [NotifyPropertyChangedFor(nameof(AfficherChoixVente))]
        [NotifyPropertyChangedFor(nameof(PeutChoisirType))]
        private bool enEdition;
        [ObservableProperty] private bool estOccupe;
        [ObservableProperty] private bool aucunOrdre;
        [ObservableProperty] [NotifyPropertyChangedFor(nameof(AMessage))] private string message = "";
        [ObservableProperty] private Color couleurMessage = Vert;

        public bool AMessage => !string.IsNullOrEmpty(Message);
        public bool PeutChoisirType => !EnEdition;
        public bool AfficherChoixAchat => !EnEdition && TypeChoisi != Vente;
        public bool AfficherChoixVente => !EnEdition && TypeChoisi == Vente;

        partial void OnTypeChoisiChanged(string? value) =>
            AideSeuil = value == Vente
                ? "L'ordre vend automatiquement quand le cours atteint ou dépasse le seuil."
                : "L'ordre achète automatiquement quand le cours passe sous le seuil.";

        private void Info(string t) { CouleurMessage = Vert; Message = t; }
        private void Erreur(Exception ex)
        {
            if (ex is OperationCanceledException) return;   // réponse de l'ancien compte (DA-29) : rien à afficher
            CouleurMessage = Rouge;
            Message = ex is ApiException a ? (a.Message != a.Titre ? $"{a.Titre} — {a.Message}" : a.Titre) : ex.Message;
        }

        [RelayCommand]
        private async Task ChargerAsync()
        {
            if (EstOccupe) return;
            try
            {
                EstOccupe = true;
                Message = "";

                if (catalogueService.CartesConnues.Count == 0)
                {
                    try { await authService.AssurerAuthentificationAsync(); await catalogueService.RecupererCartesAsync(); }
                    catch (OperationCanceledException) { return; }   // compte changé pendant le chargement
                    catch (Exception ex) { Erreur(ex); }
                }
                CartesDisponibles = new ObservableCollection<Carte>(
                    catalogueService.CartesConnues.Values.OrderBy(c => c.NomComplet, StringComparer.Create(Affichage.Fr, true)));

                try
                {
                    var pos = await transactionService.RecupererPortefeuilleAsync();
                    Exemplaires = new ObservableCollection<PositionPortefeuille>(pos);
                    CartesDisponibles = new ObservableCollection<Carte>(
                        catalogueService.CartesConnues.Values.OrderBy(c => c.NomComplet, StringComparer.Create(Affichage.Fr, true)));
                }
                catch (OperationCanceledException) { return; }
                catch (Exception ex) { Erreur(ex); }

                await RechargerOrdresAsync();
            }
            finally { EstOccupe = false; }
        }

        private async Task RechargerOrdresAsync()
        {
            try
            {
                var liste = await ordreService.RecupererOrdresAsync();
                Ordres = new ObservableCollection<OrdreAuto>(liste);
                AucunOrdre = liste.Count == 0;
            }
            catch (Exception ex) { Erreur(ex); }
        }

        [RelayCommand]
        private async Task EnregistrerAsync()
        {
            if (EstOccupe) return;
            if (!Affichage.TryPrix(SeuilTexte, out decimal seuil))
            { Erreur(new Exception("Saisissez un seuil de déclenchement supérieur à 0.")); return; }
            if (DateExpiration.Date < horloge.Aujourdhui)
            { Erreur(new Exception("La date d'expiration doit être aujourd'hui ou plus tard.")); return; }

            bool achat = TypeChoisi != Vente;

            // EF040 : la quantité d'un ordre d'achat est un entier de 1 à 99 (une vente porte sur un seul exemplaire).
            int quantite = 1;
            if (achat && !EnEdition && (!int.TryParse(QuantiteTexte?.Trim(), out quantite) || quantite < 1 || quantite > 99))
            { Erreur(new Exception("La quantité doit être un nombre entier entre 1 et 99.")); return; }

            if (!EnEdition)
            {
                if (achat && CarteChoisie == null) { Erreur(new Exception("Choisissez la carte à acheter.")); return; }
                if (!achat && ExemplaireChoisi == null) { Erreur(new Exception("Choisissez l'exemplaire à vendre.")); return; }
            }
            try
            {
                EstOccupe = true;
                if (EnEdition && ordreEnEdition != null)
                {
                    await ordreService.ModifierOrdreAsync(ordreEnEdition, seuil, DateExpiration);
                    Info("Ordre modifié.");
                }
                else
                {
                    // Lecture sans « ! » : si rien n'est choisi, on le dit au lieu de planter.
                    PositionPortefeuille? exemplaire = achat ? null : ExemplaireChoisi;
                    Carte? carte = achat ? CarteChoisie : exemplaire?.Carte;
                    if (carte == null) { Erreur(new Exception("Choisissez la carte de l'ordre.")); return; }
                    await ordreService.CreerOrdreAsync(carte, exemplaire, achat, seuil, DateExpiration, quantite);
                    Info("Ordre créé.");
                }
                ReinitialiserFormulaire();
            }
            catch (Exception ex) { Erreur(ex); return; }
            finally { EstOccupe = false; }

            await RechargerOrdresAsync();
        }

        /// <summary>DA-29 : déconnexion → ordres, exemplaires et formulaire du compte précédent effacés.</summary>
        protected override void ViderDonnees()
        {
            ReinitialiserFormulaire();
            Ordres = new ObservableCollection<OrdreAuto>();
            Exemplaires = new ObservableCollection<PositionPortefeuille>();
            CartesDisponibles = new ObservableCollection<Carte>();
            AucunOrdre = false;
            Message = "";
            EstOccupe = false;
        }

        private void ReinitialiserFormulaire()
        {
            ordreEnEdition = null;
            EnEdition = false;
            SeuilTexte = "";
            QuantiteTexte = "1";
            CarteChoisie = null;
            ExemplaireChoisi = null;
            InfoEdition = "";
            DateExpiration = horloge.Aujourdhui.AddDays(7);
            TitreFormulaire = "Nouvel ordre automatique";
            BoutonTexte = "Créer l'ordre";
        }

        [RelayCommand]
        private void AnnulerEdition() => ReinitialiserFormulaire();

        public void Modifier(OrdreAuto ordre)
        {
            ordreEnEdition = ordre;
            EnEdition = true;
            TypeChoisi = ordre.EstAchat ? Achat : Vente;
            InfoEdition = $"{ordre.TypeLibelle} · {ordre.NomCarte} (seuil et expiration modifiables)";
            SeuilTexte = ordre.Seuil.ToString("0.##", Affichage.Fr);
            DateExpiration = ordre.ExpireLe?.Date >= horloge.Aujourdhui ? ordre.ExpireLe.Value.Date : horloge.Aujourdhui.AddDays(7);
            TitreFormulaire = "Modifier l'ordre";
            BoutonTexte = "Enregistrer les modifications";
            Message = "";
        }

        // ───── Temps réel : un ordre exécuté côté serveur apparaît tout de suite (EF044, REC09)
        private bool actif;

        public void Activer()
        {
            if (actif) return;
            actif = true;
            tempsReel.OrdreExecuteRecu += OnOrdresModifies;
            tempsReel.Resynchronisation += OnOrdresModifies;
        }

        public void Desactiver()
        {
            if (!actif) return;
            actif = false;
            tempsReel.OrdreExecuteRecu -= OnOrdresModifies;
            tempsReel.Resynchronisation -= OnOrdresModifies;
        }

        private async void OnOrdresModifies(object? sender, object e)
        {
            if (!EstOccupe) await RechargerOrdresAsync();
        }

        public async Task AnnulerOrdreAsync(OrdreAuto ordre)
        {
            // UX006 : récapitulatif avant d'annuler un ordre
            if (!await dialogue.ConfirmerAsync(Textes.Confirmation_Titre,
                    string.Format(Textes.Ordre_RecapAnnulation, ordre.TypeLibelle, ordre.NomCarte, ordre.Condition),
                    Textes.Bouton_Confirmer, Textes.Bouton_Annuler))
                return;
            try
            {
                EstOccupe = true;
                await ordreService.AnnulerOrdreAsync(ordre);
                Info("Ordre annulé.");
            }
            catch (Exception ex)
            {
                // REC10 / EF043 : l'ordre a pu être exécuté entre-temps. On relit l'état réel
                // et on n'annonce pas une annulation réussie.
                Erreur(ex is ApiException { Statut: 409 }
                    ? new Exception("Cet ordre n'est plus annulable : il vient sans doute d'être exécuté. État actualisé ci-dessous.")
                    : ex);
            }
            finally { EstOccupe = false; }
            await RechargerOrdresAsync();
        }
    }
}
