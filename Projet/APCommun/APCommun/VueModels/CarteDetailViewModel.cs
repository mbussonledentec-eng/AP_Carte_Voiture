using APCommun.Models;
using APCommun.Services;
using APCommun.Vues;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace APCommun.VueModels
{
    public partial class CarteDetailViewModel : ObservableObject, IQueryAttributable
    {
        private static readonly Color Vert = Color.FromArgb("#34D399");
        private static readonly Color Rouge = Color.FromArgb("#F87171");
        private static readonly Color Orange = Color.FromArgb("#FBBF24");
        private static readonly Color Gris = Color.FromArgb("#8B93B8");

        // EF021 : le cours est relu toutes les 10 s tant que la fiche est affichée.
        private const int IntervalleSecondes = 10;
        // EF023 : au-delà de 60 s sans cours récent, la valeur affichée est signalée comme périmée.
        private static readonly int DelaiPeremptionSecondes = (int)ConfigurationApi.DelaiPeremption.TotalSeconds;
        // EF024 : les offres sont resynchronisées un tour sur trois (toutes les 30 s).
        private const int ToursEntreOffres = 3;

        private readonly ICatalogueService catalogueService;
        private readonly ITempsReel tempsReel;
        private readonly INavigationService navigation;
        private readonly IHorloge horloge;

        private CancellationTokenSource? actualisation;
        private readonly CancellationTokenSource detail = new();   // annulé quand la fiche est quittée (section 7.1)
        private DateTime derniereReussite = DateTime.MinValue;   // dernière réponse reçue du serveur
        private DateTimeOffset? horodatageCours;                  // heure du cours donnée par le serveur

        [ObservableProperty] private Carte carte = new();
        [ObservableProperty] private string prixTexte = "";
        [ObservableProperty] private string variationTexte = "Variation indisponible";
        [ObservableProperty] private Color variationCouleur = Gris;
        [ObservableProperty] private Color variationFond = Gris.WithAlpha(0.15f);
        [ObservableProperty] private string miseAJourTexte = "";
        [ObservableProperty] private ObservableCollection<Offre> offres = new();
        [ObservableProperty] private List<PointCours> historique = new();

        // EF022 : historique complet reçu de l'API, puis points de la période choisie (propriété Historique)
        private List<PointCours> historiqueComplet = new();
        public IReadOnlyList<PeriodeCours> Periodes => PeriodeCours.Toutes;
        [ObservableProperty] private PeriodeCours? periodeChoisie = PeriodeCours.ParDefaut;
        [ObservableProperty] private string bornesGraphique = "";
        [ObservableProperty] private string messageGraphique = "";
        [ObservableProperty] private bool estOccupe;
        [ObservableProperty] private bool aucuneOffre;
        [ObservableProperty] private bool graphiqueVide;

        // Fraîcheur du cours (EF023) : texte + icône + couleur, pas la couleur seule (UX003)
        [ObservableProperty] private bool estPerime;
        [ObservableProperty] private string etatCoursTexte = "";
        [ObservableProperty] private Color etatCoursCouleur = Gris;

        // Services fournis par l'injection de dépendances (MauiProgram)
        public CarteDetailViewModel(ICatalogueService catalogueService, ITempsReel tempsReel, INavigationService navigation, IHorloge horloge)
        {
            this.catalogueService = catalogueService;
            this.tempsReel = tempsReel;
            this.navigation = navigation;
            this.horloge = horloge;
        }

        [RelayCommand]
        private async Task AcheterAsync() =>
            await navigation.AllerAsync(nameof(AchatPage), new Dictionary<string, object> { { "Carte", Carte } });

        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.TryGetValue("Carte", out object? valeur) && valeur is Carte c)
            {
                Carte = c;
                PrixTexte = c.PrixAffiche;
                _ = ChargerDetailAsync();
            }
        }

        partial void OnPeriodeChoisieChanged(PeriodeCours? value) => AppliquerPeriode();

        /// <summary>
        /// EF022 : garde les points de la période choisie (comptée depuis le point le plus récent, voir PeriodeCours)
        /// et prépare les textes autour du graphique : bornes, nombre de points, unité, mini et maxi.
        /// </summary>
        private void AppliquerPeriode()
        {
            PeriodeCours periode = PeriodeChoisie ?? PeriodeCours.ParDefaut;
            List<PointCours> points = periode.Filtrer(historiqueComplet);

            Historique = points;   // la page redessine la courbe
            GraphiqueVide = points.Count < 2;

            if (historiqueComplet.Count < 2) MessageGraphique = Textes.Graphique_Indisponible;
            else if (GraphiqueVide) MessageGraphique = Textes.Graphique_PasAssezDePoints;
            else MessageGraphique = "";

            string unite = string.IsNullOrEmpty(Carte.Devise) ? "CRD" : Carte.Devise;
            BornesGraphique = GraphiqueVide ? "" :
                string.Format(Textes.Graphique_Bornes,
                    points[0].Date.ToString("g", Affichage.Fr), points[^1].Date.ToString("g", Affichage.Fr), points.Count, unite)
                + $" · min {Affichage.Prix(points.Min(p => p.Prix), Carte.Devise)} · max {Affichage.Prix(points.Max(p => p.Prix), Carte.Devise)}";
        }

        private async Task ChargerDetailAsync()
        {
            try
            {
                EstOccupe = true;
                DetailCarte d = await catalogueService.RecupererDetailAsync(Carte, detail.Token);

                if (d.PrixActuel is decimal p) PrixTexte = Affichage.Prix(p, Carte.Devise);

                Offres = new ObservableCollection<Offre>(d.Offres);
                AucuneOffre = d.Offres.Count == 0;

                historiqueComplet = d.Historique;
                AppliquerPeriode();

                MiseAJourTexte = d.MiseAJour is DateTime t
                    ? string.Format(Textes.Cours_MisAJour, t.ToString("G", Affichage.Fr))   // ENF009 : format local
                    : Textes.Cours_HeureIndisponible;

                if (d.Variation is decimal v) AfficherVariation(v);
            }
            catch (OperationCanceledException) { return; }   // fiche quittée : plus rien à afficher
            catch (Exception ex)
            {
                MiseAJourTexte = ex.Message;
            }
            finally
            {
                EstOccupe = false;
            }

            // Premier relevé du cours seul : il donne l'horodatage serveur pour l'indicateur.
            await ActualiserCoursAsync(rechargerOffres: false);
        }

        // ───────────── Actualisation automatique (EF021, EF023, EF024) ─────────────

        /// <summary>Appelé quand la fiche s'affiche : abonnement temps réel + vérification régulière.</summary>
        public void DemarrerActualisation()
        {
            ArreterBoucle();   // pas d'annulation du chargement initial de la fiche, qui peut être en cours

            // Section 13.1 : un seul abonnement à la fois (pas de doublon ni de fuite mémoire)
            tempsReel.CoursMisAJour += OnCoursMisAJour;
            tempsReel.OffreMiseAJour += OnOffreMiseAJour;
            tempsReel.EtatChange += OnEtatTempsReel;
            tempsReel.Resynchronisation += OnResynchronisation;

            actualisation = new CancellationTokenSource();
            _ = BoucleActualisationAsync(actualisation.Token);
        }

        /// <summary>Appelé quand on quitte la fiche : plus aucun abonnement ni requête (ENF010).</summary>
        public void ArreterActualisation()
        {
            ArreterBoucle();
            detail.Cancel();   // le chargement initial de la fiche s'arrête aussi (section 7.1)
        }

        private void ArreterBoucle()
        {
            tempsReel.CoursMisAJour -= OnCoursMisAJour;
            tempsReel.OffreMiseAJour -= OnOffreMiseAJour;
            tempsReel.EtatChange -= OnEtatTempsReel;
            tempsReel.Resynchronisation -= OnResynchronisation;

            actualisation?.Cancel();
            actualisation = null;
        }

        // ── Événements temps réel (déjà sur le thread d'interface) ──

        // quote.updated : le cours change sans rechargement manuel (EF021, REC03)
        private void OnCoursMisAJour(object? sender, CoursRecu cours)
        {
            if (cours.CarteId != Carte.Id) return;
            AppliquerCours(cours.VersCours());
            derniereReussite = horloge.Maintenant;
            MettreAJourFraicheur();
        }

        // offer.updated : une offre vendue, réservée ou retirée est resynchronisée (EF024)
        private async void OnOffreMiseAJour(object? sender, OffreModifiee offre)
        {
            if (offre.CarteId != Guid.Empty && offre.CarteId != Carte.Id) return;
            await RechargerOffresAsync();
        }

        // Flux coupé : on affiche tout de suite la valeur comme périmée (EF023, REC04)
        private void OnEtatTempsReel(object? sender, EtatTempsReel etat) => MettreAJourFraicheur();

        // Après une reconnexion : on relit l'état de référence par REST (section 7.2)
        private async void OnResynchronisation(object? sender, EventArgs e) =>
            await ActualiserCoursAsync(rechargerOffres: true);

        private async Task BoucleActualisationAsync(CancellationToken jeton)
        {
            int tour = 0;
            try
            {
                while (!jeton.IsCancellationRequested)
                {
                    await Task.Delay(TimeSpan.FromSeconds(IntervalleSecondes), jeton);

                    // ENF010 : application en arrière-plan (ou session fermée) → App a arrêté le temps réel.
                    // La page n'a pas reçu OnDisappearing : on n'envoie aucune requête jusqu'au retour.
                    if (tempsReel.Etat == EtatTempsReel.Arrete) continue;
                    tour++;

                    // Si le temps réel est connecté et vivant, il suffit : on ne relit pas le cours.
                    // Sinon (coupure, aucun événement depuis 20 s), on relit par REST en secours.
                    bool tempsReelVivant = tempsReel.Etat == EtatTempsReel.Connecte &&
                                           horloge.Maintenant - tempsReel.DernierEvenement < TimeSpan.FromSeconds(2 * IntervalleSecondes);
                    if (!tempsReelVivant || tour % ToursEntreOffres == 0)
                        await ActualiserCoursAsync(rechargerOffres: tour % ToursEntreOffres == 0);
                    else
                        MettreAJourFraicheur();
                }
            }
            catch (OperationCanceledException)
            {
                // Fiche quittée : on s'arrête simplement.
            }
        }

        private async Task ActualiserCoursAsync(bool rechargerOffres)
        {
            if (Carte.Id == Guid.Empty) return;

            try
            {
                CoursCarte? cours = await catalogueService.RecupererCoursAsync(Carte.Id);
                if (cours != null) AppliquerCours(cours);
                derniereReussite = horloge.Maintenant;

                // EF024 : une offre vendue ou retirée entre-temps disparaît de la liste.
                if (rechargerOffres) await RechargerOffresAsync();
            }
            catch
            {
                // Réseau ou serveur indisponible : on garde la dernière valeur connue,
                // l'indicateur ci-dessous la signalera comme périmée.
            }

            MettreAJourFraicheur();
        }

        private void AppliquerCours(CoursCarte cours)
        {
            // Un événement plus ancien que la valeur affichée est ignoré (risque « événements dans le désordre »)
            if (Carte.Cours != null && cours.Version > 0 && cours.Version < Carte.Cours.Version) return;

            Carte.Cours = cours;   // met aussi à jour la carte dans la liste du marché
            PrixTexte = Affichage.Prix(cours.Prix, cours.Devise ?? Carte.Devise);
            AfficherVariation(cours.Variation);
            horodatageCours = cours.Horodatage;
            if (cours.Horodatage is DateTimeOffset h)
                MiseAJourTexte = string.Format(Textes.Cours_MisAJour,
                    h.LocalDateTime.ToString("G", Affichage.Fr));   // RM011 + ENF009 : heure locale, format local
        }

        private async Task RechargerOffresAsync()
        {
            try
            {
                List<Offre> liste = await catalogueService.RecupererOffresAsync(Carte);
                Offres = new ObservableCollection<Offre>(liste);
                AucuneOffre = liste.Count == 0;
            }
            catch { /* on garde la liste affichée ; l'indicateur signale le problème */ }
        }

        private void MettreAJourFraicheur()
        {
            TimeSpan limite = TimeSpan.FromSeconds(DelaiPeremptionSecondes);
            bool serveurJoignable = horloge.Maintenant - derniereReussite < limite;
            bool coursRecent = horodatageCours is not DateTimeOffset h || horloge.MaintenantUtc - h < limite;

            EstPerime = !(serveurJoignable && coursRecent);
            if (EstPerime)
            {
                EtatCoursTexte = Textes.Cours_Perime;
                EtatCoursCouleur = Orange;
            }
            else if (tempsReel.Etat == EtatTempsReel.Connecte)
            {
                EtatCoursTexte = Textes.Cours_EnDirect;
                EtatCoursCouleur = Vert;
            }
            else
            {
                EtatCoursTexte = string.Format(Textes.Cours_Secours, IntervalleSecondes);
                EtatCoursCouleur = Vert;
            }
        }

        private void AfficherVariation(decimal v)
        {
            Color couleur = v > 0 ? Vert : v < 0 ? Rouge : Gris;
            string fleche = v > 0 ? "▲ +" : v < 0 ? "▼ " : "■ ";
            VariationTexte = fleche + v.ToString("0.##", Affichage.Fr) + " %";
            VariationCouleur = couleur;
            VariationFond = couleur.WithAlpha(0.15f);
        }
    }
}
