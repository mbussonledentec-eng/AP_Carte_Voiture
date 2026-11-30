using APCommun.VueModels;

namespace APCommun.Vues;

public partial class CarteDetailPage : ContentPage
{
    private readonly CarteDetailViewModel vm = new();
    private readonly GraphiqueCoursDrawable dessin = new();

    public CarteDetailPage()
    {
        InitializeComponent();
        BindingContext = vm;
        Graphique.Drawable = dessin;

        // Redessine la courbe dès que l'historique arrive de l'API.
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(CarteDetailViewModel.Historique))
            {
                dessin.Points = vm.Historique;
                Graphique.Invalidate();
            }
        };
    }
}
