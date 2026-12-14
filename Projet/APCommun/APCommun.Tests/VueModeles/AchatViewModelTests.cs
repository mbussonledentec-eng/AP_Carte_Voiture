using APCommun.Tests.Outils;
using APCommun.VueModels;

namespace APCommun.Tests.VueModeles
{
    /// <summary>
    /// Parcours d'achat (EF030, EF033, EF035, EF036, RM005, RM006, section 7.3) testé sans serveur :
    /// les services sont remplacés par des doubles (Outils/FauxServices.cs).
    /// </summary>
    public class AchatViewModelTests
    {
        private readonly FauxAuthentification auth = new();
        private readonly FauxCatalogue catalogue = new();
        private readonly FauxTransactions transactions = new();
        private readonly FauxNavigation navigation = new();
        private readonly AchatViewModel vm;

        public AchatViewModelTests()
        {
            vm = new AchatViewModel(auth, catalogue, transactions, navigation)
            {
                Carte = Fabrique.Carte(),
                DelaiRejeu = TimeSpan.Zero   // pas d'attente avant le rejeu automatique pendant les tests
            };
        }

        /// <summary>Ouvre l'écran avec ces offres puis choisit la première.</summary>
        private async Task ChoisirPremiereOffreAsync(params Offre[] offres)
        {
            catalogue.OffresSuccessives.Enqueue(offres.ToList());
            await vm.ChargerCommand.ExecuteAsync(null);
            vm.Choisir(vm.Offres[0]);
        }

        [Fact]
        public async Task Achat_reussi_affiche_le_recu()
        {
            await ChoisirPremiereOffreAsync(Fabrique.Offre("o1", 50m));
            Assert.True(vm.EtapeConfirmation);

            await vm.ConfirmerAchatCommand.ExecuteAsync(null);

            Assert.True(vm.EtapeRecu);
            Assert.Equal("T-1", vm.Recu!.Reference);
            Assert.Single(transactions.ClesRecues);
        }

        [Fact]
        public async Task Offre_vendue_entre_temps_pas_d_achat()
        {
            catalogue.OffresSuccessives.Enqueue(new List<Offre> { Fabrique.Offre("o1", 50m) });
            catalogue.OffresSuccessives.Enqueue(new List<Offre>());   // relecture avant paiement : elle a disparu
            await vm.ChargerCommand.ExecuteAsync(null);
            vm.Choisir(vm.Offres[0]);

            await vm.ConfirmerAchatCommand.ExecuteAsync(null);

            Assert.True(vm.EtapeErreur);
            Assert.StartsWith(Textes.Achat_OffreDisparue, vm.ErreurDetail);
            Assert.Contains(CatalogueErreurs.RepriseParStatut(409), vm.ErreurDetail);   // action de reprise
            Assert.Empty(transactions.ClesRecues);   // aucun paiement envoyé
        }

        [Fact]
        public async Task Prix_change_entre_temps_l_utilisateur_doit_reconfirmer()
        {
            catalogue.OffresSuccessives.Enqueue(new List<Offre> { Fabrique.Offre("o1", 50m) });
            catalogue.OffresSuccessives.Enqueue(new List<Offre> { Fabrique.Offre("o1", 65m) });
            await vm.ChargerCommand.ExecuteAsync(null);
            vm.Choisir(vm.Offres[0]);

            await vm.ConfirmerAchatCommand.ExecuteAsync(null);

            Assert.True(vm.EtapeErreur);
            Assert.Equal(65m, vm.OffreChoisie!.Prix);   // le nouveau prix est montré
            Assert.Empty(transactions.ClesRecues);
        }

        [Fact]
        public async Task DA27_reponse_perdue_rejouee_automatiquement_avec_la_meme_cle()
        {
            await ChoisirPremiereOffreAsync(Fabrique.Offre("o1", 50m));
            transactions.ErreursAchat.Enqueue(new ApiException(503, "Service indisponible"));

            await vm.ConfirmerAchatCommand.ExecuteAsync(null);   // 1re demande perdue, rejeu automatique réussi

            Assert.True(vm.EtapeRecu);
            Assert.Equal("T-1", vm.Recu!.Reference);         // reçu renvoyé par le serveur, pas reconstitué
            Assert.Equal(2, transactions.ClesRecues.Count);
            Assert.Equal(transactions.ClesRecues[0], transactions.ClesRecues[1]);   // pas de double achat possible
        }

        [Fact]
        public async Task DA27_toujours_sans_reponse_la_cle_est_gardee_pour_le_nouvel_essai()
        {
            await ChoisirPremiereOffreAsync(Fabrique.Offre("o1", 50m));
            transactions.ErreursAchat.Enqueue(new ApiException(0, "Le serveur ne répond pas."));
            transactions.ErreursAchat.Enqueue(new ApiException(0, "Le serveur ne répond pas."));

            await vm.ConfirmerAchatCommand.ExecuteAsync(null);   // demande + rejeu : aucune réponse

            Assert.True(vm.EtapeErreur);
            Assert.StartsWith(Textes.Achat_ResultatInconnu, vm.ErreurDetail);
            Assert.Null(vm.Recu);                                // aucun reçu deviné

            await vm.ReessayerCommand.ExecuteAsync(null);
            await vm.ConfirmerAchatCommand.ExecuteAsync(null);   // l'utilisateur relance : même demande

            Assert.True(vm.EtapeRecu);
            Assert.Equal(3, transactions.ClesRecues.Count);
            Assert.Single(transactions.ClesRecues.Distinct());   // une seule intention, une seule clé
        }

