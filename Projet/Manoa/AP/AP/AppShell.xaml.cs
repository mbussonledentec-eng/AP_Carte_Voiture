using AP.Vue;
namespace AP
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            Routing.RegisterRoute(
                nameof(FaussePageaccueil),
                typeof(FaussePageaccueil));
        }
    }
}
