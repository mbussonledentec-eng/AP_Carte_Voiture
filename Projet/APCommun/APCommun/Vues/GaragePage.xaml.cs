using APCommun.Models;
using APCommun.VueModels;

namespace APCommun.Vues;

public partial class GaragePage : ContentPage
{
    private readonly GarageViewModel vm = new();

    public GaragePage()
    {
        InitializeComponent();
        BindingContext = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await vm.ChargerCommand.ExecuteAsync(null);   // valeurs à jour à chaque ouverture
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
}
