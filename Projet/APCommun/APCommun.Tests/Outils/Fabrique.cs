using System.Globalization;
using System.Runtime.CompilerServices;

namespace APCommun.Tests.Outils
{
    /// <summary>Objets prêts à l'emploi pour les tests.</summary>
    public static class Fabrique
    {
        public const string JetonTest = "jeton-de-test";

        /// <summary>
        /// Exécuté une fois au chargement des tests : formats français pour tous les tests
        /// (les prix s'écrivent « 12,5 € » quelle que soit la langue du PC).
        /// </summary>
        [ModuleInitializer]
        public static void InitialiserCulture()
        {
            CultureInfo fr = new CultureInfo("fr-FR");
            CultureInfo.DefaultThreadCurrentCulture = fr;
            CultureInfo.DefaultThreadCurrentUICulture = fr;
            CultureInfo.CurrentCulture = fr;
            CultureInfo.CurrentUICulture = fr;
        }

        /// <summary>Nouvelle session (solde, bandeaux) avec l'horloge du système.</summary>
        public static Session Session() => new Session(new HorlogeSysteme());

        /// <summary>
        /// ServiceApi branché sur le faux serveur (pas encore connecté). Stockage sécurisé, préférences
        /// et cache sont des doubles en mémoire ; on peut les passer pour les vérifier.
        /// </summary>
        public static ServiceApi Service(FauxGestionnaireHttp serveur, ISession? session = null,
                                         FauxStockageSecurise? stockage = null, FauxCache? cache = null) =>
            new ServiceApi(session ?? Session(), new HttpClient(serveur), stockage ?? new FauxStockageSecurise(),
                           new FauxPreferences(), new HorlogeSysteme(), cache ?? new FauxCache());

        /// <summary>ServiceApi déjà connecté avec « leo » / « secret ».</summary>
        public static async Task<ServiceApi> ServiceConnecteAsync(FauxGestionnaireHttp serveur, ISession? session = null,
                                                               FauxStockageSecurise? stockage = null, FauxCache? cache = null)
        {
            serveur.Repondre("POST", "auth/login", 200, "{\"accessToken\":\"" + JetonTest + "\"}");
            serveur.Repondre("GET", "auth/me", 200,
                "{\"user\":{\"id\":\"u1\",\"username\":\"leo\",\"displayName\":\"Léo\",\"balance\":250.50}}");
            ServiceApi service = Service(serveur, session, stockage, cache);
            await service.SeConnecterAsync("leo", "secret");
            return service;
        }

        public static Carte Carte(string marque = "Peugeot", string modele = "205 GTI", decimal prix = 100m) =>
            new Carte
            {
                Id = Guid.NewGuid(),
                Marque = marque,
                Modele = modele,
                Annee = 1986,
                Rarete = "rare",
                Devise = "EUR",
                Prix = prix
            };

        public static Offre Offre(string id = "o1", decimal prix = 50m, string vendeur = "bob") =>
            new Offre { Id = id, Prix = prix, Devise = "EUR", Vendeur = vendeur, VendeurUsername = vendeur };
    }
}
