using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Newtonsoft.Json;
using System;

namespace APCommun.Models
{
    public class Carte
    {
        #region Attributs
        private Guid id;
        private string marque;
        private string modele;
        private int annee;
        private string rarete;
        private string imageUrl;

        [JsonProperty("variant")]
        public string Variant { get; set; }

        [JsonProperty("price")]
        public double Prix { get; set; }

        [JsonProperty("currency")]
        public string Devise { get; set; }

        [JsonProperty("circulation")]
        public int Circulation { get; set; }
        #endregion

        public Carte() { }

        #region Propriétés JSON
        [JsonProperty("id")]
        public Guid Id { get { return id; } set { id = value; } }

        [JsonProperty("brand")]
        public string Marque { get { return marque; } set { marque = value; } }

        [JsonProperty("model")]
        public string Modele { get { return modele; } set { modele = value; } }

        [JsonProperty("year")]
        public int Annee { get { return annee; } set { annee = value; } }

        [JsonProperty("rarity")]
        public string Rarete { get { return rarete; } set { rarete = value; } }

        [JsonProperty("imageUrl")]
        public string ImageUrl { get { return imageUrl; } set { imageUrl = value; } }
        #endregion

        #region Propriétés d'affichage
        public override string ToString() => $"{Marque} {Modele} {Annee} {Rarete}";

        [JsonIgnore]
        public string NomComplet => $"{Marque} {Modele}".Trim();

        [JsonIgnore]
        public string SousTitre =>
            string.IsNullOrWhiteSpace(Variant) ? Annee.ToString() : $"{Annee} · {Variant}";

        [JsonIgnore]
        public string VarianteAffichee => string.IsNullOrWhiteSpace(Variant) ? "—" : Variant;

        [JsonIgnore]
        public string PrixAffiche => Affichage.Prix(Prix, Devise);

        [JsonIgnore]
        public string CirculationAffichee =>
            Circulation.ToString("N0", Affichage.Fr) + (Circulation > 1 ? " exemplaires" : " exemplaire");

        [JsonIgnore]
        public string ImageComplete
        {
            get
            {
                if (string.IsNullOrWhiteSpace(ImageUrl)) return null;
                if (Uri.TryCreate(ImageUrl, UriKind.Absolute, out Uri abs)) return abs.ToString();
                return new Uri(new Uri("https://api-cartes-g4.fldsio.com/"), ImageUrl).ToString();
            }
        }

        [JsonIgnore]
        public string LibelleRarete => Rarete?.ToLower() switch
        {
            "common" => "Commune",
            "rare" => "Rare",
            "epic" => "Épique",
            "legendary" => "Légendaire",
            null or "" => "—",
            _ => char.ToUpper(Rarete[0]) + Rarete.Substring(1)
        };

        /// <summary>Ordre de rareté pour le tri (plus grand = plus rare).</summary>
        [JsonIgnore]
        public int OrdreRarete => Rarete?.ToLower() switch
        {
            "common" => 1,
            "rare" => 2,
            "epic" => 3,
            "legendary" => 4,
            _ => 0
        };

        [JsonIgnore]
        public string CouleurRarete => Rarete?.ToLower() switch
        {
            "common" => "#9CA3AF",
            "rare" => "#3B82F6",
            "epic" => "#A855F7",
            "legendary" => "#F59E0B",
            _ => "#6B7280"
        };

        [JsonIgnore]
        public Color RareteColor => Color.FromArgb(CouleurRarete);

        [JsonIgnore]
        public Brush RareteBrush => new SolidColorBrush(RareteColor);
        #endregion
    }
}
