using APCommun.Models;
using APCommun.VueModels;

namespace APCommun.Vues;

public partial class AchatPage : ContentPage
{
    private readonly AchatViewModel vm;

    // Le ViewModel est fourni par l'injection de dépendances (MauiProgram)
    public AchatPage(AchatViewModel vm)
    {
        InitializeComponent();
        this.vm = vm;
        BindingContext = vm;
    }

    private void OnChoisirOffre(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: Offre offre })
            vm.Choisir(offre);
    }
}
