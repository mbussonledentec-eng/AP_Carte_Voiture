using APCommun.VueModels;

namespace APCommun.Vues;

public partial class CarteDetailPage : ContentPage
{
    private readonly CarteDetailViewModel vm;
    private readonly GraphiqueCoursDrawable dessin = new();

    // Le ViewModel est fourni par l'injection de dépendances (MauiProgram)
    public CarteDetailPage(CarteDetailViewModel vm)
    {
        InitializeComponent();
        this.vm = vm;
        BindingContext = vm;
        Graphique.Drawable = dessin;

        // Redessine la courbe dès que l'historique arrive de l'API.
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(CarteDetailViewModel.Historique))
            {
                dessin.Points = vm.Historique;
                dessin.Unite = string.IsNullOrEmpty(vm.Carte.Devise) ? "CRD" : vm.Carte.Devise;
                Graphique.Invalidate();
            }
        };
    }

    // EF021 : le cours se met à jour tout seul tant que la fiche est à l'écran…
    protected override void OnAppearing()
    {
        base.OnAppearing();
        vm.DemarrerActualisation();
    }

    // … et on arrête les requêtes dès qu'on la quitte (ENF010).
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        vm.ArreterActualisation();
    }
}
