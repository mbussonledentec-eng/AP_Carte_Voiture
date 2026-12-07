using APCommun.Tests.Outils;

namespace APCommun.Tests.Services
{
    /// <summary>Achat sécurisé : RM005 (reçu seulement si confirmé), RM006 (idempotence), EF035.</summary>
    public class ServiceApiAchatTests
    {
        [Fact]
        public async Task Achat_confirme_donne_un_recu()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            serveur.Repondre("POST", "orders/buy", 200,
                "{\"transactionId\":\"T-42\",\"status\":\"completed\",\"price\":49.90}");
            Carte carte = Fabrique.Carte();

            Recu recu = await service.AcheterAsync(Fabrique.Offre("o1", 49.90m), carte, "cle-1");

            Assert.Equal("T-42", recu.Reference);
            Assert.Equal(49.90m, recu.Montant);
            Assert.Equal(carte.NomComplet, recu.NomCarte);
            RequeteRecue achat = serveur.Requetes.Single(r => r.Chemin == "orders/buy");
            Assert.Contains("\"offerId\":\"o1\"", achat.Corps);
        }

        [Fact]
        public async Task RM006_la_cle_d_idempotence_est_envoyee()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            serveur.Repondre("POST", "orders/buy", 200, "{\"transactionId\":\"T-1\",\"status\":\"completed\"}");

            await service.AcheterAsync(Fabrique.Offre(), null, "ma-cle-unique");

