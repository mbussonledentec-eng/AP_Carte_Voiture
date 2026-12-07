using APCommun.Tests.Outils;
using APCommun.VueModels;

namespace APCommun.Tests.VueModeles
{
    /// <summary>EF022 : historique du cours sur une période sélectionnable, avec bornes et unité.</summary>
    public class HistoriqueCoursTests
    {
        private static readonly DateTime Fin = new DateTime(2026, 12, 7, 15, 0, 0);

        /// <summary>Un point par heure pendant 3 jours (73 points), du plus ancien au plus récent.</summary>
        private static List<PointCours> TroisJours() =>
            Enumerable.Range(0, 73).Select(i => new PointCours { Date = Fin.AddHours(-72 + i), Prix = 100 + i }).ToList();

        private static PeriodeCours Periode(string libelle) => PeriodeCours.Toutes.First(p => p.Libelle == libelle);

        [Theory]
        [InlineData("1 heure", 2)]            // 14 h et 15 h
        [InlineData("24 heures", 25)]
        [InlineData("7 jours", 73)]
        [InlineData("Tout l'historique", 73)]
        public void Filtrer_garde_les_points_de_la_periode(string libelle, int attendus)
        {
            List<PointCours> points = Periode(libelle).Filtrer(TroisJours());

            Assert.Equal(attendus, points.Count);
            Assert.Equal(Fin, points[^1].Date);   // la période finit au point le plus récent
        }

        [Fact]
        public void Filtrer_trie_les_points_par_date()
        {
            List<PointCours> desordre = TroisJours();
            desordre.Reverse();

            List<PointCours> points = PeriodeCours.ParDefaut.Filtrer(desordre);

            Assert.Equal(Fin.AddHours(-72), points[0].Date);
            Assert.Equal(Fin, points[^1].Date);
        }

        [Fact]
        public void Filtrer_un_historique_vide()
        {
            Assert.Empty(Periode("24 heures").Filtrer(new List<PointCours>()));
        }

        private static CarteDetailViewModel FicheAvec(List<PointCours> historique)
        {
            FauxCatalogue catalogue = new() { Detail = new DetailCarte { Historique = historique } };
            CarteDetailViewModel vm = new CarteDetailViewModel(catalogue, new FauxTempsReel(), new FauxNavigation(), new HorlogeSysteme());
            vm.ApplyQueryAttributes(new Dictionary<string, object> { ["Carte"] = Fabrique.Carte() });
            return vm;
        }

        [Fact]
        public void EF022_par_defaut_tout_l_historique_avec_bornes_et_unite()
        {
            CarteDetailViewModel vm = FicheAvec(TroisJours());

            Assert.Equal(73, vm.Historique.Count);
            Assert.False(vm.GraphiqueVide);
            Assert.StartsWith("Du 04/12/2026 15:00 au 07/12/2026 15:00 · 73 points", vm.BornesGraphique);
            Assert.Contains("prix en EUR", vm.BornesGraphique);
            Assert.EndsWith("min 100 € · max 172 €", vm.BornesGraphique);   // prix de 100 à 172 sur la période
        }

        [Fact]
        public void EF022_changer_de_periode_redessine_la_courbe()
        {
            CarteDetailViewModel vm = FicheAvec(TroisJours());
            List<string?> proprietes = new();
            vm.PropertyChanged += (_, e) => proprietes.Add(e.PropertyName);

            vm.PeriodeChoisie = Periode("24 heures");

            Assert.Equal(25, vm.Historique.Count);
            Assert.Contains(nameof(CarteDetailViewModel.Historique), proprietes);   // la page redessine
            Assert.StartsWith("Du 06/12/2026 15:00", vm.BornesGraphique);
        }

        [Fact]
        public void EF022_periode_trop_courte_message_explicite()
        {
            // Un point par jour : la dernière heure n'en contient qu'un seul
            List<PointCours> parJour = Enumerable.Range(0, 5)
                .Select(i => new PointCours { Date = Fin.AddDays(-4 + i), Prix = 10 + i }).ToList();
            CarteDetailViewModel vm = FicheAvec(parJour);

            vm.PeriodeChoisie = Periode("1 heure");

            Assert.True(vm.GraphiqueVide);
            Assert.Equal(Textes.Graphique_PasAssezDePoints, vm.MessageGraphique);
            Assert.Equal("", vm.BornesGraphique);
        }

        [Fact]
        public void Historique_absent_message_indisponible()
        {
            CarteDetailViewModel vm = FicheAvec(new List<PointCours>());

            Assert.True(vm.GraphiqueVide);
            Assert.Equal(Textes.Graphique_Indisponible, vm.MessageGraphique);
        }
    }
}
