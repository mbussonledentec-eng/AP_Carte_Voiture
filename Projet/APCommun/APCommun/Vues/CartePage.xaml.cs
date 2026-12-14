using APCommun.Models;
using APCommun.VueModels;

namespace APCommun.Vues;

public partial class CartePage : ContentPage
{
    private readonly CarteListeViewModel vm;

    // Le ViewModel est fourni par l'injection de dépendances (MauiProgram)
    public CartePage(CarteListeViewModel vm)
    {
        InitializeComponent();
        this.vm = vm;
        BindingContext = vm;
        SizeChanged += OnTailleChangee;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        vm.Activer();   // cours en direct dans la liste
        // Ne recharge que la première fois ou si le chargement s'était arrêté (au retour du détail, la liste est conservée).
        if (vm.NombreTotal == 0 || vm.ChargementIncomplet)
            await vm.ChargerCartesCommand.ExecuteAsync(null);
    }

    // Abonnements temps réel coupés quand la page n'est plus affichée (ENF010, section 13.1)
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        vm.Desactiver();
    }

    private async void OnCarteSelectionnee(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not Carte carte) return;

        if (sender is CollectionView liste) liste.SelectedItem = null;   // pas de surbrillance persistante
        await Shell.Current.GoToAsync(nameof(CarteDetailPage),
            new ShellNavigationQueryParameters { { "Carte", carte } });
    }

    // Plus de colonnes sur les grands écrans (tablette / Windows).
    private void OnTailleChangee(object? sender, EventArgs e)
    {
        if (Liste.ItemsLayout is GridItemsLayout grille)
        {
            int colonnes = Math.Max(2, (int)(Width / 200));
            if (grille.Span != colonnes) grille.Span = colonnes;
        }
    }
}
