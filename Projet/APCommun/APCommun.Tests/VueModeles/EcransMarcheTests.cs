using APCommun.Tests.Outils;
using APCommun.VueModels;

namespace APCommun.Tests.VueModeles
{
    /// <summary>
    /// Marché (EF010 à EF015, EF021, REC02, REC14). Données de test du §14.2 :
    /// 5 marques, 8 modèles, 4 raretés, réparties sur 2 pages de l'API.
    /// </summary>
    public class CarteListeViewModelTests
    {
        private readonly FauxAuthentification auth = new();
        private readonly FauxCatalogue catalogue = new();
        private readonly FauxTempsReel tempsReel = new();
        private readonly FauxCache cache = new();
        private readonly CarteListeViewModel vm;

        private static Carte C(string marque, string modele, string rarete, decimal prix)
        {
            Carte c = Fabrique.Carte(marque, modele, prix);
            c.Rarete = rarete;
            return c;
        }

        public CarteListeViewModelTests()
        {
            catalogue.Pages.Add(new List<Carte>
            {
                C("Peugeot", "205 GTI", "common", 40m),
                C("Peugeot", "406 Coupé", "rare", 60m),
                C("Renault", "Clio Williams", "rare", 55m),
                C("Alpine", "A110", "legendary", 300m),
            });
            catalogue.Pages.Add(new List<Carte>
            {
                C("Ferrari", "F40", "legendary", 900m),
                C("Ferrari", "Testarossa", "epic", 500m),
                C("Citroën", "DS", "epic", 200m),
                C("Citroën", "2CV", "common", 20m),
            });
            vm = new CarteListeViewModel(auth, catalogue, tempsReel, cache, Fabrique.Session());
        }

        [Fact]
        public async Task EF014_toutes_les_pages_sont_chargees_sans_doublon()
        {
            await vm.ChargerCartesCommand.ExecuteAsync(null);

            Assert.Equal(new[] { 1, 2 }, catalogue.PagesDemandees);
            Assert.Equal(8, vm.NombreTotal);
            Assert.Equal(8, vm.Cartes.Select(c => c.Id).Distinct().Count());
            Assert.Equal("8 cartes", vm.Resume);
        }

        [Fact]
        public async Task EF012_filtres_combinables_et_reinitialisables()
        {
            await vm.ChargerCartesCommand.ExecuteAsync(null);

            vm.MarqueSelectionnee = "Ferrari";
            Assert.Equal(2, vm.Cartes.Count);
            Assert.Equal(new[] { "Tous les modèles", "F40", "Testarossa" }, vm.Modeles);   // modèles de la marque

            vm.RareteSelectionnee = "Légendaire";
            Assert.Equal("Ferrari F40", Assert.Single(vm.Cartes).NomComplet);
            Assert.Equal("1 carte sur 8", vm.Resume);                                    // filtre actif visible

            vm.ReinitialiserCommand.Execute(null);
            Assert.Equal(8, vm.Cartes.Count);
        }

        [Theory]
        [InlineData("citroen", 2)]   // sans accent ni majuscule
        [InlineData("FERRARI", 2)]
        [InlineData("2cv", 1)]
        [InlineData("légendaire", 2)]
        [InlineData("1986", 8)]      // année
        public async Task EF011_recherche_sur_marque_modele_rarete(string texte, int attendu)
        {
            await vm.ChargerCartesCommand.ExecuteAsync(null);

            vm.Recherche = texte;

            Assert.Equal(attendu, vm.Cartes.Count);
        }

        [Theory]
        [InlineData("Cours : croissant", "Citroën 2CV")]
        [InlineData("Cours : décroissant", "Ferrari F40")]
        [InlineData("Nom : A → Z", "Alpine A110")]
        [InlineData("Rareté : rare d'abord", "Ferrari F40")]
        [InlineData("Rareté : commune d'abord", "Citroën 2CV")]
        public async Task EF013_tri_par_cours_rarete_et_nom(string tri, string premiere)
        {
            await vm.ChargerCartesCommand.ExecuteAsync(null);

            vm.TriSelectionne = tri;

            Assert.Equal(premiere, vm.Cartes[0].NomComplet);
        }

