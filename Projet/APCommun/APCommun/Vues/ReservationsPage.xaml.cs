using APCommun.Models;
using APCommun.VueModels;

namespace APCommun.Vues;

public partial class ReservationsPage : ContentPage
{
    private readonly ReservationsViewModel vm;
    private IDispatcherTimer? minuteur;

    // Le ViewModel est fourni par l'injection de dépendances (MauiProgram)
    public ReservationsPage(ReservationsViewModel vm)
    {
        InitializeComponent();
        this.vm = vm;
        BindingContext = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (minuteur == null)
        {
            minuteur = Dispatcher.CreateTimer();
            minuteur.Interval = TimeSpan.FromSeconds(1);
            minuteur.Tick += (_, _) => vm.Tick();
        }
        minuteur.Start();
        vm.Activer();
        await vm.ChargerCommand.ExecuteAsync(null);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        minuteur?.Stop();
        vm.Desactiver();
    }

    private async void OnAnnuler(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: Reservation r })
            await vm.AnnulerAsync(r);
    }
}
