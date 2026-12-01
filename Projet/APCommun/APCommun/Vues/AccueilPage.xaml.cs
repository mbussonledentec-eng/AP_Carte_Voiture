using APCommun.Services;
using APCommun.VueModels;

namespace APCommun.Vues;

public partial class AccueilPage : ContentPage
{
    private readonly AccueilVueModele vm;

    // Le ViewModel est fourni par l'injection de dépendances (MauiProgram)
    public AccueilPage(AccueilVueModele vm)
    {
        InitializeComponent();
        this.vm = vm;
        BindingContext = vm;
    }

    // À chaque retour sur l'accueil : on relit le compte connecté, ses pièces et le pack du jour.
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await Session.Instance.ActualiserAsync();
        vm.ChargerDonnees();
    }
}