        [Fact]
        public async Task EF014_affichage_progressif_par_lots_de_20()
        {
            catalogue.Pages.Clear();
            catalogue.Pages.Add(Enumerable.Range(1, 25).Select(i => C("Fiat", "500 n°" + i, "common", i)).ToList());
            await vm.ChargerCartesCommand.ExecuteAsync(null);
            Assert.Equal(20, vm.Cartes.Count);

            vm.ChargerPlusCommand.Execute(null);
            vm.ChargerPlusCommand.Execute(null);   // rien de plus à ajouter : pas de doublon

            Assert.Equal(25, vm.Cartes.Count);
            Assert.Equal(25, vm.Cartes.Select(c => c.Id).Distinct().Count());
        }

        [Fact]
        public async Task REC14_coupure_pendant_le_chargement_puis_reprise_sans_doublon()
        {
            catalogue.PageEnErreur = 2;
            await vm.ChargerCartesCommand.ExecuteAsync(null);

            Assert.Equal(4, vm.NombreTotal);            // la page 1 reste affichée
            Assert.True(vm.AMessage);                   // l'erreur est expliquée

            catalogue.PageEnErreur = 0;                 // réseau rétabli
            await vm.ChargerCartesCommand.ExecuteAsync(null);

            Assert.Equal(8, vm.NombreTotal);
            Assert.False(vm.AMessage);
            Assert.Equal(8, vm.Cartes.Select(c => c.Id).Distinct().Count());
        }

        [Fact]
        public async Task Section2_1_hors_ligne_le_catalogue_enregistre_est_affiche()
        {
            await vm.ChargerCartesCommand.ExecuteAsync(null);   // 1er lancement : la liste est enregistrée
            Assert.Equal(1, cache.NombreDeComptes);

            // Relance de l'appli sans réseau : la page 1 échoue
            FauxCatalogue horsLigne = new() { PageEnErreur = 1 };
            CarteListeViewModel relance = new CarteListeViewModel(auth, horsLigne, tempsReel, cache, Fabrique.Session());
            await relance.ChargerCartesCommand.ExecuteAsync(null);

            Assert.Equal(8, relance.NombreTotal);
            Assert.Equal(Textes.Catalogue_HorsLigneCache, relance.Message);   // signalé comme hors ligne (UX002)
        }

        [Fact]
        public async Task EF004_le_cache_d_un_autre_compte_n_est_pas_lu()
        {
            await vm.ChargerCartesCommand.ExecuteAsync(null);   // enregistré pour « leo »
            FauxAuthentification autre = new() { Profil = new Moi { Id = "u2", Username = "bob" } };
            CarteListeViewModel vmBob = new CarteListeViewModel(autre, new FauxCatalogue { PageEnErreur = 1 }, tempsReel, cache, Fabrique.Session());

            await vmBob.ChargerCartesCommand.ExecuteAsync(null);

            Assert.Equal(0, vmBob.NombreTotal);
        }

        [Fact]
        public async Task EF015_etat_vide()
        {
            catalogue.Pages.Clear();

            await vm.ChargerCartesCommand.ExecuteAsync(null);

            Assert.Empty(vm.Cartes);
            Assert.Equal("Aucune carte trouvée.", vm.Message);
        }

        [Fact]
        public async Task EF015_recherche_sans_resultat_puis_filtres_effaces()
        {
            await vm.ChargerCartesCommand.ExecuteAsync(null);

            vm.Recherche = "zzz";
            Assert.Empty(vm.Cartes);
            Assert.Equal("0 carte sur 8", vm.Resume);

            vm.ReinitialiserCommand.Execute(null);
            Assert.Equal(8, vm.Cartes.Count);
        }

