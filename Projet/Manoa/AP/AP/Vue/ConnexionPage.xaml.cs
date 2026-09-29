using AP.VueModel;
namespace AP.Vue;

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
