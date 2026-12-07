namespace APCommun.Tests.Modeles
{
    /// <summary>Formats d'affichage et saisie des prix (ENF009, EF031, RM012).</summary>
    public class AffichageTests
    {
        [Theory]
        [InlineData("12.5", "EUR", "12,5 €")]
        [InlineData("12", "USD", "12 $")]
        [InlineData("0.99", "GBP", "0,99 £")]
        [InlineData("17.68", "CRD", "17,68 CRD")]
        [InlineData("5", null, "5 CRD")]
        public void Prix_affiche_le_bon_symbole(string valeur, string? devise, string attendu)
        {
            decimal v = decimal.Parse(valeur, System.Globalization.CultureInfo.InvariantCulture);

            Assert.Equal(attendu, Affichage.Prix(v, devise!));
        }

        [Theory]
        [InlineData("12,50", "12.50")]
        [InlineData("12.50", "12.50")]
        [InlineData(" 7 ", "7")]
        public void TryPrix_accepte_virgule_et_point(string saisie, string attendu)
        {
            Assert.True(Affichage.TryPrix(saisie, out decimal prix));
            Assert.Equal(decimal.Parse(attendu, System.Globalization.CultureInfo.InvariantCulture), prix);
        }

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        [InlineData("abc")]
        [InlineData("0")]
        [InlineData("-5")]
        public void TryPrix_refuse_un_prix_vide_nul_ou_negatif(string? saisie)
        {
            Assert.False(Affichage.TryPrix(saisie, out _));
        }

        [Fact]
        public void Compte_a_rebours_en_minutes_ou_en_heures()
        {
            Assert.Equal("04:05", Affichage.Compte(TimeSpan.FromSeconds(245)));
            Assert.Equal("2 h 05 min", Affichage.Compte(TimeSpan.FromMinutes(125)));
            Assert.Equal("00:00", Affichage.Compte(TimeSpan.FromSeconds(-10)));
        }
    }
}
