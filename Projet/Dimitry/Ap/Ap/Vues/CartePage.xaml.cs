using APCommun.VueModels;

namespace APCommun.Vues;

public partial class CartePage : ContentPage
{
    private CarteListeViewModel vm;

    public CartePage()
    {
        InitializeComponent();

        vm = new CarteListeViewModel();

        BindingContext = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await vm.ChargerCartesCommand.ExecuteAsync(null);
    }
}