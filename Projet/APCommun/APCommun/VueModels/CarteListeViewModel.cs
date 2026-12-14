using APCommun.Models;
using APCommun.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Globalization;

namespace APCommun.VueModels
{
    public partial class CarteListeViewModel : VueModeleCompte
    {
        private const string ToutesMarques = "Toutes les marques";
        private const string TousModeles = "Tous les modèles";
        private const string ToutesRaretes = "Toutes les raretés";
        private const int TaillePageApi = 20;   // taille des pages demandées à l'API
        private const int TailleLot = 20;       // nombre de cartes ajoutées à l'écran à chaque défilement

        private static readonly string[] OptionsTri =
        {
            "Cours : décroissant", "Cours : croissant",
            "Rareté : rare d'abord", "Rareté : commune d'abord",
            "Nom : A → Z", "Nom : Z → A"
        };
        public IReadOnlyList<string> Tris => OptionsTri;

        private readonly IAuthentificationService authService;
        private readonly ICatalogueService catalogueService;
        private readonly ITempsReel tempsReel;
        private readonly ICacheCatalogue cacheCatalogue;

        // Services fournis par l'injection de dépendances (MauiProgram)
        public CarteListeViewModel(IAuthentificationService authService, ICatalogueService catalogueService, ITempsReel tempsReel,
                                   ICacheCatalogue cacheCatalogue, ISession session)
            : base(session)
        {
            this.authService = authService;
            this.catalogueService = catalogueService;
            this.tempsReel = tempsReel;
            this.cacheCatalogue = cacheCatalogue;
        }
        private readonly List<Carte> toutes = new();
        private List<Carte> filtrees = new();
        private bool miseAJourOptions;

        [ObservableProperty] private ObservableCollection<Carte> cartes = new();
        [ObservableProperty] private ObservableCollection<string> marques = new() { ToutesMarques };
        [ObservableProperty] private ObservableCollection<string> modeles = new() { TousModeles };
        [ObservableProperty] private ObservableCollection<string> raretes = new() { ToutesRaretes };

        [ObservableProperty] private string? marqueSelectionnee = ToutesMarques;
        [ObservableProperty] private string? modeleSelectionne = TousModeles;
        [ObservableProperty] private string? rareteSelectionnee = ToutesRaretes;
        [ObservableProperty] private string? triSelectionne = OptionsTri[0];
        [ObservableProperty] private string recherche = "";

        [ObservableProperty] [NotifyPropertyChangedFor(nameof(AMessage))] private string message = "";
        [ObservableProperty] private string resume = "";
        [ObservableProperty] private bool estOccupe;

        public bool AMessage => !string.IsNullOrEmpty(Message);
        public int NombreTotal => toutes.Count;

        // ───────────── Temps réel (EF021 : cours à jour sans rechargement) ─────────────
        private bool actif;
        private CancellationTokenSource? arretFraicheur;

        /// <summary>Appelé quand la page s'affiche.</summary>
        public void Activer()
        {
            if (actif) return;   // pas de double abonnement
            actif = true;
            tempsReel.CoursMisAJour += OnCoursMisAJour;
            tempsReel.Resynchronisation += OnResynchronisation;

            arretFraicheur = new CancellationTokenSource();
            _ = SurveillerFraicheurAsync(arretFraicheur.Token);
        }

        // EF023 : un cours vieillit même sans nouvel événement → badge « périmé » réévalué toutes les 10 s.
        // La boucle reprend sur le thread d'interface (la page l'a démarrée depuis OnAppearing).
        private async Task SurveillerFraicheurAsync(CancellationToken jeton)
        {
            try
            {
                using PeriodicTimer minuteur = new(TimeSpan.FromSeconds(10));
                while (await minuteur.WaitForNextTickAsync(jeton))
                    foreach (Carte c in toutes) c.ReevaluerFraicheur();
            }
            catch (OperationCanceledException) { /* page quittée */ }
        }

