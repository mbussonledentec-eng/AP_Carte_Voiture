using APCommun.Vue;

namespace APCommun;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        // Routes de détail : noms utilisés par les ViewModels via INavigationService.GoToAsync.
        Routing.RegisterRoute("card", typeof(CardDetailPage));
        Routing.RegisterRoute("orderEditor", typeof(OrderEditorPage));
        Routing.RegisterRoute("gift", typeof(GiftPage));
        Routing.RegisterRoute("activity", typeof(ActivityPage));
    }
}
