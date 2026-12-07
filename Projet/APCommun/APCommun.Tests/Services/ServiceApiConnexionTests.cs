using APCommun.Tests.Outils;

namespace APCommun.Tests.Services
{
    /// <summary>Connexion, session et solde (EF001 à EF004, REC01).</summary>
    public class ServiceApiConnexionTests
    {
        [Fact]
        public async Task EF001_connexion_reussie_jeton_nom_et_solde()
        {
            FauxGestionnaireHttp serveur = new();
            Session session = Fabrique.Session();

            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur, session);

            Assert.True(service.EstAuthentifie);
            Assert.Equal("leo", service.Profil!.Username);
            Assert.Equal(250.50m, service.Profil.Solde);
            // La session (en-tête de chaque page) est mise à jour
            Assert.Equal("Léo", session.NomAffiche);
            Assert.Equal(250.50m, session.Solde);
            // Les requêtes suivantes portent le jeton
            RequeteRecue moi = serveur.Requetes.Single(r => r.Chemin == "auth/me");
            Assert.Equal("Bearer " + Fabrique.JetonTest, moi.Autorisation);
        }

        [Fact]
        public async Task EF001_mauvais_mot_de_passe_message_clair()
        {
            FauxGestionnaireHttp serveur = new();
            serveur.Repondre("POST", "auth/login", 401, "{\"message\":\"Invalid credentials\"}");
            ServiceApi service = Fabrique.Service(serveur);

            Exception e = await Assert.ThrowsAsync<Exception>(() => service.SeConnecterAsync("leo", "faux"));

            Assert.Equal(Textes.Message_IdentifiantsIncorrects, e.Message);
            Assert.False(service.EstAuthentifie);
        }

        [Fact]
        public async Task Serveur_injoignable_a_la_connexion()
        {
            FauxGestionnaireHttp serveur = new();
            serveur.CouperReseau("POST", "auth/login");
            ServiceApi service = Fabrique.Service(serveur);

            Exception e = await Assert.ThrowsAsync<Exception>(() => service.SeConnecterAsync("leo", "secret"));

            Assert.Equal(Textes.Message_ServeurInjoignable, e.Message);
        }

        [Fact]
        public async Task ENF011_le_mot_de_passe_n_est_envoye_qu_a_auth_login()
        {
            FauxGestionnaireHttp serveur = new();
            await Fabrique.ServiceConnecteAsync(serveur);

            Assert.Contains("secret", serveur.Requetes.Single(r => r.Chemin == "auth/login").Corps);
            Assert.DoesNotContain(serveur.Requetes.Where(r => r.Chemin != "auth/login"),
                r => (r.Corps ?? "").Contains("secret"));
        }

        [Fact]
        public async Task EF004_deconnexion_efface_la_session()
        {
            FauxGestionnaireHttp serveur = new();
            Session session = Fabrique.Session();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur, session);
            service.CartesConnues[Guid.NewGuid()] = new Carte();

            service.Deconnexion();

