using APCommun.Models;
using APCommun.VueModels;

namespace APCommun.Vues;

public partial class ReservationsPage : ContentPage
{
    private readonly ReservationsViewModel vm = new();
    private IDispatcherTimer? minuteur;

    public ReservationsPage()
    {
        InitializeComponent();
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
        await vm.ChargerCommand.ExecuteAsync(null);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        minuteur?.Stop();
    }

    private async void OnAnnuler(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: Reservation r })
            await vm.AnnulerAsync(r);
    }
}
