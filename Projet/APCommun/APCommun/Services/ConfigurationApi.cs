namespace APCommun.Services
{
    /// <summary>
    /// Adresses de l'API centralisées en un seul endroit (section 7.1 et 13.3).
    /// Pour utiliser un autre environnement (développement, test, démonstration),
    /// on ne modifie que ce fichier : aucun code métier ne contient d'adresse.
    /// Aucun secret n'est stocké ici (ENF011).
    /// </summary>
    public static class ConfigurationApi
    {
#if DEBUG
        // Environnement de développement / test
        public const string UrlBase = "https://api-cartes-g4.fldsio.com/";
#else
        // Environnement de démonstration
        public const string UrlBase = "https://api-cartes-g4.fldsio.com/";
#endif

        /// <summary>Canal temps réel SignalR (cours, offres, réservations, ordres, cadeaux).</summary>
        public const string RouteHubMarche = "hubs/market";

        /// <summary>Délai maximum d'une requête HTTP.</summary>
        public static readonly TimeSpan DelaiRequete = TimeSpan.FromSeconds(15);

        /// <summary>EF023 : au-delà, un cours non rafraîchi est présenté comme périmé (liste, fiche, achat).</summary>
        public static readonly TimeSpan DelaiPeremption = TimeSpan.FromSeconds(60);
    }
}