            Assert.False(service.EstAuthentifie);
            Assert.Null(service.Profil);
            Assert.Empty(service.CartesConnues);
            Assert.Null(session.Solde);
            Assert.Equal("", session.NomAffiche);
            // Sans identifiants mémorisés, plus aucune requête authentifiée n'est possible
            Assert.False(await service.AssurerAuthentificationAsync());
        }

        [Fact]
        public async Task EF003_jeton_expire_reconnexion_automatique_une_seule_fois()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            // Le jeton a expiré : le serveur répond 401, puis 200 après la reconnexion
            serveur.Repondre("GET", "portfolio", 401);
            serveur.Repondre("GET", "portfolio", 200, "{\"positions\":[]}");

            List<PositionPortefeuille> positions = await service.RecupererPortefeuilleAsync();

            Assert.Empty(positions);
            Assert.Equal(2, serveur.Nombre("POST", "auth/login"));   // connexion + reconnexion
            Assert.Equal(2, serveur.Nombre("GET", "portfolio"));     // requête rejouée une fois
        }

        [Fact]
        public async Task REC15_renouvellement_refuse_retour_a_la_connexion_signale_une_fois()
        {
            FauxGestionnaireHttp serveur = new();
            serveur.Repondre("POST", "auth/login", 200, "{\"accessToken\":\"" + Fabrique.JetonTest + "\"}");
            serveur.Repondre("POST", "auth/login", 401);   // la reconnexion sera refusée
            serveur.Repondre("GET", "auth/me", 200, "{\"username\":\"leo\",\"balance\":10}");
            ServiceApi service = Fabrique.Service(serveur);
            await service.SeConnecterAsync("leo", "secret");
            int signalements = 0;
            service.SessionExpiree += (_, _) => signalements++;
            serveur.Repondre("GET", "portfolio", 401);

            ApiException e = await Assert.ThrowsAsync<ApiException>(() => service.RecupererPortefeuilleAsync());

            Assert.Equal(401, e.Statut);
            Assert.Equal(1, signalements);                          // App.xaml.cs ramène à la connexion
            Assert.Equal(1, serveur.Nombre("GET", "portfolio"));    // pas de boucle de requêtes (EF003)
        }

        [Fact]
        public async Task EF003_jeton_toujours_refuse_apres_renouvellement_une_seule_relance()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            int signalements = 0;
            service.SessionExpiree += (_, _) => signalements++;
            serveur.Repondre("GET", "portfolio", 401);   // refusé à chaque fois

            await Assert.ThrowsAsync<ApiException>(() => service.RecupererPortefeuilleAsync());

            Assert.Equal(2, serveur.Nombre("GET", "portfolio"));   // requête + une seule relance
            Assert.Equal(1, signalements);
        }

        [Fact]
        public async Task Sans_session_ouverte_pas_de_signalement()
        {
            ServiceApi service = Fabrique.Service(new FauxGestionnaireHttp());
            int signalements = 0;
            service.SessionExpiree += (_, _) => signalements++;

            await Assert.ThrowsAsync<ApiException>(() => service.RecupererPortefeuilleAsync());

            Assert.Equal(0, signalements);   // écran de connexion : rien à signaler
        }

        [Fact]
        public async Task REC01_EF002_session_restauree_depuis_le_stockage_securise()
        {
            FauxGestionnaireHttp serveur = new();
            FauxStockageSecurise stockage = new();
            await Fabrique.ServiceConnecteAsync(serveur, stockage: stockage);
            Assert.Equal(Fabrique.JetonTest, stockage.Valeurs["auth.access"]);   // jeton rangé en stockage sécurisé

            // Relance de l'application : nouveau service, même stockage
            ServiceApi relance = Fabrique.Service(serveur, stockage: stockage);
            bool restauree = await relance.RestaurerSessionAsync();

            Assert.True(restauree);
            Assert.Equal("leo", relance.Profil!.Username);
            Assert.Equal(1, serveur.Nombre("POST", "auth/login"));   // pas de nouvelle saisie du mot de passe
        }

        [Fact]
        public async Task EF004_deconnexion_efface_jetons_et_cache_local()
        {
            FauxGestionnaireHttp serveur = new();
            FauxStockageSecurise stockage = new();
            FauxCache cache = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur, stockage: stockage, cache: cache);
            await cache.SauvegarderAsync("u1", new List<Carte> { Fabrique.Carte() });

            service.Deconnexion();

            Assert.Empty(stockage.Valeurs);
            Assert.Equal(0, cache.NombreDeComptes);
        }

        [Fact]
        public async Task Solde_relu_au_plus_toutes_les_5_secondes()
        {
            FauxGestionnaireHttp serveur = new();
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);

            await service.ActualiserSoldeAsync();   // la connexion vient de lire le solde
            await service.ActualiserSoldeAsync();

            Assert.Equal(1, serveur.Nombre("GET", "auth/me"));
        }
    }

    /// <summary>Session : solde et bandeaux d'état (UX002, UX003).</summary>
    public class SessionTests
    {
        [Fact]
        public void MettreAJour_remplit_nom_et_solde()
        {
            Session s = Fabrique.Session();

            s.MettreAJour(new Moi { Username = "leo", DisplayName = "Léo", Solde = 12.5m });

            Assert.Equal("Léo", s.NomAffiche);
            Assert.Equal("leo", s.Identifiant);
            Assert.Equal("12,5 CRD", s.SoldeAffiche);
            Assert.False(s.ActualisationDue(TimeSpan.FromSeconds(5)));
        }

        [Fact]
        public void Bandeau_hors_ligne_et_temps_reel_interrompu()
        {
            Session s = Fabrique.Session();

            s.MettreAJourConnexion(false, EtatTempsReel.Connecte, true);
            Assert.Equal(Textes.Bandeau_HorsLigne, s.EtatConnexionTexte);

            s.MettreAJourConnexion(true, EtatTempsReel.Reconnexion, true);
            Assert.Equal(Textes.Bandeau_TempsReelInterrompu, s.EtatConnexionTexte);

            s.MettreAJourConnexion(true, EtatTempsReel.Connecte, true);
            Assert.Equal("", s.EtatConnexionTexte);
            Assert.False(s.AEtatConnexion);
        }

        [Fact]
        public void Vider_remet_la_session_a_zero()
        {
            Session s = Fabrique.Session();
            s.MettreAJour(new Moi { Username = "leo", Solde = 10m });

            s.Vider();

            Assert.Equal("—", s.SoldeAffiche);
            Assert.True(s.ActualisationDue(TimeSpan.FromSeconds(5)));
        }
    }
}
