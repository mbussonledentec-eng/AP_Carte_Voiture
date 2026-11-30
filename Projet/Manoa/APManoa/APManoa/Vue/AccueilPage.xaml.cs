using APManoa.VueModel;

namespace APManoa.Vue;

public partial class AccueilPage : ContentPage
{
    public AccueilPage()
    {
        InitializeComponent();
        BindingContext = new AccueilVueModel();
    }
}