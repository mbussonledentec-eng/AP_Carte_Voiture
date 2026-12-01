using APCommun.Services;
using APCommun.Vues;

namespace APCommun
{
    public partial class AppShell : Shell
    {
        private readonly IAuthentificationService authService;

        // Créé par l'injection de dépendances (voir App.CreateWindow).
        public AppShell(IAuthentificationService authService)
        {
            this.authService = authService;
            InitializeComponent();
            // Pages ouvertes « par-dessus » un onglet
            Routing.RegisterRoute(nameof(InscriptionPage), typeof(InscriptionPage));
            Routing.RegisterRoute(nameof(CarteDetailPage), typeof(CarteDetailPage));
            Routing.RegisterRoute(nameof(AchatPage), typeof(AchatPage));
            Routing.RegisterRoute(nameof(BientotPage), typeof(BientotPage));
            Routing.RegisterRoute(nameof(HistoriquePage), typeof(HistoriquePage));
            Routing.RegisterRoute(nameof(NotificationsPage), typeof(NotificationsPage));
            Routing.RegisterRoute(nameof(CadeauPage), typeof(CadeauPage));
            Routing.RegisterRoute(nameof(ParametresPage), typeof(ParametresPage));
        }

        // À chaque changement de page, on relit le solde affiché en haut à droite.
        protected override async void OnNavigated(ShellNavigatedEventArgs args)
        {
            base.OnNavigated(args);
            await authService.ActualiserSoldeAsync();
        }
    }
}
