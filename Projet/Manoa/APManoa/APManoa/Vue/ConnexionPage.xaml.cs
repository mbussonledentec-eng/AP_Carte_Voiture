using APManoa.VueModel;

namespace APManoa.Vue;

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
