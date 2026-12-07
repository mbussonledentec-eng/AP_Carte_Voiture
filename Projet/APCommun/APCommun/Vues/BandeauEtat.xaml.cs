namespace APCommun.Vues;

public partial class BandeauEtat : ContentView
{
    public BandeauEtat() => InitializeComponent();

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        LiaisonSession.Appliquer(this);
    }
}
