namespace APCommun.Vue;

/// <summary>
/// Base des écrans : relie le cycle de vie de la page à celui du ViewModel (abonnements temps réel limités à la durée
/// d'affichage, ENF010) et transmet les paramètres de navigation.
/// </summary>
public abstract class ScreenPage : ContentPage, IQueryAttributable
{
    protected ScreenPage(object viewModel) { BindingContext = viewModel; }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is IScreenLifecycle lifecycle)
        {
            try { await lifecycle.OnAppearingAsync(); }
            catch (Exception) { /* les ViewModels gèrent leurs erreurs ; ici on évite seulement un plantage de l'application */ }
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        (BindingContext as IScreenLifecycle)?.OnDisappearing();
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (BindingContext is IParameterReceiver receiver) receiver.ApplyParameters(query);
    }
}