        /// <summary>Appelé quand la page disparaît (ENF010).</summary>
        public void Desactiver()
        {
            if (!actif) return;
            actif = false;
            tempsReel.CoursMisAJour -= OnCoursMisAJour;
            tempsReel.Resynchronisation -= OnResynchronisation;

            arretFraicheur?.Cancel();
            arretFraicheur = null;

            chargement?.Cancel();   // ENF010 : plus de requête pour un écran quitté
        }

        private void OnCoursMisAJour(object? sender, CoursRecu cours)
        {
            Carte? carte = toutes.FirstOrDefault(c => c.Id == cours.CarteId);
            if (carte == null) return;
            // Événement plus ancien que la valeur affichée : ignoré
            if (carte.Cours != null && cours.Version > 0 && cours.Version < carte.Cours.Version) return;
            carte.Cours = cours.VersCours();   // la carte prévient l'affichage (ObservableObject)
        }

        // Après une reconnexion : on relit les cours par REST sans vider la liste (section 7.2)
        private async void OnResynchronisation(object? sender, EventArgs e)
        {
            if (EstOccupe || toutes.Count == 0) return;
            try
            {
                List<Carte> fraiches = await catalogueService.RecupererCartesAsync();
                foreach (Carte f in fraiches)
                {
                    Carte? existante = toutes.FirstOrDefault(c => c.Id == f.Id);
                    if (existante != null && f.Cours != null) existante.Cours = f.Cours;
                }
            }
            catch { /* la liste garde ses valeurs ; le bandeau signale la coupure */ }
        }

        // ───────────── Réactions aux filtres ─────────────
        partial void OnRechercheChanged(string value) => Appliquer();
        partial void OnTriSelectionneChanged(string? value) { if (!miseAJourOptions) Appliquer(); }
        partial void OnRareteSelectionneeChanged(string? value) { if (!miseAJourOptions) Appliquer(); }
        partial void OnModeleSelectionneChanged(string? value) { if (!miseAJourOptions) Appliquer(); }
        partial void OnMarqueSelectionneeChanged(string? value)
        {
            if (miseAJourOptions) return;
            ReconstruireModeles();
            Appliquer();
        }

        // ───────────── Chargement progressif depuis l'API ─────────────
        private CancellationTokenSource? chargement;
        private int pageSuivante = 1;
        private int totalPagesConnu = 1;
        private bool chargementIncomplet;

        /// <summary>Vrai si le chargement s'est arrêté en cours de route : la page le reprend à son retour.</summary>
        public bool ChargementIncomplet => chargementIncomplet;

        private string Compte => authService.Profil?.Id ?? authService.Profil?.Username ?? "anonyme";

        private static string MessageErreur(Exception ex) =>
            ex is ApiException a && !string.IsNullOrWhiteSpace(a.Reprise) && !a.Message.Contains(a.Reprise)
                ? a.Message + " " + a.Reprise
                : ex.Message;

