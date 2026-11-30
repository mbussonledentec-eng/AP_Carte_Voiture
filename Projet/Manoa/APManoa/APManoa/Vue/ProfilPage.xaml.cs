using APManoa.VueModel;

namespace APManoa.Vue;

public partial class ProfilPage : ContentPage
{
    public ProfilPage()
    {
        InitializeComponent();
        BindingContext = new ProfilVueModel();
    }
}