            Assert.Equal("ma-cle-unique", serveur.Requetes.Single(r => r.Chemin == "orders/buy").CleIdempotence);
        }

        [Fact]
        public async Task RM006_apres_un_401_la_requete_est_rejouee_avec_la_meme_cle()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            serveur.Repondre("POST", "orders/buy", 401);
            serveur.Repondre("POST", "orders/buy", 200, "{\"transactionId\":\"T-2\",\"status\":\"completed\"}");

            Recu recu = await service.AcheterAsync(Fabrique.Offre(), null, "cle-rejouee");

            List<RequeteRecue> achats = serveur.Requetes.Where(r => r.Chemin == "orders/buy").ToList();
            Assert.Equal(2, achats.Count);
            Assert.All(achats, a => Assert.Equal("cle-rejouee", a.CleIdempotence));
            Assert.Equal("T-2", recu.Reference);
        }

        [Fact]
        public async Task RM005_sans_identifiant_de_transaction_pas_de_recu()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            serveur.Repondre("POST", "orders/buy", 200, "{\"status\":\"completed\"}");

            ApiException e = await Assert.ThrowsAsync<ApiException>(
                () => service.AcheterAsync(Fabrique.Offre(), null, "cle"));

            Assert.Equal(502, e.Statut);
        }

        [Theory]
        [InlineData("failed", 409)]       // refus définitif
        [InlineData("rejected", 409)]
        [InlineData("pending", 502)]      // pas encore confirmé : résultat à vérifier (§7.3)
        [InlineData("bizarre", 502)]      // statut inconnu : jamais de reçu
        public async Task RM005_statut_negatif_ou_non_final_pas_de_recu(string statut, int codeAttendu)
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            serveur.Repondre("POST", "orders/buy", 200, "{\"transactionId\":\"T-3\",\"status\":\"" + statut + "\"}");

            ApiException e = await Assert.ThrowsAsync<ApiException>(
                () => service.AcheterAsync(Fabrique.Offre(), null, "cle"));

            Assert.Equal(codeAttendu, e.Statut);
        }

        [Fact]
        public async Task RM005_statut_absent_pas_de_recu()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            serveur.Repondre("POST", "orders/buy", 200, "{\"transactionId\":\"T-9\"}");

            ApiException e = await Assert.ThrowsAsync<ApiException>(
                () => service.AcheterAsync(Fabrique.Offre(), null, "cle"));

            Assert.Equal(502, e.Statut);
        }

        [Fact]
        public async Task POST_jamais_rejoue_automatiquement_sur_503()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            serveur.Repondre("POST", "orders/buy", 503);

            await Assert.ThrowsAsync<ApiException>(() => service.AcheterAsync(Fabrique.Offre(), null, "cle"));

            Assert.Equal(1, serveur.Nombre("POST", "orders/buy"));   // §7.1 : seule l'idempotence permet de rejouer
        }

        [Fact]
        public async Task Section7_3_achat_retrouve_dans_l_historique()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            Carte carte = Fabrique.Carte("Alpine", "A110");
            DateTime depuis = DateTime.Now.AddMinutes(-1);
            serveur.Repondre("GET", "transactions?page=1&pageSize=50", 200,
                "[{\"id\":\"T-77\",\"type\":\"buy\",\"status\":\"completed\",\"cardName\":\"Alpine A110\",\"price\":50,\"createdAt\":\""
                + DateTime.UtcNow.ToString("o") + "\"}]");

            Recu? recu = await service.VerifierAchatAsync(Fabrique.Offre("o1", 50m), carte, depuis);

            Assert.Equal("T-77", recu!.Reference);
        }

        [Fact]
        public async Task Section7_3_achat_absent_de_l_historique()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            serveur.Repondre("GET", "transactions?page=1&pageSize=50", 200, "[]");

            Recu? recu = await service.VerifierAchatAsync(Fabrique.Offre(), Fabrique.Carte(), DateTime.Now);

            Assert.Null(recu);
        }

        [Fact]
        public async Task EF036_solde_insuffisant_message_de_l_API()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            serveur.Repondre("POST", "orders/buy", 402, "{\"message\":\"Insufficient balance\"}");

            ApiException e = await Assert.ThrowsAsync<ApiException>(
                () => service.AcheterAsync(Fabrique.Offre(), null, "cle"));

            Assert.Equal(402, e.Statut);
            Assert.Equal(Textes.Erreur_SoldeInsuffisant, e.Titre);
        }

        [Fact]
        public async Task Reseau_coupe_pendant_l_achat_resultat_inconnu()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            serveur.CouperReseau("POST", "orders/buy");

            ApiException e = await Assert.ThrowsAsync<ApiException>(
                () => service.AcheterAsync(Fabrique.Offre(), null, "cle"));

            Assert.Equal(0, e.Statut);   // 0 = pas de réponse : l'interface garde la clé pour rejouer
        }

        [Fact]
        public async Task Chaque_creation_POST_a_sa_propre_cle()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            serveur.Repondre("POST", "offers/o1/reservations", 200, "{\"id\":\"r1\"}");
            serveur.Repondre("POST", "offers/o2/reservations", 200, "{\"id\":\"r2\"}");

            await service.ReserverAsync(Fabrique.Offre("o1"));
            await service.ReserverAsync(Fabrique.Offre("o2"));

            List<string?> cles = serveur.Requetes.Where(r => r.Chemin.EndsWith("/reservations"))
                                                 .Select(r => r.CleIdempotence).ToList();
            Assert.All(cles, c => Assert.False(string.IsNullOrEmpty(c)));
            Assert.NotEqual(cles[0], cles[1]);
        }
    }

    /// <summary>Catalogue, cours, offres et portefeuille : lecture des réponses de l'API.</summary>
    public class ServiceApiLectureTests
    {
        private const string PageCartes = @"{
            ""items"": [
                { ""id"": ""11111111-1111-1111-1111-111111111111"", ""brand"": ""Renault"", ""model"": ""Clio"",
                  ""year"": 1991, ""rarity"": ""common"",
                  ""quote"": { ""price"": 12.34, ""change"": -1.5, ""currency"": ""CRD"", ""timestamp"": ""2026-11-30T10:00:00Z"", ""version"": 3 } }
            ],
            ""totalPages"": 4
        }";

        [Fact]
        public async Task EF014_une_page_du_catalogue_avec_le_cours()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            serveur.Repondre("GET", "cards?page=2&pageSize=20", 200, PageCartes);

            var (cartes, totalPages) = await service.RecupererPageCartesAsync(2);

            Assert.Equal(4, totalPages);
            Carte clio = Assert.Single(cartes);
            Assert.Equal(12.34m, clio.Prix);
            Assert.Equal(-1.5m, clio.Cours!.Variation);
            Assert.True(service.CartesConnues.ContainsKey(clio.Id));   // gardée pour les listes déroulantes
        }

        [Fact]
        public async Task Le_catalogue_exige_d_etre_connecte()
        {
            ServiceApi service = Fabrique.Service(new FauxGestionnaireHttp());

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.RecupererPageCartesAsync(1));
        }

        [Fact]
        public async Task Reponse_incoherente_du_catalogue_refusee()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            serveur.Repondre("GET", "cards?page=1&pageSize=20", 200, "{\"items\":[]}");   // totalPages absent

            await Assert.ThrowsAsync<Newtonsoft.Json.JsonSerializationException>(() => service.RecupererPageCartesAsync(1));
        }

        [Fact]
        public async Task EF021_le_cours_seul_est_relu()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            Guid id = Guid.NewGuid();
            serveur.Repondre("GET", $"cards/{id}", 200,
                "{\"id\":\"" + id + "\",\"quote\":{\"price\":99.99,\"change\":2.5,\"version\":7}}");

            CoursCarte? cours = await service.RecupererCoursAsync(id);

            Assert.Equal(99.99m, cours!.Prix);
            Assert.Equal(7, cours.Version);
        }

        [Fact]
        public async Task EF024_offres_triees_par_prix_et_vendeur_lu()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            Carte carte = Fabrique.Carte();
            serveur.Repondre("GET", $"cards/{carte.Id}/offers", 200, @"[
                { ""id"": ""cher"", ""price"": 80, ""seller"": { ""id"": ""u9"", ""username"": ""bob"", ""displayName"": ""Bob"" } },
                { ""id"": ""pascher"", ""price"": 45.5, ""sellerName"": ""Alice"" },
                { ""id"": ""gratuit"", ""price"": 0 }
            ]");

            List<Offre> offres = await service.RecupererOffresAsync(carte);

            Assert.Equal(new[] { "pascher", "cher" }, offres.Select(o => o.Id));   // prix 0 ignoré
            Assert.Equal("Bob", offres[1].Vendeur);
            Assert.Equal("u9", offres[1].VendeurId);
            Assert.Equal("Alice", offres[0].Vendeur);
        }

        [Fact]
        public async Task EF050_portefeuille_lu_avec_quantite_et_cout()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            serveur.Repondre("GET", "portfolio", 200, @"{ ""positions"": [
                { ""copyId"": ""c1"", ""quantity"": 2, ""purchasePrice"": 30,
                  ""card"": { ""id"": ""22222222-2222-2222-2222-222222222222"", ""brand"": ""Fiat"", ""model"": ""500"",
                              ""quote"": { ""price"": 20 } } }
            ] }");

            List<PositionPortefeuille> positions = await service.RecupererPortefeuilleAsync();

            PositionPortefeuille p = Assert.Single(positions);
            Assert.Equal("c1", p.Id);
            Assert.Equal(2, p.Quantite);
            Assert.Equal(30m, p.CoutAcquisition);
            Assert.Equal(20m, p.Carte.Prix);
        }

        [Theory]
        [InlineData(400, 1)]
        [InlineData(403, 1)]
        [InlineData(404, 1)]
        [InlineData(409, 1)]
        [InlineData(422, 1)]
        [InlineData(429, 3)]   // erreur passagère : une lecture est relue jusqu'à 3 fois (§7.1)
        [InlineData(500, 1)]
        [InlineData(503, 3)]
        public async Task Section14_2_chaque_code_d_erreur_donne_un_message_utile(int code, int essais)
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            serveur.Repondre("GET", "portfolio", code, "{\"code\":\"X\",\"correlationId\":\"c-1\"}");

            ApiException e = await Assert.ThrowsAsync<ApiException>(() => service.RecupererPortefeuilleAsync());

            Assert.Equal(code, e.Statut);
            Assert.False(string.IsNullOrWhiteSpace(e.Titre));
            Assert.False(string.IsNullOrWhiteSpace(e.Reprise));      // une action de reprise est proposée
            Assert.Equal(essais, serveur.Nombre("GET", "portfolio"));
        }

        [Fact]
        public async Task Delai_depasse_ApiException_sans_reponse()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            serveur.DepasserDelai("GET", "portfolio");

            ApiException e = await Assert.ThrowsAsync<ApiException>(() => service.RecupererPortefeuilleAsync());

            Assert.Equal(0, e.Statut);
            Assert.Equal(Textes.Erreur_ConnexionImpossible, e.Titre);
        }

        [Fact]
        public async Task Erreur_serveur_traduite_en_ApiException()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            serveur.Repondre("GET", "portfolio", 500, "{\"message\":\"Boom\"}");

            ApiException e = await Assert.ThrowsAsync<ApiException>(() => service.RecupererPortefeuilleAsync());

            Assert.Equal(500, e.Statut);
            Assert.Equal(Textes.Erreur_Serveur, e.Titre);
            Assert.DoesNotContain("Boom", e.Message);   // §12 : le détail interne du serveur n'est pas montré
        }

        [Fact]
        public async Task Lecture_rejouee_apres_une_erreur_passagere()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            serveur.Repondre("GET", "portfolio", 503);
            serveur.Repondre("GET", "portfolio", 200, "{\"positions\":[]}");

            List<PositionPortefeuille> positions = await service.RecupererPortefeuilleAsync();

            Assert.Empty(positions);
            Assert.Equal(2, serveur.Nombre("GET", "portfolio"));
        }

        [Fact]
        public async Task Annexe_A_le_code_metier_choisit_le_message_et_la_reprise()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            serveur.Repondre("POST", "orders/buy", 409,
                "{\"code\":\"OFFER_NOT_AVAILABLE\",\"message\":\"internal detail\",\"correlationId\":\"abc123\",\"errors\":[]}");

            ApiException e = await Assert.ThrowsAsync<ApiException>(
                () => service.AcheterAsync(Fabrique.Offre(), null, "cle"));

            Assert.Equal("OFFER_NOT_AVAILABLE", e.Code);
            Assert.Equal("abc123", e.CorrelationId);
            Assert.Equal("Offre indisponible", e.Titre);
            Assert.DoesNotContain("internal detail", e.Message);
            Assert.Equal(CatalogueErreurs.Chercher("OFFER_NOT_AVAILABLE")!.Reprise, e.Reprise);
        }

        [Fact]
        public async Task Erreurs_de_validation_lues_champ_par_champ()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            serveur.Repondre("POST", "offers", 422,
                "{\"code\":\"VALIDATION_ERROR\",\"errors\":{\"price\":[\"Le prix doit être positif.\"]}}");

            ApiException e = await Assert.ThrowsAsync<ApiException>(() => service.CreerOffreAsync(
                new PositionPortefeuille { Id = "c1", Carte = Fabrique.Carte(), Quantite = 1 }, 5m));

            Assert.Equal("Saisie invalide", e.Titre);
            Assert.Contains("Le prix doit être positif.", e.Erreurs);
        }

        [Fact]
        public async Task ENF008_chaque_requete_porte_un_identifiant_de_correlation()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            serveur.Repondre("GET", "portfolio", 200, "{\"positions\":[]}");

            await service.RecupererPortefeuilleAsync();

            Assert.False(string.IsNullOrEmpty(serveur.Requetes.Last(r => r.Chemin == "portfolio").Correlation));
        }
    }
}
