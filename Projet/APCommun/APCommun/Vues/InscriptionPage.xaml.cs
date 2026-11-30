using APCommun.VueModels;

namespace APCommun.Vues;

public partial class InscriptionPage : ContentPage
{
    public InscriptionPage()
    {
        InitializeComponent();
        BindingContext = new InscriptionVueModel();
    }
}
