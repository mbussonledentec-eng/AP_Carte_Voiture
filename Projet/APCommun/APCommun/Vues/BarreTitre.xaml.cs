namespace APCommun.Vues;

public partial class BarreTitre : ContentView
{
    public BarreTitre()
    {
        InitializeComponent();
    }

    // La session (solde) est fournie par l'injection de dépendances.
    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        LiaisonSession.Appliquer(this);
    }

    /// <summary>Titre affiché à gauche (ex. : Titre="Garage" dans le XAML de la page).</summary>
    public string Titre
    {
        get { return LabelTitre.Text; }
        set { LabelTitre.Text = value; }
    }
}
