using APCommun.VueModels;

namespace APCommun.Vues;

public partial class ConnexionPage : ContentPage
{
    #region Constructeurs

    // Le ViewModel est fourni par l'injection de dépendances (MauiProgram)
    public ConnexionPage(ConnexionVueModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }

    #endregion

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is ConnexionVueModel vm)
            await vm.RestaurerSessionAsync();
    }
}
