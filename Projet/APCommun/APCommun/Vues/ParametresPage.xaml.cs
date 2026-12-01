using APCommun.VueModels;

namespace APCommun.Vues;

public partial class ParametresPage : ContentPage
{
    // Le ViewModel est fourni par l'injection de dépendances (MauiProgram)
    public ParametresPage(ParametresVueModele vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
