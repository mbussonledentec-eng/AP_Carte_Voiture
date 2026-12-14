using APCommun.Tests.Outils;
using APCommun.VueModels;

namespace APCommun.Tests.VueModeles
{
    /// <summary>Garage (EF050 à EF053, EF044) : regroupement, résumé et mise à jour en temps réel.</summary>
    public class GarageViewModelTests
    {
        private readonly FauxTransactions transactions = new();
        private readonly FauxTempsReel tempsReel = new();
        private readonly GarageViewModel vm;
        private readonly Carte golf = Fabrique.Carte("Volkswagen", "Golf GTI", prix: 50m);

        public GarageViewModelTests()
        {
            vm = new GarageViewModel(transactions, tempsReel, Fabrique.Session());
        }

        [Fact]
        public async Task Exemplaires_regroupes_et_gain_calcule()
        {
            transactions.Portefeuille = new List<PositionPortefeuille>
            {
                new PositionPortefeuille { Id = "c1", Carte = golf, Quantite = 1, CoutAcquisition = 30m },
                new PositionPortefeuille { Id = "c2", Carte = golf, Quantite = 1, CoutAcquisition = null },
            };
            // Coût absent du portefeuille : retrouvé dans l'historique des transactions
            transactions.CoutsAchat = new Dictionary<string, decimal> { ["c2"] = 40m };

            await vm.ChargerCommand.ExecuteAsync(null);

            LigneGarage ligne = Assert.Single(vm.Lignes);
            Assert.Equal(2, ligne.Quantite);
            Assert.Equal(100m, ligne.ValeurActuelle);      // 2 × 50 € au cours actuel
            Assert.Equal(70m, ligne.CoutAcquisition);       // 30 + 40
            Assert.Equal("1 carte(s) · 2 exemplaire(s)", vm.Resume);
            Assert.Equal("100 €", vm.ValeurTotale);
            Assert.Equal("+30 €", vm.GainTotal);
            Assert.Equal("+42,9 %", vm.Performance);
        }

        [Fact]
        public async Task Cout_inconnu_pas_de_performance_inventee()
        {
            transactions.Portefeuille = new List<PositionPortefeuille>
            {
                new PositionPortefeuille { Id = "c1", Carte = golf, Quantite = 1 }
            };

            await vm.ChargerCommand.ExecuteAsync(null);

            Assert.Equal("—", vm.GainTotal);
            Assert.Equal("Coût d'acquisition non disponible", vm.Performance);
        }

        [Fact]
        public async Task Garage_vide()
        {
            await vm.ChargerCommand.ExecuteAsync(null);

            Assert.True(vm.EstVide);
            Assert.Empty(vm.Lignes);
        }

        [Fact]
        public async Task EF044_ordre_execute_ou_cadeau_recu_le_garage_est_relu()
        {
            vm.Activer();
            vm.Activer();   // un deuxième appel ne doit pas créer de deuxième abonnement

            tempsReel.EnvoyerOrdreExecute(new OrdreExecute { OrdreId = "c9" });
            await Attente.JusquA(() => transactions.AppelsPortefeuille == 1);
            tempsReel.EnvoyerCadeau(new CadeauRecu { CadeauId = "g1" });
            await Attente.JusquA(() => transactions.AppelsPortefeuille == 2);

            vm.Desactiver();
            tempsReel.EnvoyerOrdreExecute(new OrdreExecute { OrdreId = "c10" });
            await Task.Delay(50);

            Assert.Equal(2, transactions.AppelsPortefeuille);   // plus rien après Desactiver (ENF010)
        }
    }

    /// <summary>Historique (EF062) et historique d'une seule carte depuis le garage (EF054).</summary>
    public class HistoriqueViewModelTests
    {
        private readonly FauxActivite activite = new();
        private readonly Guid idClio = Guid.NewGuid();

        public HistoriqueViewModelTests()
        {
            activite.Historique = new List<LigneHistorique>
            {
                new LigneHistorique { Id = "1", NomCarte = "Renault Clio", CarteId = idClio, TypeBrut = "buy" },
                new LigneHistorique { Id = "2", NomCarte = "Fiat 500", CarteId = Guid.NewGuid(), TypeBrut = "sell" },
                new LigneHistorique { Id = "3", NomCarte = "Renault Clio", CarteId = null, TypeBrut = "gift" },
            };
        }

        [Fact]
        public async Task Sans_filtre_tout_l_historique()
        {
            HistoriqueViewModel vm = new HistoriqueViewModel(activite);

            await vm.ChargerCommand.ExecuteAsync(null);

            Assert.Equal(3, vm.Lignes.Count);
            Assert.Equal(Textes.Titre_Historique, vm.Titre);
        }

        [Fact]
        public async Task EF054_historique_limite_a_la_carte_choisie()
        {
            HistoriqueViewModel vm = new HistoriqueViewModel(activite);
            vm.ApplyQueryAttributes(new Dictionary<string, object> { ["CarteId"] = idClio, ["NomCarte"] = "Renault Clio" });

            await vm.ChargerCommand.ExecuteAsync(null);

            Assert.Equal(new[] { "1", "3" }, vm.Lignes.Select(l => l.Id));
            Assert.Equal(Textes.Titre_HistoriqueCarte, vm.Titre);
        }

        [Fact]
        public async Task Historique_vide()
        {
            activite.Historique = new List<LigneHistorique>();
            HistoriqueViewModel vm = new HistoriqueViewModel(activite);

            await vm.ChargerCommand.ExecuteAsync(null);

            Assert.True(vm.EstVide);
        }
    }

