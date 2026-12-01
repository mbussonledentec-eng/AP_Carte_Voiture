using APCommun.VueModels;

namespace APCommun.Vues;

public partial class InscriptionPage : ContentPage
{
    // Le ViewModel est fourni par l'injection de dépendances (MauiProgram)
    public InscriptionPage(InscriptionVueModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
