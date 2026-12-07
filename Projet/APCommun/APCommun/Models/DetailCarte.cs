using System;
using System.Collections.Generic;
using System.Globalization;

namespace APCommun.Models
{
    public class PointCours
    {
        public DateTime Date { get; set; }
        public decimal Prix { get; set; }
    }

    public class Offre
    {
        public string Id { get; set; } = "";
        public string Vendeur { get; set; } = "Vendeur anonyme";
        public string? VendeurId { get; set; }
        public string? VendeurUsername { get; set; }
        public decimal Prix { get; set; }
        public int? Quantite { get; set; }
        public string Devise { get; set; }
        public DateTime? ExpireLe { get; set; }
        public Guid? CarteId { get; set; }
        public string NomCarte { get; set; } = "";

        public string PrixAffiche => Affichage.Prix(Prix, Devise);
        public string QuantiteAffichee => Quantite is int q ? $"Quantité : {q}" : "Offre disponible";
        public bool Expiree => ExpireLe is DateTime d && d <= APCommun.Services.Horloge.Maintenant;
        public string ExpirationAffichee =>
            ExpireLe is DateTime d ? (d <= APCommun.Services.Horloge.Maintenant ? "Expirée" : "Expire dans " + Affichage.Compte(d - APCommun.Services.Horloge.Maintenant)) : "";
        public string Resume => string.IsNullOrEmpty(ExpirationAffichee) ? QuantiteAffichee : QuantiteAffichee + " · " + ExpirationAffichee;
    }

    public class DetailCarte
    {
        public decimal? PrixActuel { get; set; }
        public decimal? Variation { get; set; }          // en %
        public DateTime? MiseAJour { get; set; }
        public List<PointCours> Historique { get; set; } = new();
        public List<Offre> Offres { get; set; } = new();
    }

    public static class Affichage
    {
        /// <summary>
        /// ENF009 : formats de date et de nombre de l'appareil (langue et région du téléphone).
        /// Le nom « Fr » est gardé pour ne pas changer tout le code existant.
        /// </summary>
        public static CultureInfo Fr => CultureInfo.CurrentCulture;

        public static string Prix(decimal valeur, string devise)
        {
            string symbole = devise?.ToUpperInvariant() switch
            {
                "EUR" => "€",
                "USD" => "$",
                "GBP" => "£",
                null or "" => "CRD",
                _ => devise
            };
            return valeur.ToString("#,##0.##", Fr) + " " + symbole;
        }

        /// <summary>Durée lisible : « 12:05 » (moins d'une heure) ou « 2 h 05 min ».</summary>
        public static string Compte(TimeSpan t)
        {
            if (t < TimeSpan.Zero) t = TimeSpan.Zero;
            return t.TotalHours >= 1
                ? $"{(int)t.TotalHours} h {t.Minutes:00} min"
                : $"{t.Minutes:00}:{t.Seconds:00}";
        }

        public static bool TryPrix(string? texte, out decimal prix)
        {
            prix = 0;
            if (string.IsNullOrWhiteSpace(texte)) return false;
            string s = texte.Replace(" ", "").Replace(',', '.');
            return decimal.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out prix) && prix > 0;
        }
    }
}
