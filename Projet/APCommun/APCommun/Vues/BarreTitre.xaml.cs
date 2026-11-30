namespace APCommun.Vues;

public partial class BarreTitre : ContentView
{
    public BarreTitre()
    {
        InitializeComponent();
    }

    /// <summary>Titre affiché à gauche (ex. : Titre="Garage" dans le XAML de la page).</summary>
    public string Titre
    {
        get { return LabelTitre.Text; }
        set { LabelTitre.Text = value; }
    }
}