        [RelayCommand]
        private async Task ChargerCartesAsync()
        {
            if (EstOccupe) return;
            chargement?.Cancel();
            chargement = new CancellationTokenSource();
            CancellationToken annulation = chargement.Token;   // annulé quand l'écran est quitté (section 7.1)
            try
            {
                EstOccupe = true;
                Message = "";

                if (!await authService.AssurerAuthentificationAsync())
                {
                    Message = "Connexion à l'API impossible.";
                    return;
                }

                // EF014 : après une erreur au milieu du chargement, on reprend à la page interrompue (aucun doublon).
                if (!chargementIncomplet)
                {
                    toutes.Clear();
                    pageSuivante = 1;
                    totalPagesConnu = 1;
                }
                chargementIncomplet = true;

                while (pageSuivante <= totalPagesConnu)
                {
                    var (items, total) = await catalogueService.RecupererPageCartesAsync(pageSuivante, TaillePageApi, annulation);
                    toutes.AddRange(items);
                    totalPagesConnu = total;

                    // La première page s'affiche tout de suite, le reste arrive en arrière-plan.
                    if (pageSuivante == 1) { MettreAJourOptions(); Appliquer(); }
                    else MajResume();
                    pageSuivante++;
                }
                chargementIncomplet = false;

                MettreAJourOptions();
                if (totalPagesConnu > 1) Appliquer();
                if (toutes.Count == 0) Message = "Aucune carte trouvée.";
                else await cacheCatalogue.SauvegarderAsync(Compte, toutes);   // lecture hors ligne ultérieure
            }
            catch (OperationCanceledException)
            {
                // Écran quitté ou chargement remplacé : rien à afficher, le chargement reprendra au retour.
            }
            catch (Exception ex)
            {
                Message = MessageErreur(ex);
                if (toutes.Count > 0)
                {
                    MettreAJourOptions();
                    Appliquer();
                    if (chargementIncomplet) Message += " " + Textes.Catalogue_Reprise;
                }
                else await AfficherCacheHorsLigneAsync();
            }
            finally
            {
                EstOccupe = false;
                MajResume();
            }
        }

        /// <summary>
        /// DA-29 : déconnexion → la liste et le cache affiché du compte précédent disparaissent.
        /// Sinon, hors ligne, le compte suivant reprendrait la liste déjà chargée au lieu de son propre cache.
        /// </summary>
        protected override void ViderDonnees()
        {
            chargement?.Cancel();
            toutes.Clear();
            filtrees = new List<Carte>();
            Cartes = new ObservableCollection<Carte>();
            pageSuivante = 1;
            totalPagesConnu = 1;
            chargementIncomplet = false;
            Reinitialiser();
            MettreAJourOptions();
            Message = "";
            EstOccupe = false;
            MajResume();
        }

        // UX002 : réseau coupé et aucune carte à l'écran → on montre la dernière liste enregistrée, clairement signalée.
        private async Task AfficherCacheHorsLigneAsync()
        {
            List<Carte>? memorisees = await cacheCatalogue.ChargerAsync(Compte);
            if (memorisees == null || memorisees.Count == 0) return;

            toutes.Clear();
            toutes.AddRange(memorisees);
            chargementIncomplet = false;   // un rechargement complet repartira de zéro
            MettreAJourOptions();
            Appliquer();
            Message = Textes.Catalogue_HorsLigneCache;
        }

        // Affiche le lot suivant quand on approche du bas de la liste.
        [RelayCommand]
        private void ChargerPlus()
        {
            if (Cartes.Count >= filtrees.Count) return;
            foreach (Carte c in filtrees.Skip(Cartes.Count).Take(TailleLot))
                Cartes.Add(c);
        }

        [RelayCommand]
        private void Reinitialiser()
        {
            // EF012 : tous les filtres reviennent à leur valeur par défaut (le tri est conservé).
            miseAJourOptions = true;
            try
            {
                Recherche = "";
                MarqueSelectionnee = ToutesMarques;
                RareteSelectionnee = ToutesRaretes;
                ReconstruireModeles();
                ModeleSelectionne = TousModeles;
            }
            finally { miseAJourOptions = false; }
            Appliquer();
        }

        // ───────────── Filtres, tri, recherche ─────────────
        private static bool EstTous(string? valeur, string defaut) =>
            string.IsNullOrEmpty(valeur) || valeur == defaut;