        [Fact]
        public async Task EF021_cours_mis_a_jour_dans_la_liste_puis_desabonnement()
        {
            await vm.ChargerCartesCommand.ExecuteAsync(null);
            Carte f40 = vm.Cartes.First(c => c.Modele == "F40");
            vm.Activer();

            tempsReel.EnvoyerCours(new CoursRecu { CarteId = f40.Id, Prix = 950m, Version = 2, Horodatage = DateTimeOffset.UtcNow });
            Assert.Equal(950m, f40.Prix);

            vm.Desactiver();
            Assert.Equal(0, tempsReel.AbonnesCours);   // ENF010
        }
    }

    /// <summary>Vente (EF031, EF032, UX006).</summary>
    public class VenteViewModelTests
    {
        private readonly FauxTransactions transactions = new();
        private readonly FauxDialogue dialogue = new();
        private readonly VenteViewModel vm;
        private readonly PositionPortefeuille golf =
            new PositionPortefeuille { Id = "c1", Carte = Fabrique.Carte("Volkswagen", "Golf GTI", 50m), Quantite = 1 };

        public VenteViewModelTests()
        {
            transactions.Portefeuille = new List<PositionPortefeuille> { golf };
            vm = new VenteViewModel(transactions, dialogue, Fabrique.Session());
        }

        [Theory]
        [InlineData("")]
        [InlineData("abc")]
        [InlineData("0")]
        [InlineData("-3")]
        public async Task EF031_prix_invalide_refuse_avant_envoi(string prix)
        {
            await vm.ChargerCommand.ExecuteAsync(null);
            vm.PositionChoisie = vm.Positions[0];
            vm.PrixTexte = prix;

            await vm.EnregistrerCommand.ExecuteAsync(null);

            Assert.Empty(transactions.OffresEnvoyees);
            Assert.Contains("prix", vm.Message);
        }

        [Fact]
        public async Task EF031_carte_obligatoire()
        {
            await vm.ChargerCommand.ExecuteAsync(null);
            vm.PrixTexte = "45";

            await vm.EnregistrerCommand.ExecuteAsync(null);

            Assert.Empty(transactions.OffresEnvoyees);
            Assert.Equal("Choisissez d'abord une carte à vendre.", vm.Message);
        }

        [Fact]
        public async Task UX006_recapitulatif_refuse_rien_n_est_publie()
        {
            dialogue.Reponse = false;   // l'utilisateur répond « Annuler »
            await vm.ChargerCommand.ExecuteAsync(null);
            vm.PositionChoisie = vm.Positions[0];
            vm.PrixTexte = "45,5";

            await vm.EnregistrerCommand.ExecuteAsync(null);

            string recapitulatif = Assert.Single(dialogue.Messages);
            Assert.Contains("Volkswagen Golf GTI", recapitulatif);
            Assert.Contains("45,5 €", recapitulatif);
            Assert.Empty(transactions.OffresEnvoyees);
        }

        [Fact]
        public async Task EF031_offre_publiee_apres_confirmation()
        {
            await vm.ChargerCommand.ExecuteAsync(null);
            vm.PositionChoisie = vm.Positions[0];
            vm.PrixTexte = "45,5";

            await vm.EnregistrerCommand.ExecuteAsync(null);

            Assert.Equal(("Volkswagen Golf GTI", 45.5m), Assert.Single(transactions.OffresEnvoyees));
            Assert.Equal("Offre publiée sur le marché.", vm.Message);
            Assert.Null(vm.PositionChoisie);   // formulaire remis à zéro
        }

        [Fact]
        public async Task EF032_modifier_le_prix_d_une_offre()
        {
            await vm.ChargerCommand.ExecuteAsync(null);
            vm.Modifier(new Offre { Id = "o1", NomCarte = "Volkswagen Golf GTI", Prix = 60m, Devise = "EUR" });
            vm.PrixTexte = "70";

            await vm.EnregistrerCommand.ExecuteAsync(null);

            Assert.StartsWith("Modifier l'offre", Assert.Single(dialogue.Messages));
            Assert.Equal(("Volkswagen Golf GTI", 70m), Assert.Single(transactions.OffresEnvoyees));
            Assert.Equal("Offre modifiée.", vm.Message);
        }
    }

