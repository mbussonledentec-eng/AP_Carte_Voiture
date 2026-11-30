using APCommun.Models;
using APCommun.VueModels;

namespace APCommun.Vues;

public partial class VentePage : ContentPage
{
    private readonly VenteViewModel vm = new();

    public VentePage()
    {
        InitializeComponent();
        BindingContext = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await vm.ChargerCommand.ExecuteAsync(null);
    }

    private void OnModifier(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: Offre o }) vm.Modifier(o);
    }

    private void OnSupprimer(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: Offre o }) vm.DemanderSuppression(o);
    }
}
