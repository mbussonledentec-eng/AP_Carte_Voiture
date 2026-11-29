using APCommun.Services.Infrastructure;

namespace APCommun.VueModeles;

/// <summary>Regroupe les services transverses des écrans pour garder des constructeurs lisibles (injection de dépendances, 13.1).</summary>
public sealed class ScreenServices
{
    public ScreenServices(IUiDispatcher dispatcher, IConnectivityMonitor connectivity, IRealtimeClient realtime,
        IDialogService dialogs, INavigationService navigation, IClock clock, ISessionManager session, ApiOptions options)
    {
        Dispatcher = dispatcher; Connectivity = connectivity; Realtime = realtime; Dialogs = dialogs;
        Navigation = navigation; Clock = clock; Session = session; Options = options;
    }

    public IUiDispatcher Dispatcher { get; }
    public IConnectivityMonitor Connectivity { get; }
    public IRealtimeClient Realtime { get; }
    public IDialogService Dialogs { get; }
    public INavigationService Navigation { get; }
    public IClock Clock { get; }
    public ISessionManager Session { get; }
    public ApiOptions Options { get; }
}