    /// <summary>Ordres automatiques (EF040 à EF044, RM007, REC09, REC10).</summary>
    public class OrdresViewModelTests
    {
        private readonly FauxAuthentification auth = new();
        private readonly FauxCatalogue catalogue = new();
        private readonly FauxTransactions transactions = new();
        private readonly FauxOrdres ordres = new();
        private readonly FauxTempsReel tempsReel = new();
        private readonly FauxDialogue dialogue = new();
        private readonly OrdresViewModel vm;
        private readonly Carte clio = Fabrique.Carte("Renault", "Clio Williams", 55m);

        public OrdresViewModelTests()
        {
            catalogue.CartesConnues[clio.Id] = clio;
            transactions.Portefeuille = new List<PositionPortefeuille>
            {
                new PositionPortefeuille { Id = "c1", Carte = clio, Quantite = 1 }
            };
            vm = new OrdresViewModel(auth, catalogue, transactions, ordres, tempsReel, new HorlogeSysteme(), dialogue, Fabrique.Session());
        }

        [Theory]
        [InlineData("")]
        [InlineData("abc")]
        [InlineData("0")]
        public async Task EF040_seuil_invalide_refuse(string seuil)
        {
            await vm.ChargerCommand.ExecuteAsync(null);
            vm.CarteChoisie = clio;
            vm.SeuilTexte = seuil;

            await vm.EnregistrerCommand.ExecuteAsync(null);

            Assert.Empty(ordres.Crees);
            Assert.Contains("seuil", vm.Message);
        }

        [Fact]
        public async Task EF040_expiration_passee_refusee()
        {
            await vm.ChargerCommand.ExecuteAsync(null);
            vm.CarteChoisie = clio;
            vm.SeuilTexte = "40";
            vm.DateExpiration = DateTime.Today.AddDays(-1);

            await vm.EnregistrerCommand.ExecuteAsync(null);

            Assert.Empty(ordres.Crees);
        }

        [Fact]
        public async Task EF040_ordre_d_achat_cree()
        {
            await vm.ChargerCommand.ExecuteAsync(null);
            vm.CarteChoisie = clio;
            vm.SeuilTexte = "40";

            await vm.EnregistrerCommand.ExecuteAsync(null);

            var cree = Assert.Single(ordres.Crees);
            Assert.True(cree.Achat);
            Assert.Equal(40m, cree.Seuil);
            Assert.Equal("Ordre créé.", vm.Message);
        }

        [Fact]
        public async Task EF041_ordre_de_vente_sur_un_exemplaire_possede()
        {
            await vm.ChargerCommand.ExecuteAsync(null);
            vm.TypeChoisi = vm.Types[1];   // Vente automatique
            vm.SeuilTexte = "80";

            await vm.EnregistrerCommand.ExecuteAsync(null);
            Assert.Equal("Choisissez l'exemplaire à vendre.", vm.Message);

            vm.ExemplaireChoisi = vm.Exemplaires[0];
            await vm.EnregistrerCommand.ExecuteAsync(null);

            var cree = Assert.Single(ordres.Crees);
            Assert.False(cree.Achat);
            Assert.Same(clio, cree.Carte);
        }

        [Fact]
        public async Task REC10_annuler_un_ordre_deja_execute_pas_de_faux_succes()
        {
            OrdreAuto ordre = new OrdreAuto { Id = "c9", EstAchat = true, Seuil = 40m, Statut = "active" };
            ordres.Ordres = new List<OrdreAuto> { ordre };
            await vm.ChargerCommand.ExecuteAsync(null);
            // Le serveur l'a exécuté entre-temps et refuse l'annulation
            ordres.Ordres = new List<OrdreAuto> { new OrdreAuto { Id = "c9", EstAchat = true, Seuil = 40m, Statut = "executed" } };
            ordres.ErreurAnnulation = new ApiException(409, "Order already executed");

            await vm.AnnulerOrdreAsync(ordre);

            Assert.Contains("n'est plus annulable", vm.Message);
            Assert.DoesNotContain("Ordre annulé", vm.Message);
            Assert.Equal("Exécuté", vm.Ordres[0].StatutLibelle);   // état réel relu
        }

