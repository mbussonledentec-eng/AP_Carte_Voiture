using APCommun.VueModels;

namespace APCommun.Vues;

public partial class ParametresPage : ContentPage
{
    private readonly ParametresVueModele vm;

    // Le ViewModel est fourni par l'injection de dépendances (MauiProgram)
    public ParametresPage(ParametresVueModele vm)
    {
        InitializeComponent();
        this.vm = vm;
        BindingContext = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await vm.ChargerAsync();
    }
}
