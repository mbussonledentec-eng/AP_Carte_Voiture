using APCommun.Vues;

namespace APCommun
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            // Pages ouvertes « par-dessus » un onglet
            Routing.RegisterRoute(nameof(CarteDetailPage), typeof(CarteDetailPage));
            Routing.RegisterRoute(nameof(AchatPage), typeof(AchatPage));
            Routing.RegisterRoute(nameof(BientotPage), typeof(BientotPage));
        }
    }
}
