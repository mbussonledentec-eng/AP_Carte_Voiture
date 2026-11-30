using APCommun.Models;
using APCommun.VueModels;

namespace APCommun.Vues;

public partial class OrdresPage : ContentPage
{
    private readonly OrdresViewModel vm = new();

    public OrdresPage()
    {
        InitializeComponent();
        BindingContext = vm;
        Expiration.MinimumDate = DateTime.Today;
        Expiration.Date = vm.DateExpiration;

        // VM → contrôle (réinitialisation du formulaire, modification d'un ordre)
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(OrdresViewModel.DateExpiration))
                Expiration.Date = vm.DateExpiration;
        };
    }

    // Contrôle → VM
    private void OnDateChoisie(object? sender, DateChangedEventArgs e)
    {
        object choisie = Expiration.Date;
        if (choisie is DateTime d) vm.DateExpiration = d;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        Expiration.MinimumDate = DateTime.Today;
        await vm.ChargerCommand.ExecuteAsync(null);
    }

    private void OnModifier(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: OrdreAuto o }) vm.Modifier(o);
    }

    private async void OnAnnuler(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: OrdreAuto o }) await vm.AnnulerOrdreAsync(o);
    }
}
