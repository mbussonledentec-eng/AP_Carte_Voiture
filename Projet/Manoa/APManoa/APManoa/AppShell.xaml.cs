using APManoa.Vue;

namespace APManoa
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            Routing.RegisterRoute(
    nameof(InscriptionPage),
    typeof(InscriptionPage));
        }
    }
}
