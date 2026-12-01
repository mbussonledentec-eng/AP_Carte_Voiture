using APCommun.VueModels;

namespace APCommun.Vues;

public partial class CadeauPage : ContentPage
{
    private readonly CadeauViewModel vm;

    // Le ViewModel est fourni par l'injection de dépendances (MauiProgram)
    public CadeauPage(CadeauViewModel vm)
    {
        InitializeComponent();
        this.vm = vm;
        BindingContext = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await vm.ChargerCommand.ExecuteAsync(null);
    }
}