        [Fact]
        public async Task DA27_refus_apres_une_reponse_perdue_n_affirme_rien()
        {
            await ChoisirPremiereOffreAsync(Fabrique.Offre("o1", 50m));
            transactions.ErreursAchat.Enqueue(new ApiException(0, "Le serveur ne répond pas."));
            transactions.ErreursAchat.Enqueue(new ApiException(409, "Offer not available", "OFFER_NOT_AVAILABLE"));

            await vm.ConfirmerAchatCommand.ExecuteAsync(null);

            Assert.True(vm.EtapeErreur);
            Assert.StartsWith(Textes.Achat_PeutEtreDejaAchete, vm.ErreurDetail);   // la 1re demande a pu aboutir
            Assert.Null(vm.Recu);
        }

        [Fact]
        public async Task Refus_definitif_direct_pas_de_rejeu()
        {
            await ChoisirPremiereOffreAsync(Fabrique.Offre("o1", 50m));
            transactions.ErreursAchat.Enqueue(new ApiException(409, "Offer reserved"));

            await vm.ConfirmerAchatCommand.ExecuteAsync(null);

            Assert.Single(transactions.ClesRecues);   // un refus n'est jamais rejoué
            Assert.DoesNotContain(Textes.Achat_PeutEtreDejaAchete, vm.ErreurDetail);
        }

        [Fact]
        public async Task Terminer_revient_a_l_ecran_precedent()
        {
            await vm.TerminerCommand.ExecuteAsync(null);

            Assert.Equal("..", Assert.Single(navigation.Routes));
        }

        [Fact]
        public async Task RM006_reseau_coupe_meme_cle_au_rejeu()
        {
            await ChoisirPremiereOffreAsync(Fabrique.Offre("o1", 50m));
            transactions.ErreursAchat.Enqueue(new ApiException(0, "Impossible de joindre le serveur."));

            await vm.ConfirmerAchatCommand.ExecuteAsync(null);

            Assert.Equal(transactions.ClesRecues[0], transactions.ClesRecues[1]);
        }

        [Fact]
        public async Task Refus_definitif_4xx_la_prochaine_tentative_a_une_nouvelle_cle()
        {
            await ChoisirPremiereOffreAsync(Fabrique.Offre("o1", 50m));
            transactions.ErreursAchat.Enqueue(new ApiException(409, "Offer reserved"));

            await vm.ConfirmerAchatCommand.ExecuteAsync(null);
            Assert.Equal(Textes.Erreur_OffreIndisponible, vm.ErreurTitre);

            await vm.ReessayerCommand.ExecuteAsync(null);
            await vm.ConfirmerAchatCommand.ExecuteAsync(null);

            Assert.NotEqual(transactions.ClesRecues[0], transactions.ClesRecues[1]);
        }

        [Fact]
        public async Task EF036_solde_insuffisant_bloque_avant_l_envoi()
        {
            auth.Profil!.Solde = 10m;
            await ChoisirPremiereOffreAsync(Fabrique.Offre("o1", 50m));

            await vm.ConfirmerAchatCommand.ExecuteAsync(null);

            Assert.True(vm.EtapeErreur);
            Assert.Equal(Textes.Erreur_SoldeInsuffisant, vm.ErreurTitre);
            Assert.Contains("40 €", vm.ErreurDetail);   // il manque 40 €
            Assert.Empty(transactions.ClesRecues);
        }

        [Fact]
        public async Task Impossible_d_acheter_sa_propre_offre()
        {
            await ChoisirPremiereOffreAsync(Fabrique.Offre("o1", 50m, vendeur: "leo"));

            await vm.ConfirmerAchatCommand.ExecuteAsync(null);

            Assert.True(vm.EtapeErreur);
            Assert.Empty(transactions.ClesRecues);
        }

        [Fact]
        public async Task Offre_expiree_avant_confirmation()
        {
            Offre expiree = Fabrique.Offre("o1", 50m);
            expiree.ExpireLe = DateTime.Now.AddSeconds(-1);
            await ChoisirPremiereOffreAsync(expiree);

            await vm.ConfirmerAchatCommand.ExecuteAsync(null);

            Assert.Equal(Textes.Erreur_OffreExpiree, vm.ErreurTitre);
            Assert.Empty(transactions.ClesRecues);
        }

        [Fact]
        public async Task EF023_cours_perime_signale_a_la_confirmation()
        {
            vm.Carte.Cours = new CoursCarte { Prix = 100m, Horodatage = DateTimeOffset.UtcNow.AddMinutes(-3) };

            await ChoisirPremiereOffreAsync(Fabrique.Offre("o1", 50m));

            Assert.True(vm.CoursPerime);
            Assert.Equal(Textes.Achat_CoursPerime, vm.AvertissementCours);
        }

        [Fact]
        public async Task Aucune_offre_disponible()
        {
            catalogue.OffresSuccessives.Enqueue(new List<Offre>());

            await vm.ChargerCommand.ExecuteAsync(null);

            Assert.True(vm.AucuneOffre);
            Assert.True(vm.EtapeListe);
        }

        [Fact]
        public async Task EF033_reservation_confirmee()
        {
            await ChoisirPremiereOffreAsync(Fabrique.Offre("o1", 50m));

            await vm.ReserverCommand.ExecuteAsync(null);

            Assert.True(vm.EtapeReservation);
            Assert.Equal("o1", vm.Reservation!.OffreId);
        }
    }
}
