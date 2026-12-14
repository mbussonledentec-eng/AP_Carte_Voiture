using APCommun.Models;
using APCommun.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Networking;

namespace APCommun
{
    public partial class App : Application
    {
        private readonly ITempsReel tempsReel;
        private readonly IAuthentificationService authService;
        private readonly ISession session;
        private readonly IServiceProvider services;
        private readonly IConnectivity connectivity;
        private readonly INavigationService navigation;
        private readonly IDialogueService dialogue;

        // App est créée par l'injection de dépendances (UseMauiApp<App> dans MauiProgram).
        public App(ITempsReel tempsReel, IAuthentificationService authService, ISession session, IServiceProvider services,
                   IConnectivity connectivity, INavigationService navigation, IDialogueService dialogue)
        {
            InitializeComponent();
            ServiceTheme.AppliquerThemeMemorise();   // UX008 : thème clair ou sombre choisi dans les Paramètres
            this.tempsReel = tempsReel;
            this.authService = authService;
            this.session = session;
            this.services = services;
            this.connectivity = connectivity;
            this.navigation = navigation;
            this.dialogue = dialogue;

            // Bandeau d'état : réseau perdu ou temps réel interrompu (UX002, EF023)
            connectivity.ConnectivityChanged += (_, _) => MainThread.BeginInvokeOnMainThread(ReseauChange);
            tempsReel.EtatChange += (_, _) => ActualiserEtatConnexion();

            // Alertes des événements importants (EF044, EF063)
            tempsReel.OrdreExecuteRecu += (_, ordre) =>
                session.AfficherAlerte(ordre.Statut.Contains("reject", StringComparison.OrdinalIgnoreCase)
                    ? Textes.Alerte_OrdreRejete
                    : Textes.Alerte_OrdreExecute);
            tempsReel.CadeauArrive += (_, cadeau) =>
                session.AfficherAlerte(string.Format(Textes.Alerte_CadeauRecu, cadeau.Expediteur ?? Textes.Alerte_UnJoueur));
            tempsReel.ReservationMiseAJour += (_, r) =>
            {
                if (r.Statut.Contains("expire", StringComparison.OrdinalIgnoreCase))
                    session.AfficherAlerte(Textes.Alerte_ReservationExpiree);
            };

            // EF003 / REC15 : renouvellement impossible → retour à la connexion, sans perte silencieuse
            authService.SessionExpiree += (_, _) => MainThread.BeginInvokeOnMainThread(RetourConnexionAsync);

            ActualiserEtatConnexion();
        }

        // async void obligatoire (gestionnaire d'événement) : toute erreur est rattrapée ici,
        // sinon elle fermerait l'application.
        private async void RetourConnexionAsync()
        {
            try
            {
                try { await tempsReel.ArreterAsync(); }
                catch (Exception ex) { Journal.Erreur("Arrêt du temps réel", ex); }
                authService.Deconnexion();   // EF004 : toujours exécutée
                await navigation.AllerAsync("//Connexion");
                await dialogue.InformerAsync(Textes.Erreur_SessionExpiree, Textes.Message_Reconnexion, Textes.Bouton_Ok);
            }
            catch (Exception ex)
            {
                Journal.Erreur("Retour à la connexion", ex);
            }
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            Window fenetre = new Window(services.GetRequiredService<AppShell>());

            // ENF010 : pas de connexion temps réel quand l'application est en arrière-plan…
            fenetre.Stopped += async (_, _) =>
            {
                try { await tempsReel.ArreterAsync(); }
                catch (Exception ex) { Journal.Erreur("Arrêt du temps réel", ex); }
            };
            // … et reprise au retour (avec resynchronisation REST, section 7.2).
            fenetre.Resumed += async (_, _) =>
            {
                try
                {
                    if (authService.EstAuthentifie) await tempsReel.DemarrerAsync();
                }
                catch (Exception ex) { Journal.Erreur("Reprise du temps réel", ex); }
            };
            return fenetre;
        }

        /// <summary>
        /// Reprise réseau : sans attendre le prochain essai automatique (jusqu'à 30 s), on relance tout de
        /// suite le temps réel ; sa reconnexion déclenche la relecture REST des écrans (section 7.2).
        /// </summary>
        private async void ReseauChange()
        {
            ActualiserEtatConnexion();
            try
            {
                bool reseau = connectivity.NetworkAccess == NetworkAccess.Internet;
                if (reseau && authService.EstAuthentifie
                    && tempsReel.Etat is EtatTempsReel.Reconnexion or EtatTempsReel.Deconnecte)
                {
                    await tempsReel.ArreterAsync();
                    await tempsReel.DemarrerAsync();
                }
            }
            catch (Exception ex) { Journal.Erreur("Reprise réseau", ex); }
        }

        private void ActualiserEtatConnexion()
        {
            bool reseau = connectivity.NetworkAccess == NetworkAccess.Internet;
            session.MettreAJourConnexion(reseau, tempsReel.Etat, authService.EstAuthentifie);
        }
    }
}
