using APCommun.VueModels;

namespace APCommun.Vues;

public partial class ConnexionPage : ContentPage
{
    #region Constructeurs

    public ConnexionPage()
    {
        InitializeComponent();
        BindingContext = new ConnexionVueModel();
    }

    #endregion
}
