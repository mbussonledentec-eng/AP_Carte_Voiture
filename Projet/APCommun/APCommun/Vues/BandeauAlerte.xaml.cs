namespace APCommun.Vues;

public partial class BandeauAlerte : ContentView
{
    public BandeauAlerte() => InitializeComponent();

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        LiaisonSession.Appliquer(this);
    }
}
