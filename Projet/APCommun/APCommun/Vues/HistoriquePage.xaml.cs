using APCommun.VueModels;

namespace APCommun.Vues;

public partial class HistoriquePage : ContentPage
{
    private readonly HistoriqueViewModel vm;

    // Le ViewModel est fourni par l'injection de dépendances (MauiProgram)
    public HistoriquePage(HistoriqueViewModel vm)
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
