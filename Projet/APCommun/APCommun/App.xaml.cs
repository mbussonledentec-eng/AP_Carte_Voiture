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

        // App est créée par l'injection de dépendances (UseMauiApp<App> dans MauiProgram).
        public App(ITempsReel tempsReel, IAuthentificationService authService, ISession session, IServiceProvider services)
        {
            InitializeComponent();
            ServiceTheme.AppliquerThemeMemorise();   // UX008 : thème clair ou sombre choisi dans les Paramètres
            this.tempsReel = tempsReel;
            this.authService = authService;
            this.session = session;
            this.services = services;

            // Bandeau d'état : réseau perdu ou temps réel interrompu (UX002, EF023)
            Connectivity.Current.ConnectivityChanged += (_, _) => MainThread.BeginInvokeOnMainThread(ActualiserEtatConnexion);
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

            ActualiserEtatConnexion();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            Window fenetre = new Window(services.GetRequiredService<AppShell>());

            // ENF010 : pas de connexion temps réel quand l'application est en arrière-plan…
            fenetre.Stopped += async (_, _) => await tempsReel.ArreterAsync();
            // … et reprise au retour (avec resynchronisation REST, section 7.2).
            fenetre.Resumed += async (_, _) =>
            {
                if (authService.EstAuthentifie) await tempsReel.DemarrerAsync();
            };
            return fenetre;
        }

        private void ActualiserEtatConnexion()
        {
            bool reseau = Connectivity.Current.NetworkAccess == NetworkAccess.Internet;
            session.MettreAJourConnexion(reseau, tempsReel.Etat, authService.EstAuthentifie);
        }
    }
}