        [Fact]
        public async Task UX006_annulation_refusee_dans_le_recapitulatif()
        {
            OrdreAuto ordre = new OrdreAuto { Id = "c9", EstAchat = true, Seuil = 40m, Statut = "active", NomCarte = "Renault Clio Williams" };
            ordres.Ordres = new List<OrdreAuto> { ordre };
            await vm.ChargerCommand.ExecuteAsync(null);
            dialogue.Reponse = false;

            await vm.AnnulerOrdreAsync(ordre);

            Assert.Equal(0, ordres.AppelsAnnulation);
            Assert.Contains("Renault Clio Williams", Assert.Single(dialogue.Messages));
        }

        [Theory]
        [InlineData("0")]
        [InlineData("100")]
        [InlineData("deux")]
        public async Task EF040_quantite_entre_1_et_99(string quantite)
        {
            await vm.ChargerCommand.ExecuteAsync(null);
            vm.CarteChoisie = clio;
            vm.SeuilTexte = "40";
            vm.QuantiteTexte = quantite;

            await vm.EnregistrerCommand.ExecuteAsync(null);

            Assert.Empty(ordres.Crees);
            Assert.Contains("quantité", vm.Message);
        }

        [Fact]
        public async Task EF040_quantite_transmise()
        {
            await vm.ChargerCommand.ExecuteAsync(null);
            vm.CarteChoisie = clio;
            vm.SeuilTexte = "40";
            vm.QuantiteTexte = "3";

            await vm.EnregistrerCommand.ExecuteAsync(null);

            Assert.Equal(3, Assert.Single(ordres.Crees).Quantite);
        }

        [Fact]
        public async Task EF043_annulation_acceptee()
        {
            OrdreAuto ordre = new OrdreAuto { Id = "c9", EstAchat = true, Seuil = 40m, Statut = "active" };
            ordres.Ordres = new List<OrdreAuto> { ordre };
            await vm.ChargerCommand.ExecuteAsync(null);

            await vm.AnnulerOrdreAsync(ordre);

            Assert.Equal("Ordre annulé.", vm.Message);
            Assert.Equal("Annulé", vm.Ordres[0].StatutLibelle);
        }

        [Fact]
        public async Task REC09_EF044_ordre_execute_la_liste_est_relue()
        {
            await vm.ChargerCommand.ExecuteAsync(null);
            int avant = ordres.AppelsLecture;
            vm.Activer();

            tempsReel.EnvoyerOrdreExecute(new OrdreExecute { OrdreId = "c9", Statut = "executed" });
            await Attente.JusquA(() => ordres.AppelsLecture == avant + 1);

            vm.Desactiver();
            tempsReel.EnvoyerOrdreExecute(new OrdreExecute { OrdreId = "c10" });
            await Task.Delay(50);
            Assert.Equal(avant + 1, ordres.AppelsLecture);
        }
    }

    /// <summary>Cadeau (EF060, EF061, RM006, RM009, REC12, REC13).</summary>
    public class CadeauViewModelTests
    {
        private readonly FauxAuthentification auth = new();
        private readonly FauxTransactions transactions = new();
        private readonly FauxActivite activite = new();
        private readonly CadeauViewModel vm;

        public CadeauViewModelTests()
        {
            transactions.Portefeuille = new List<PositionPortefeuille>
            {
                new PositionPortefeuille { Id = "c1", Carte = Fabrique.Carte("Alpine", "A110", 300m), Quantite = 1 }
            };
            vm = new CadeauViewModel(auth, transactions, activite);
        }

        private async Task PreparerAsync(string destinataire)
        {
            await vm.ChargerCommand.ExecuteAsync(null);
            vm.PositionChoisie = vm.Positions[0];
            vm.Destinataire = destinataire;
        }

