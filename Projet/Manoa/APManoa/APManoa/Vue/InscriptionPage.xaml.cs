using APManoa.Services;
using APManoa.VueModel;

namespace APManoa.Vue;

public partial class InscriptionPage : ContentPage
{
    public InscriptionPage()
    {
        InitializeComponent();
        BindingContext = new InscriptionVueModel(AuthService.Instance);
    }
}