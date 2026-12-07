using APCommun.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Newtonsoft.Json;
using System;

namespace APCommun.Models
{
    /// <summary>
    /// Carte automobile. Elle prévient l'interface quand son cours change
    /// (événement temps réel quote.updated) : la liste du marché se met à jour toute seule.
    /// </summary>
    public class Carte : ObservableObject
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
        public decimal Prix { get; set; }

        [JsonProperty("currency")]
        public string Devise { get; set; }

        [JsonProperty("circulation")]
        public int Circulation { get; set; }

        private CoursCarte? cours;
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

        /// <summary>
        /// Cours officiel calculé par le serveur (RM001). L'API le renvoie dans "quote" :
        /// { "price": 17.68, "change": 0.11, "currency": "CRD", "timestamp": "...", "version": 598810 }.
        /// On recopie le prix et la devise dans Prix / Devise, utilisés partout dans l'appli.
        /// </summary>
        [JsonProperty("quote")]
        public CoursCarte? Cours
        {
            get { return cours; }
            set
            {
                cours = value;
                if (value != null)
                {
                    Prix = value.Prix;
                    if (!string.IsNullOrWhiteSpace(value.Devise)) Devise = value.Devise;
                }
                OnPropertyChanged(nameof(Cours));
                OnPropertyChanged(nameof(Prix));
                OnPropertyChanged(nameof(PrixAffiche));
                OnPropertyChanged(nameof(VariationAffichee));
                OnPropertyChanged(nameof(VariationColor));
                OnPropertyChanged(nameof(EstPerime));
            }
        }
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

        /// <summary>EF023 : le cours affiché date de plus de 60 s (aucune valeur récente du serveur).</summary>
        [JsonIgnore]
        public bool EstPerime =>
            Cours?.Horodatage is DateTimeOffset h && APCommun.Services.Horloge.MaintenantUtc - h > ConfigurationApi.DelaiPeremption;

        /// <summary>Appelée régulièrement par la liste : l'âge du cours change même sans nouvel événement.</summary>
        public void ReevaluerFraicheur() => OnPropertyChanged(nameof(EstPerime));

        /// <summary>Variation du cours en % (fournie par le serveur), ex. « ▲ +0,11 % ».</summary>
        [JsonIgnore]
        public string VariationAffichee
        {
            get
            {
                if (Cours == null) return "";
                decimal v = Cours.Variation;
                string fleche = v > 0 ? "▲ +" : v < 0 ? "▼ " : "■ ";
                return fleche + v.ToString("0.##", Affichage.Fr) + " %";
            }
        }

        [JsonIgnore]
        public Color VariationColor => Cours == null || Cours.Variation == 0
            ? Color.FromArgb("#8B93B8")
            : Color.FromArgb(Cours.Variation > 0 ? "#34D399" : "#F87171");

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
                return new Uri(new Uri(APCommun.Services.ConfigurationApi.UrlBase), ImageUrl).ToString();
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

    /// <summary>Cours d'une carte tel que renvoyé par l'API (objet "quote").</summary>
    public class CoursCarte
    {
        [JsonProperty("price")]
        public decimal Prix { get; set; }

        /// <summary>Variation en % par rapport au cours précédent.</summary>
        [JsonProperty("change")]
        public decimal Variation { get; set; }

        [JsonProperty("currency")]
        public string? Devise { get; set; }

        /// <summary>Heure du cours, en UTC côté API (RM011 : convertie en heure locale à l'affichage).</summary>
        [JsonProperty("timestamp")]
        public DateTimeOffset? Horodatage { get; set; }

        [JsonProperty("version")]
        public long Version { get; set; }
    }
}
