using APCommun.Models;
using APCommun.VueModels;

namespace APCommun.Vues;

public partial class GaragePage : ContentPage
{
    private readonly GarageViewModel vm;

    // Le ViewModel est fourni par l'injection de dépendances (MauiProgram)
    public GaragePage(GarageViewModel vm)
    {
        InitializeComponent();
        this.vm = vm;
        BindingContext = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        vm.Activer();
        await vm.ChargerCommand.ExecuteAsync(null);   // valeurs à jour à chaque ouverture
    }

    // EF054 : historique des opérations de cette seule carte
    private async void OnHistoriqueCarte(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: LigneGarage ligne })
        {
            await Shell.Current.GoToAsync(nameof(HistoriquePage), new ShellNavigationQueryParameters
            {
                { "CarteId", ligne.Carte.Id },
                { "NomCarte", ligne.Carte.NomComplet }
            });
        }
    }

    // Appui sur une carte → fiche détaillée (cours, offres).
    private async void OnLigneTapee(object? sender, TappedEventArgs e)
    {
        if (sender is Element { BindingContext: LigneGarage ligne })
        {
            await Shell.Current.GoToAsync(nameof(CarteDetailPage),
                new ShellNavigationQueryParameters { { "Carte", ligne.Carte } });
        }
    }

    // Abonnements temps réel coupés quand la page n'est plus affichée (ENF010, section 13.1)
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        vm.Desactiver();
    }
}