        private void Appliquer()
        {
            IEnumerable<Carte> q = toutes;

            string texte = (Recherche ?? "").Trim();
            if (texte.Length > 0)
            {
                q = q.Where(c => Contient(c.Marque, texte) || Contient(c.Modele, texte) ||
                                 Contient(c.Variant, texte) || Contient(c.LibelleRarete, texte) ||
                                 c.Annee.ToString().Contains(texte));
            }
            if (!EstTous(MarqueSelectionnee, ToutesMarques))
                q = q.Where(c => string.Equals(c.Marque, MarqueSelectionnee, StringComparison.OrdinalIgnoreCase));
            if (!EstTous(ModeleSelectionne, TousModeles))
                q = q.Where(c => string.Equals(c.Modele, ModeleSelectionne, StringComparison.OrdinalIgnoreCase));
            if (!EstTous(RareteSelectionnee, ToutesRaretes))
                q = q.Where(c => c.LibelleRarete == RareteSelectionnee);

            StringComparer alpha = StringComparer.Create(Affichage.Fr, true);
            q = Array.IndexOf(OptionsTri, TriSelectionne) switch
            {
                1 => q.OrderBy(c => c.Prix),
                2 => q.OrderByDescending(c => c.OrdreRarete).ThenByDescending(c => c.Prix),
                3 => q.OrderBy(c => c.OrdreRarete).ThenBy(c => c.Prix),
                4 => q.OrderBy(c => c.NomComplet, alpha),
                5 => q.OrderByDescending(c => c.NomComplet, alpha),
                _ => q.OrderByDescending(c => c.Prix)
            };

            filtrees = q.ToList();
            Cartes = new ObservableCollection<Carte>(filtrees.Take(TailleLot));
            MajResume();
        }

        private static bool Contient(string? champ, string texte) =>
            champ != null &&
            Affichage.Fr.CompareInfo.IndexOf(champ, texte,
                CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

        private void MajResume()
        {
            string s = filtrees.Count + (filtrees.Count > 1 ? " cartes" : " carte");
            if (filtrees.Count != toutes.Count) s += " sur " + toutes.Count;
            if (EstOccupe) s += " · chargement…";
            Resume = s;
        }

        // ───────────── Listes des pickers ─────────────
        private void MettreAJourOptions()
        {
            miseAJourOptions = true;
            try
            {
                string? marque = MarqueSelectionnee, rarete = RareteSelectionnee;

                Synchroniser(Marques, ToutesMarques,
                    toutes.Select(c => c.Marque).Where(m => !string.IsNullOrWhiteSpace(m)));
                Synchroniser(Raretes, ToutesRaretes,
                    toutes.OrderBy(c => c.OrdreRarete).Select(c => c.LibelleRarete).Where(r => r != "—"), false);

                MarqueSelectionnee = Marques.Contains(marque ?? "") ? marque : ToutesMarques;
                RareteSelectionnee = Raretes.Contains(rarete ?? "") ? rarete : ToutesRaretes;
                ReconstruireModeles();
            }
            finally { miseAJourOptions = false; }
        }

        private void ReconstruireModeles()
        {
            bool avant = miseAJourOptions;
            miseAJourOptions = true;
            try
            {
                IEnumerable<Carte> source = EstTous(MarqueSelectionnee, ToutesMarques)
                    ? toutes
                    : toutes.Where(c => string.Equals(c.Marque, MarqueSelectionnee, StringComparison.OrdinalIgnoreCase));

                string? courant = ModeleSelectionne;
                Synchroniser(Modeles, TousModeles, source.Select(c => c.Modele).Where(m => !string.IsNullOrWhiteSpace(m)));
                ModeleSelectionne = Modeles.Contains(courant ?? "") ? courant : TousModeles;
            }
            finally { miseAJourOptions = avant; }
        }

        private static void Synchroniser(ObservableCollection<string> cible, string premier,
            IEnumerable<string> valeurs, bool trier = true)
        {
            List<string> voulu = new() { premier };
            IEnumerable<string> uniques = valeurs.Distinct(StringComparer.OrdinalIgnoreCase);
            voulu.AddRange(trier ? uniques.OrderBy(v => v, StringComparer.Create(Affichage.Fr, true)) : uniques);
            if (cible.SequenceEqual(voulu)) return;
            cible.Clear();
            foreach (string v in voulu) cible.Add(v);
        }
    }
}
