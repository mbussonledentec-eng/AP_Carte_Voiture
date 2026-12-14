using APCommun.Tests.Outils;
using APCommun.VueModels;

namespace APCommun.Tests.Integration
{
    /// <summary>
    /// DA-29 : changement de compte sur le même appareil. Le vrai ServiceApi, la vraie Session et les
    /// ViewModels des onglets travaillent ensemble ; seul le serveur est simulé (deux comptes : Alice et Bruno).
    /// Scénario de validation demandé : A consulte son garage, se déconnecte, B se connecte puis passe
    /// hors ligne → aucune donnée de A ne réapparaît.
    /// </summary>
    public class ChangementDeCompteTests
    {
        private const string JetonA = "Bearer jeton-A";

        private readonly FauxGestionnaireHttp serveur = new();
        private readonly Session session = Fabrique.Session();
        private readonly FauxCache cache = new();
        private readonly FauxTempsReel tempsReel = new();
        private readonly ServiceApi service;
        private bool horsLigne;

        private const string CarteA =
            @"{ ""id"": ""aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"", ""brand"": ""Ferrari"", ""model"": ""F40"",
                ""rarity"": ""legendary"", ""currency"": ""EUR"", ""quote"": { ""price"": 300 } }";

        public ChangementDeCompteTests()
        {
            service = Fabrique.Service(serveur, session, cache: cache);

            // Deux comptes : la réponse dépend du nom envoyé ou du jeton reçu.
            serveur.RepondreSelon("POST", "auth/login", r => FauxGestionnaireHttp.Reponse(200,
                r.Corps!.Contains("alice") ? "{\"accessToken\":\"jeton-A\"}" : "{\"accessToken\":\"jeton-B\"}"));
            serveur.RepondreSelon("GET", "auth/me", r => FauxGestionnaireHttp.Reponse(200,
                r.Autorisation == JetonA
                    ? "{\"user\":{\"id\":\"uA\",\"username\":\"alice\",\"displayName\":\"Alice\",\"balance\":900}}"
                    : "{\"user\":{\"id\":\"uB\",\"username\":\"bruno\",\"displayName\":\"Bruno\",\"balance\":10}}"));

            // Alice possède une Ferrari F40, Bruno rien. « horsLigne » simule la perte du réseau.
            serveur.RepondreSelon("GET", "portfolio", r => horsLigne
                ? throw new HttpRequestException("Réseau coupé (test)")
                : FauxGestionnaireHttp.Reponse(200, r.Autorisation == JetonA
                    ? "{\"positions\":[{\"copyId\":\"c1\",\"quantity\":1,\"purchasePrice\":250,\"card\":" + CarteA + "}]}"
                    : "{\"positions\":[]}"));
            serveur.RepondreSelon("GET", "cards?page=1&pageSize=20", _ => horsLigne
                ? throw new HttpRequestException("Réseau coupé (test)")
                : FauxGestionnaireHttp.Reponse(200, "{\"items\":[" + CarteA + "],\"totalPages\":1}"));
        }

