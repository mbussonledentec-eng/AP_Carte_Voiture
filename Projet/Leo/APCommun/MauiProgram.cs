using APCommun.Services.Plateforme;
using APCommun.Vue;
using APCommun.Services.Infrastructure;
using APCommun.Services;
using Microsoft.Extensions.Logging;

namespace APCommun;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        // Configuration par environnement, lue hors du contexte d'interface pour ne jamais bloquer le fil principal.
        var options = Task.Run(AppConfiguration.LoadAsync).GetAwaiter().GetResult();

#if DEBUG
        builder.Logging.AddDebug();
#endif
        var services = builder.Services;

        // Configuration et plateforme
        services.AddSingleton(options);
        services.AddSingleton<ISecureStore, MauiSecureStore>();
        services.AddSingleton<IUiDispatcher, MauiUiDispatcher>();
        services.AddSingleton<IConnectivityMonitor, MauiConnectivityMonitor>();
        services.AddSingleton<IDialogService, MauiDialogService>();
        services.AddSingleton<INavigationService, ShellNavigationService>();
        services.AddTransient<ITicker, MauiTicker>();

        // Noyau
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<ICacheStore, InMemoryCacheStore>();
        services.AddSingleton<ISessionManager, SessionManager>();
        services.AddSingleton(sp => new HttpClient { BaseAddress = options.BaseUri, Timeout = options.Timeout });
        services.AddSingleton<IApiClient, ApiClient>();
        services.AddSingleton<IRealtimeClient, SignalRRealtimeClient>();
        services.AddSingleton<SessionCoordinator>();
        services.AddSingleton<IdempotencyKeys>();
        services.AddSingleton<ScreenServices>();

        // Services métier
        services.AddSingleton<IAuthService, AuthService>();
        services.AddSingleton<ICatalogService, CatalogService>();
        services.AddSingleton<IMarketService, MarketService>();
        services.AddSingleton<IPortfolioService, PortfolioService>();
        services.AddSingleton<IOrderService, OrderService>();
        services.AddSingleton<IGiftService, GiftService>();
        services.AddSingleton<INotificationService, NotificationService>();

        // ViewModels et pages
        services.AddTransient<LoginViewModel>();
        services.AddTransient<CatalogViewModel>();
        services.AddTransient<CardDetailViewModel>();
        services.AddTransient<PortfolioViewModel>();
        services.AddTransient<OrdersViewModel>();
        services.AddTransient<OrderEditorViewModel>();
        services.AddTransient<GiftViewModel>();
        services.AddTransient<ActivityViewModel>();
        services.AddTransient<ProfileViewModel>();

        services.AddTransient<LoginPage>();
        services.AddTransient<CatalogPage>();
        services.AddTransient<CardDetailPage>();
        services.AddTransient<PortfolioPage>();
        services.AddTransient<OrdersPage>();
        services.AddTransient<OrderEditorPage>();
        services.AddTransient<GiftPage>();
        services.AddTransient<ActivityPage>();
        services.AddTransient<ProfilePage>();
        services.AddTransient<AppShell>();

        return builder.Build();
    }
}
