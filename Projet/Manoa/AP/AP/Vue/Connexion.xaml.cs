using AP.VueModel;
namespace AP.Vue;

public partial class Connexion : ContentPage
{
	public Connexion()
	{
		InitializeComponent();
		BindingContext = new ConnexionVueModel();
    }
}