        [Fact]
        public async Task DA29_A_consulte_son_garage_puis_B_hors_ligne_ne_voit_rien_de_A()
        {
            GarageViewModel garage = new(service, tempsReel, session);
            CarteListeViewModel marche = new(service, service, tempsReel, cache, session);
            VenteViewModel vente = new(service, new FauxDialogue(), session);

            // 1. Alice se connecte et consulte le marché, son garage et ses exemplaires à vendre
            await service.SeConnecterAsync("alice", "mdp-a");
            await marche.ChargerCartesCommand.ExecuteAsync(null);
            await garage.ChargerCommand.ExecuteAsync(null);
            await vente.ChargerCommand.ExecuteAsync(null);
            Assert.Contains("Ferrari", Assert.Single(garage.Lignes).Carte.NomComplet);
            Assert.Single(vente.Positions);
            Assert.Equal(1, marche.NombreTotal);

            // 2. Alice se déconnecte : les onglets restés en mémoire sont vidés tout de suite
            service.Deconnexion();
            Assert.Empty(garage.Lignes);
            Assert.Equal("—", garage.ValeurTotale);
            Assert.Empty(vente.Positions);
            Assert.Equal(0, marche.NombreTotal);

            // 3. Bruno se connecte puis perd le réseau et rouvre les onglets
            await service.SeConnecterAsync("bruno", "mdp-b");
            horsLigne = true;
            await marche.ChargerCartesCommand.ExecuteAsync(null);
            await garage.ChargerCommand.ExecuteAsync(null);
            await vente.ChargerCommand.ExecuteAsync(null);

            Assert.Equal("Bruno", session.NomAffiche);
            Assert.Empty(garage.Lignes);
            Assert.Equal("—", garage.ValeurTotale);
            Assert.True(garage.AMessage);                       // seul le message « hors ligne » est affiché
            Assert.DoesNotContain("Ferrari", garage.Message);
            Assert.Empty(vente.Positions);
            Assert.Equal(0, marche.NombreTotal);                // ni la liste, ni le cache d'Alice
            Assert.NotEqual(Textes.Catalogue_HorsLigneCache, marche.Message);
        }

        [Fact]
        public async Task DA29_reponse_de_A_arrivee_apres_la_deconnexion_est_ignoree()
        {
            GarageViewModel garage = new(service, tempsReel, session);
            await service.SeConnecterAsync("alice", "mdp-a");

            // Le garage d'Alice est demandé, mais la réponse tarde…
            TaskCompletionSource feuVert = serveur.Retenir("GET", "portfolio");
            Task chargement = garage.ChargerCommand.ExecuteAsync(null);

            // … pendant ce temps Alice se déconnecte et Bruno se connecte.
            service.Deconnexion();
            await service.SeConnecterAsync("bruno", "mdp-b");

            feuVert.SetResult();   // la réponse (données d'Alice) arrive maintenant
            await chargement;

            Assert.Empty(garage.Lignes);                         // rien d'Alice à l'écran de Bruno
            Assert.False(garage.AMessage);                       // et pas de message d'erreur parasite
            Assert.Equal("Bruno", session.NomAffiche);
            Assert.Equal(10m, session.Solde);
        }

        [Fact]
        public async Task DA29_un_401_de_l_ancienne_session_ne_deconnecte_pas_le_nouveau_compte()
        {
            await service.SeConnecterAsync("alice", "mdp-a");
            int expirations = 0;
            service.SessionExpiree += (_, _) => expirations++;

            TaskCompletionSource feuVert = serveur.Retenir("GET", "transactions?page=1&pageSize=50");
            serveur.Repondre("GET", "transactions?page=1&pageSize=50", 401);
            Task<List<LigneHistorique>> ancienne = service.RecupererHistoriqueAsync();

            service.Deconnexion();
            await service.SeConnecterAsync("bruno", "mdp-b");
            feuVert.SetResult();   // l'ancienne requête reçoit 401 (jeton d'Alice)

            await Assert.ThrowsAsync<SessionChangeeException>(() => ancienne);
            Assert.True(service.EstAuthentifie);                // le jeton de Bruno n'a pas été effacé
            Assert.Equal(0, expirations);                       // Bruno n'est pas renvoyé à l'écran de connexion
            Assert.Equal(1, serveur.Nombre("GET", "transactions?page=1&pageSize=50"));   // pas de rejeu avec le jeton de Bruno
        }

        [Fact]
        public void DA29_vider_la_session_change_la_generation_et_previent_les_ecrans()
        {
            int avant = session.Generation;
            int prevenus = 0;
            session.Videe += (_, _) => prevenus++;

            session.Vider();

            Assert.Equal(avant + 1, session.Generation);
            Assert.Equal(1, prevenus);
        }
    }
}
