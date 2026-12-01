namespace APCommun.Vues;

/// <summary>
/// Barre du bas (Marché · Garage · Échanges · Plus), centrée et limitée à 520 px de large
/// pour garder des proportions de téléphone sur Windows et tablette.
/// L'entrée de la page affichée est mise en évidence (couleur + libellé, pas la couleur seule).
/// </summary>
public partial class BarreNavigation : ContentView
{
    private const double LargeurMax = 520;
    private static readonly Color Actif = Color.FromArgb("#A78BFA");
    private static readonly Color Inactif = Color.FromArgb("#6B7299");

    public BarreNavigation()
    {
        InitializeComponent();
        SizeChanged += (_, _) =>
        {
            if (Width > 0) Conteneur.WidthRequest = Math.Min(Width, LargeurMax);
        };
        Loaded += (_, _) =>
        {
            if (Shell.Current != null) Shell.Current.Navigated += OnNavigated;
            Actualiser();
        };
        Unloaded += (_, _) =>
        {
            if (Shell.Current != null) Shell.Current.Navigated -= OnNavigated;
        };
    }

    private void OnNavigated(object? sender, ShellNavigatedEventArgs e) => Actualiser();

    private async void OnEntreeTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not string route || Shell.Current == null) return;
        // Déjà sur cette entrée : rien à faire.
        if (Actualite(route)) return;
        await Shell.Current.GoToAsync(route);
    }

    private static string Position => Shell.Current?.CurrentState?.Location?.ToString() ?? "";

    private static bool Actualite(string route)
    {
        string p = Position;
        return route switch
        {
            "//CartePage" => p.Contains("CartePage"),
            "//GaragePage" => p.Contains("GaragePage"),
            "//VentePage" => p.Contains("VentePage") || p.Contains("ReservationsPage") || p.Contains("OrdresPage"),
            "//PlusPage" => p.Contains("PlusPage"),
            _ => false
        };
    }

    private void Actualiser()
    {
        Colorer(IconeMarche, TexteMarche, Actualite("//CartePage"));
        Colorer(IconeGarage, TexteGarage, Actualite("//GaragePage"));
        Colorer(IconeEchanges, TexteEchanges, Actualite("//VentePage"));
        Colorer(IconePlus, TextePlus, Actualite("//PlusPage"));
    }

    private static void Colorer(Image icone, Label texte, bool actif)
    {
        icone.Opacity = actif ? 1.0 : 0.45;
        texte.TextColor = actif ? Actif : Inactif;
        texte.FontAttributes = actif ? FontAttributes.Bold : FontAttributes.None;
    }
}
