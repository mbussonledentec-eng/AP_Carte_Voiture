namespace APCommun.Services
{
    /// <summary>
    /// Thème clair / sombre (UX008).
    /// Les pages n'utilisent pas de couleurs écrites en dur pour les fonds, textes et bordures :
    /// elles utilisent des ressources dynamiques ({DynamicResource FondPage}, …).
    /// Changer ces ressources ici met à jour toutes les pages ouvertes immédiatement.
    /// Le choix est mémorisé sur l'appareil.
    /// </summary>
    public static class ServiceTheme
    {
        private const string CleTheme = "theme.clair";

        public static bool EstClair { get; private set; }

        // Clé → (couleur thème sombre, couleur thème clair)
        private static readonly Dictionary<string, (string Sombre, string Clair)> Couleurs = new()
        {
            { "FondPage",        ("#0B1020", "#F4F5FB") },
            { "FondBarre",       ("#0F1430", "#FFFFFF") },
            { "FondTuile",       ("#151A33", "#FFFFFF") },
            { "FondSecondaire",  ("#1C2244", "#E9EBF5") },
            { "FondImage",       ("#1E2547", "#E1E4F0") },
            { "Bordure",         ("#272E55", "#D5D9EA") },
            { "TextePrincipal",  ("#FFFFFF", "#111827") },
            { "TexteSecondaire", ("#8B93B8", "#4B5270") },
            { "TexteDiscret",    ("#6B7299", "#6B7090") },
            { "TexteDoux",       ("#C7CCE8", "#374151") },
            { "Accent",          ("#A78BFA", "#6D28D9") },   // assez contrasté sur fond clair (UX003)
            { "FondAlerte",      ("#3A2A0B", "#FEF3C7") },
            { "TexteAlerte",     ("#FBBF24", "#92400E") },
        };

        // Propriétés de type pinceau (Stroke, Background) : version « Brush » des mêmes couleurs
        private static readonly string[] Pinceaux = { "Bordure", "Accent" };

        /// <summary>Applique le thème mémorisé (appelé au démarrage de l'application).</summary>
        public static void AppliquerThemeMemorise() =>
            Appliquer(Preferences.Default.Get(CleTheme, false));

        /// <summary>Passe du sombre au clair, ou l'inverse, et mémorise le choix.</summary>
        public static void Basculer()
        {
            Appliquer(!EstClair);
            Preferences.Default.Set(CleTheme, EstClair);
        }

        private static void Appliquer(bool clair)
        {
            if (Application.Current == null) return;
            EstClair = clair;

            ResourceDictionary ressources = Application.Current.Resources;
            foreach (var (cle, valeurs) in Couleurs)
            {
                Color couleur = Color.FromArgb(clair ? valeurs.Clair : valeurs.Sombre);
                ressources[cle] = couleur;
                if (Pinceaux.Contains(cle))
                    ressources[cle + "Pinceau"] = new SolidColorBrush(couleur);
            }

            // Contrôles natifs (listes déroulantes, claviers, barres système) dans le même thème
            Application.Current.UserAppTheme = clair ? AppTheme.Light : AppTheme.Dark;
        }
    }
}
