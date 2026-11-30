using AtelierCartes.VuesModeles;

namespace AtelierCartes.Vues;

public partial class AccueilPage : ContentPage
{
    #region Constructeurs
    public AccueilPage()
    {
        InitializeComponent();
        BindingContext = new AccueilVueModele();
    }
    #endregion
}