    /// <summary>Notifications (EF063, EF064).</summary>
    public class NotificationsViewModelTests
    {
        private readonly FauxActivite activite = new();
        private readonly FauxTempsReel tempsReel = new();
        private readonly NotificationsViewModel vm;

        public NotificationsViewModelTests()
        {
            activite.Notifications = new List<NotificationApi>
            {
                new NotificationApi { Id = "n1", TypeBrut = "order.executed", Message = "Ordre exécuté" },
                new NotificationApi { Id = "n2", TypeBrut = "gift.received", Message = "Cadeau reçu", Lue = true },
            };
            vm = new NotificationsViewModel(activite, tempsReel);
        }

        [Fact]
        public async Task EF063_notifications_chargees()
        {
            await vm.ChargerCommand.ExecuteAsync(null);

            Assert.Equal(2, vm.Notifications.Count);
            Assert.False(vm.EstVide);
        }

        [Fact]
        public async Task EF064_marquer_lue_une_seule_fois()
        {
            await vm.ChargerCommand.ExecuteAsync(null);
            NotificationApi n1 = vm.Notifications[0];

            await vm.MarquerLueAsync(n1);
            await vm.MarquerLueAsync(n1);              // déjà lue : pas de second appel
            await vm.MarquerLueAsync(vm.Notifications[1]);

            Assert.True(n1.Lue);
            Assert.Equal(new[] { "n1" }, activite.NotificationsMarquees);
        }

        [Fact]
        public async Task EF063_cadeau_recu_la_liste_est_relue()
        {
            vm.Activer();

            tempsReel.EnvoyerCadeau(new CadeauRecu { CadeauId = "g1" });
            await Attente.JusquA(() => activite.AppelsNotifications == 1);

            vm.Desactiver();
            tempsReel.EnvoyerCadeau(new CadeauRecu { CadeauId = "g2" });
            await Task.Delay(50);
            Assert.Equal(1, activite.AppelsNotifications);
        }

        [Fact]
        public async Task Aucune_notification()
        {
            activite.Notifications = new List<NotificationApi>();

            await vm.ChargerCommand.ExecuteAsync(null);

            Assert.True(vm.EstVide);
        }
    }

    /// <summary>Fiche d'une carte : cours en temps réel et fraîcheur (EF021, EF023, REC03, REC04).</summary>
    public class CarteDetailViewModelTests : IDisposable
    {
        private readonly FauxCatalogue catalogue = new();
        private readonly FauxTempsReel tempsReel = new();
        private readonly CarteDetailViewModel vm;
        private readonly Carte carte = Fabrique.Carte(prix: 100m);

        public CarteDetailViewModelTests()
        {
            carte.Cours = new CoursCarte { Prix = 100m, Version = 5, Horodatage = DateTimeOffset.UtcNow };
            vm = new CarteDetailViewModel(catalogue, tempsReel, new FauxNavigation(), new HorlogeSysteme()) { Carte = carte };
            vm.DemarrerActualisation();
        }

        public void Dispose() => vm.ArreterActualisation();

        private CoursRecu Cours(decimal prix, long version, double ageSecondes = 0, Guid? idCarte = null) => new CoursRecu
        {
            CarteId = idCarte ?? carte.Id,
            Prix = prix,
            Variation = 1.5m,
            Version = version,
            Horodatage = DateTimeOffset.UtcNow.AddSeconds(-ageSecondes)
        };

        [Fact]
        public void REC03_le_cours_change_sans_rechargement()
        {
            tempsReel.EnvoyerCours(Cours(120m, 6));

            Assert.Equal("120 €", vm.PrixTexte);
            Assert.Equal(120m, carte.Prix);                  // la carte du marché est aussi à jour
            Assert.Equal("▲ +1,5 %", vm.VariationTexte);
            Assert.False(vm.EstPerime);
            Assert.Equal(Textes.Cours_EnDirect, vm.EtatCoursTexte);
        }

        [Fact]
        public void Un_evenement_plus_ancien_est_ignore()
        {
            tempsReel.EnvoyerCours(Cours(120m, 6));
            tempsReel.EnvoyerCours(Cours(90m, 4));   // arrivé en retard

            Assert.Equal(120m, carte.Prix);
        }

        [Fact]
        public void Le_cours_d_une_autre_carte_est_ignore()
        {
            tempsReel.EnvoyerCours(Cours(1m, 99, idCarte: Guid.NewGuid()));

            Assert.Equal(100m, carte.Prix);
        }

        [Fact]
        public void REC04_EF023_un_cours_trop_ancien_est_signale_perime()
        {
            tempsReel.EnvoyerCours(Cours(120m, 6, ageSecondes: 120));

            Assert.True(vm.EstPerime);
            Assert.Equal(Textes.Cours_Perime, vm.EtatCoursTexte);
        }

        [Fact]
        public void Temps_reel_coupe_le_cours_reste_a_jour_par_le_secours()
        {
            tempsReel.EnvoyerCours(Cours(120m, 6));

            tempsReel.EnvoyerEtat(EtatTempsReel.Reconnexion);

            Assert.False(vm.EstPerime);
            Assert.Equal(string.Format(Textes.Cours_Secours, 10), vm.EtatCoursTexte);
        }

        [Fact]
        public void ENF010_un_seul_abonnement_et_aucun_apres_la_sortie()
        {
            vm.DemarrerActualisation();   // page réaffichée
            Assert.Equal(1, tempsReel.AbonnesCours);

            vm.ArreterActualisation();    // page quittée
            Assert.Equal(0, tempsReel.AbonnesCours);
        }
    }
}
