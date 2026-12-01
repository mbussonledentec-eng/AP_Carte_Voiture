using Microsoft.Maui.Graphics;

namespace APCommun.Models
{
    /// <summary>
    /// Une carte du garage : tous les exemplaires possédés d'une même carte regroupés.
    /// </summary>
    public class LigneGarage
    {
        #region Attributs
        private Carte carte = new Carte();
        private int quantite;
        private decimal valeurActuelle;
        private decimal? coutAcquisition;
        #endregion

        #region Constructeurs
        public LigneGarage() { }
        #endregion

        #region Propriétés
        public Carte Carte { get { return carte; } set { carte = value; } }

        /// <summary>Nombre d'exemplaires possédés.</summary>
        public int Quantite { get { return quantite; } set { quantite = value; } }

        /// <summary>Valeur de tous les exemplaires au cours actuel.</summary>
        public decimal ValeurActuelle { get { return valeurActuelle; } set { valeurActuelle = value; } }

        /// <summary>Total payé pour ces exemplaires (null si inconnu).</summary>
        public decimal? CoutAcquisition { get { return coutAcquisition; } set { coutAcquisition = value; } }

        public decimal? Gain => CoutAcquisition is decimal c ? ValeurActuelle - c : null;

        public decimal? GainPourcent => CoutAcquisition is decimal c && c > 0 ? (ValeurActuelle - c) / c * 100 : null;
        #endregion

        #region Affichage
        public string QuantiteAffichee => Quantite > 1 ? $"× {Quantite} exemplaires" : "× 1 exemplaire";
        public string ValeurAffichee => Affichage.Prix(ValeurActuelle, Carte.Devise);
        public string CoutAffiche => CoutAcquisition is decimal c ? "Acheté " + Affichage.Prix(c, Carte.Devise) : "Coût inconnu";

        public string GainAffiche => Gain is decimal g
            ? (g >= 0 ? "+" : "−") + Affichage.Prix(Math.Abs(g), Carte.Devise)
              + (GainPourcent is decimal p ? $" ({p:+0.0;−0.0} %)" : "")
            : "—";

        public Color CouleurGain => Gain switch
        {
            > 0 => Color.FromArgb("#34D399"),
            < 0 => Color.FromArgb("#F87171"),
            _ => Color.FromArgb("#8B93B8")
        };
        #endregion
    }
}
