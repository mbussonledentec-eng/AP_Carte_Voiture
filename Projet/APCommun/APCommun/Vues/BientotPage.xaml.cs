namespace APCommun.Vues;

// Page « provisoire » pour les écrans pas encore réalisés.
public partial class BientotPage : ContentPage, IQueryAttributable
{
    public BientotPage() => InitializeComponent();

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        Emoji.Text = query.TryGetValue("Emoji", out var e) ? e?.ToString() : "🚧";
        Titre.Text = Title = query.TryGetValue("Titre", out var t) ? t?.ToString() : "Bientôt";
        Details.Text = query.TryGetValue("Details", out var d) ? d?.ToString() : "";
    }
}