        [Fact]
        public async Task EF060_carte_et_beneficiaire_obligatoires()
        {
            await vm.ChargerCommand.ExecuteAsync(null);
            vm.DemanderConfirmationCommand.Execute(null);
            Assert.Equal("Choisissez la carte à offrir.", vm.Message);

            vm.PositionChoisie = vm.Positions[0];
            vm.DemanderConfirmationCommand.Execute(null);
            Assert.Equal("Saisissez l'identifiant du bénéficiaire.", vm.Message);
            Assert.False(vm.EnConfirmation);
        }

        [Fact]
        public async Task On_ne_peut_pas_s_offrir_une_carte()
        {
            await PreparerAsync("LEO");

            vm.DemanderConfirmationCommand.Execute(null);

            Assert.False(vm.EnConfirmation);
            Assert.Empty(activite.Cadeaux);
        }

        [Fact]
        public async Task EF060_UX006_recapitulatif_nomme_la_carte_et_le_beneficiaire()
        {
            await PreparerAsync(" bob ");

            vm.DemanderConfirmationCommand.Execute(null);

            Assert.True(vm.EnConfirmation);
            Assert.Contains("Alpine A110", vm.ConfirmationTexte);
            Assert.Contains("@bob", vm.ConfirmationTexte);
            Assert.Empty(activite.Cadeaux);   // rien n'est envoyé avant la confirmation
        }

        [Fact]
        public async Task REC12_transfert_reussi()
        {
            await PreparerAsync("bob");
            vm.DemanderConfirmationCommand.Execute(null);

            await vm.ConfirmerCommand.ExecuteAsync(null);

            Assert.Equal("bob", Assert.Single(activite.Cadeaux).Destinataire);
            Assert.Contains("a été offerte à @bob", vm.Message);
            Assert.False(vm.EnConfirmation);
            Assert.Null(vm.PositionChoisie);
        }

        [Fact]
        public async Task EF061_REC13_carte_engagee_refus_explique()
        {
            await PreparerAsync("bob");
            activite.ErreursCadeau.Enqueue(new ApiException(409, "Copy is listed"));
            vm.DemanderConfirmationCommand.Execute(null);

            await vm.ConfirmerCommand.ExecuteAsync(null);

            Assert.Contains("engagée dans une vente, une réservation ou un ordre", vm.Message);
        }

        [Fact]
        public async Task Beneficiaire_inconnu()
        {
            await PreparerAsync("personne");
            activite.ErreursCadeau.Enqueue(new ApiException(404, "User not found"));
            vm.DemanderConfirmationCommand.Execute(null);

            await vm.ConfirmerCommand.ExecuteAsync(null);

            Assert.Contains("Bénéficiaire introuvable", vm.Message);
        }

        [Fact]
        public async Task RM006_reponse_inconnue_meme_cle_au_nouvel_essai()
        {
            await PreparerAsync("bob");
            activite.ErreursCadeau.Enqueue(new ApiException(503, "Unavailable"));

            vm.DemanderConfirmationCommand.Execute(null);
            await vm.ConfirmerCommand.ExecuteAsync(null);   // résultat inconnu
            vm.DemanderConfirmationCommand.Execute(null);
            await vm.ConfirmerCommand.ExecuteAsync(null);   // nouvel essai

            Assert.Equal(2, activite.Cadeaux.Count);
            Assert.Equal(activite.Cadeaux[0].Cle, activite.Cadeaux[1].Cle);
        }

        [Fact]
        public async Task Refus_du_serveur_la_tentative_suivante_a_une_nouvelle_cle()
        {
            await PreparerAsync("bob");
            activite.ErreursCadeau.Enqueue(new ApiException(409, "Copy is listed"));

            vm.DemanderConfirmationCommand.Execute(null);
            await vm.ConfirmerCommand.ExecuteAsync(null);
            vm.DemanderConfirmationCommand.Execute(null);
            await vm.ConfirmerCommand.ExecuteAsync(null);

            Assert.NotEqual(activite.Cadeaux[0].Cle, activite.Cadeaux[1].Cle);
        }
    }
}
