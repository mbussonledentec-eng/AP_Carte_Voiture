using APCommun.Models;
using APCommun.VueModels;

namespace APCommun.Vues;

public partial class AchatPage : ContentPage
{
    private readonly AchatViewModel vm = new();

    public AchatPage()
    {
        InitializeComponent();
        BindingContext = vm;
    }

    private void OnChoisirOffre(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: Offre offre })
            vm.Choisir(offre);
    }
}
