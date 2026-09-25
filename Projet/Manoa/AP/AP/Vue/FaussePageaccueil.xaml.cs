using AP.VueModel;
namespace AP.Vue;

public partial class FaussePageaccueil : ContentPage
{
	public FaussePageaccueil()
	{
		InitializeComponent();
        BindingContext = new FaussePageaccueilVueModel();
    }
}