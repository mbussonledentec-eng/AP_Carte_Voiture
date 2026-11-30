using APCommun.Models;
using APCommun.VueModels;

namespace APCommun.Vues;

public partial class CartePage : ContentPage
{
    private readonly CarteListeViewModel vm = new();

    public CartePage()
    {
        InitializeComponent();
        BindingContext = vm;
        SizeChanged += OnTailleChangee;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        // Ne recharge que la première fois (au retour du détail, la liste est conservée).
        if (vm.NombreTotal == 0)
            await vm.ChargerCartesCommand.ExecuteAsync(null);
    }

    private async void OnCarteSelectionnee(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not Carte carte) return;

        ((CollectionView)sender!).SelectedItem = null;   // pas de surbrillance persistante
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
