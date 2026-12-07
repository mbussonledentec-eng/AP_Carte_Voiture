using Newtonsoft.Json;

namespace APCommun.Tests.Modeles
{
    /// <summary>Carte : lecture du cours « quote », variation, fraîcheur (EF021, EF023, RM001, RM012).</summary>
    public class CarteTests
    {
        private const string JsonCarte = @"{
            ""id"": ""3f2504e0-4f89-11d3-9a0c-0305e82c3301"",
            ""brand"": ""Alpine"", ""model"": ""A110"", ""year"": 1973, ""rarity"": ""legendary"",
            ""quote"": { ""price"": 17.68, ""change"": 0.11, ""currency"": ""CRD"",
                         ""timestamp"": ""2026-11-30T10:00:00Z"", ""version"": 598810 }
        }";

        private static Carte Lire(string json) =>
            JsonConvert.DeserializeObject<Carte>(json,
                new JsonSerializerSettings { FloatParseHandling = FloatParseHandling.Decimal })!;

        [Fact]
        public void Le_cours_quote_est_recopie_dans_Prix_et_Devise()
        {
            Carte c = Lire(JsonCarte);

            Assert.Equal(17.68m, c.Prix);
            Assert.Equal("CRD", c.Devise);
            Assert.Equal(598810, c.Cours!.Version);
            Assert.Equal("Alpine A110", c.NomComplet);
            Assert.Equal("Légendaire", c.LibelleRarete);
        }

        [Fact]
        public void RM012_les_montants_sont_exacts_en_decimal()
        {
            Carte c = new Carte { Cours = new CoursCarte { Prix = 0.1m } };
            c.Prix += 0.2m;

            // En double, 0.1 + 0.2 donnerait 0.30000000000000004
            Assert.Equal(0.3m, c.Prix);
        }

        [Theory]
        [InlineData("0.11", "▲ +0,11 %")]
        [InlineData("-2.5", "▼ -2,5 %")]
        [InlineData("0", "■ 0 %")]
        public void La_variation_est_ecrite_avec_un_symbole(string variation, string attendu)
        {
            Carte c = new Carte { Cours = new CoursCarte { Prix = 10m, Variation = decimal.Parse(variation, System.Globalization.CultureInfo.InvariantCulture) } };

            Assert.Equal(attendu, c.VariationAffichee);
        }

        [Fact]
        public void Sans_cours_la_variation_est_vide()
        {
            Assert.Equal("", new Carte().VariationAffichee);
        }

        [Fact]
        public void EF023_un_cours_de_plus_de_60_secondes_est_perime()
        {
            Carte vieux = new Carte { Cours = new CoursCarte { Prix = 10m, Horodatage = DateTimeOffset.UtcNow.AddSeconds(-90) } };
            Carte recent = new Carte { Cours = new CoursCarte { Prix = 10m, Horodatage = DateTimeOffset.UtcNow.AddSeconds(-5) } };

            Assert.True(vieux.EstPerime);
            Assert.False(recent.EstPerime);
        }

        [Fact]
        public void EF021_changer_le_cours_previent_l_interface()
        {
            Carte c = new Carte();
            List<string?> proprietes = new();
            c.PropertyChanged += (s, e) => proprietes.Add(e.PropertyName);

            c.Cours = new CoursCarte { Prix = 12m, Variation = 1m };

            Assert.Contains(nameof(Carte.Prix), proprietes);
            Assert.Contains(nameof(Carte.PrixAffiche), proprietes);
            Assert.Contains(nameof(Carte.VariationAffichee), proprietes);
            Assert.Contains(nameof(Carte.EstPerime), proprietes);
        }

        [Fact]
        public void EF020_champ_absent_signale_sans_casser_la_fiche()
        {
            Assert.Equal("—", new Carte { Variant = null }.VarianteAffichee);
            Assert.Equal("Series II", new Carte { Variant = "Series II" }.VarianteAffichee);
            Assert.Equal("36 exemplaires", new Carte { Circulation = 36 }.CirculationAffichee);
            Assert.Equal("1 exemplaire", new Carte { Circulation = 1 }.CirculationAffichee);
            Assert.Equal("—", new Carte { Rarete = null }.LibelleRarete);
        }

        [Theory]
        [InlineData("common", 1)]
        [InlineData("rare", 2)]
        [InlineData("epic", 3)]
        [InlineData("legendary", 4)]
        [InlineData("inconnue", 0)]
        public void L_ordre_de_rarete_sert_au_tri(string rarete, int ordre)
        {
            Assert.Equal(ordre, new Carte { Rarete = rarete }.OrdreRarete);
        }
    }
}
