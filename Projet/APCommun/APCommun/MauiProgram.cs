using APCommun.Services;
using APCommun.VueModels;
using APCommun.Vues;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Networking;
using Microsoft.Maui.Storage;
using Microsoft.Extensions.Logging;

namespace APCommun
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            // ───── Injection de dépendances (section 13.1) ─────

            // Services : une seule instance pour toute l'application.
            // Les ViewModels ne dépendent que des interfaces : on peut les remplacer par des doubles de test.
            // Horloge, navigation et fenêtres de confirmation (substituables dans les tests)
            builder.Services.AddSingleton<IHorloge>(_ => Horloge.Actuelle);
            builder.Services.AddSingleton<INavigationService, NavigationShell>();
            builder.Services.AddSingleton<IDialogueService, DialogueShell>();

            // Services de la plateforme MAUI, fournis par leur interface (réseau, préférences, stockage sécurisé, fichiers)
            builder.Services.AddSingleton<IConnectivity>(_ => Connectivity.Current);
            builder.Services.AddSingleton<IPreferences>(_ => Preferences.Default);
            builder.Services.AddSingleton<ISecureStorage>(_ => SecureStorage.Default);
            builder.Services.AddSingleton<IFileSystem>(_ => FileSystem.Current);

            // Un seul HttpClient pour toute l'application (délai défini dans ConfigurationApi)
            builder.Services.AddSingleton<HttpClient>(_ => new HttpClient { Timeout = ConfigurationApi.DelaiRequete });

            // Cache local du catalogue (lecture hors ligne), isolé par compte
            builder.Services.AddSingleton<ICacheCatalogue, CacheCatalogue>();

            // Joueur connecté (solde, bandeaux) : une seule instance, aussi lue par la barre de titre.
            builder.Services.AddSingleton<Session>();
            builder.Services.AddSingleton<ISession>(sp => sp.GetRequiredService<Session>());

            // Client REST : une seule instance, exposée par domaine. Un ViewModel ne reçoit que
            // l'interface dont il a besoin : on peut la remplacer par un double de test.
            builder.Services.AddSingleton<ServiceApi>();
            builder.Services.AddSingleton<IServiceApi>(sp => sp.GetRequiredService<ServiceApi>());
            builder.Services.AddSingleton<IAuthentificationService>(sp => sp.GetRequiredService<ServiceApi>());
            builder.Services.AddSingleton<ICatalogueService>(sp => sp.GetRequiredService<ServiceApi>());
            builder.Services.AddSingleton<ITransactionService>(sp => sp.GetRequiredService<ServiceApi>());
            builder.Services.AddSingleton<IOrdreService>(sp => sp.GetRequiredService<ServiceApi>());
            builder.Services.AddSingleton<IActiviteService>(sp => sp.GetRequiredService<ServiceApi>());

            // Canal temps réel (SignalR)
            builder.Services.AddSingleton<ITempsReel, ServiceTempsReel>();

            // Fenêtre principale (reçoit IAuthentificationService)
            builder.Services.AddTransient<AppShell>();

            // ViewModels (un nouvel objet par page)
            builder.Services.AddTransient<ConnexionVueModel>();
            builder.Services.AddTransient<InscriptionVueModel>();
            builder.Services.AddTransient<CarteListeViewModel>();
            builder.Services.AddTransient<CarteDetailViewModel>();
            builder.Services.AddTransient<AchatViewModel>();
            builder.Services.AddTransient<GarageViewModel>();
            builder.Services.AddTransient<VenteViewModel>();
            builder.Services.AddTransient<ReservationsViewModel>();
            builder.Services.AddTransient<OrdresViewModel>();
            builder.Services.AddTransient<HistoriqueViewModel>();
            builder.Services.AddTransient<NotificationsViewModel>();
            builder.Services.AddTransient<CadeauViewModel>();
            builder.Services.AddTransient<ParametresVueModele>();

            // Pages : le Shell les crée en passant par l'injection (onglets et routes)
            builder.Services.AddTransient<ConnexionPage>();
            builder.Services.AddTransient<InscriptionPage>();
            builder.Services.AddTransient<CartePage>();
            builder.Services.AddTransient<CarteDetailPage>();
            builder.Services.AddTransient<AchatPage>();
            builder.Services.AddTransient<GaragePage>();
            builder.Services.AddTransient<VentePage>();
            builder.Services.AddTransient<ReservationsPage>();
            builder.Services.AddTransient<OrdresPage>();
            builder.Services.AddTransient<PlusPage>();
            builder.Services.AddTransient<HistoriquePage>();
            builder.Services.AddTransient<NotificationsPage>();
            builder.Services.AddTransient<CadeauPage>();
            builder.Services.AddTransient<ParametresPage>();
            builder.Services.AddTransient<BientotPage>();

#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
