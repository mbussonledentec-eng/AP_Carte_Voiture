using APCommun.Models;
using APCommun.VueModels;

namespace APCommun.Vues;

public partial class NotificationsPage : ContentPage
{
    private readonly NotificationsViewModel vm;

    // Le ViewModel est fourni par l'injection de dépendances (MauiProgram)
    public NotificationsPage(NotificationsViewModel vm)
    {
        InitializeComponent();
        this.vm = vm;
        BindingContext = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        vm.Activer();
        await vm.ChargerCommand.ExecuteAsync(null);
    }

    private async void OnMarquerLue(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: NotificationApi n })
            await vm.MarquerLueAsync(n);
    }

    // Abonnements temps réel coupés quand la page n'est plus affichée (ENF010, section 13.1)
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        vm.Desactiver();
    }
}
