using APCommun.Models;
using APCommun.VueModels;

namespace APCommun.Vues;

public partial class VentePage : ContentPage
{
    private readonly VenteViewModel vm;

    // Le ViewModel est fourni par l'injection de dépendances (MauiProgram)
    public VentePage(VenteViewModel vm)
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

    private void OnModifier(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: Offre o }) vm.Modifier(o);
    }

    private void OnSupprimer(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: Offre o }) vm.DemanderSuppression(o);
    }
}
