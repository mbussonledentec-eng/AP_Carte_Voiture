using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Text;

namespace APCommun.Models
{
    public class Carte
    {
        #region Attributs
        // Étape 1 : déclarer les champs utiles du JSON réel.
        private Guid id;
        private string marque;
        private string modele;
        private int annee;
        private string rarete;
        #endregion
        #region Constructeurs
        // Étape 2 : conserver un constructeur sans paramètres.
        public Carte() { }
        #endregion
        #region Propriétés
        // Étape 3 : relier Id au champ JSON id.
        [JsonProperty("id")]
        public Guid Id
        {
            get { return id; }
            set { id = value; }
        }
        // Étape 3 : relier Marque au champ JSON brand.
        [JsonProperty("brand")]
        public string Marque
        {
            get { return marque; }
            set { marque = value; }
        }
        // Étape 3 : relier Modele au champ JSON model.
        [JsonProperty("model")]
        public string Modele
        {
            get { return modele; }
            set { modele = value; }
        }
        // Étape 3 : relier Annee au champ JSON year.
        [JsonProperty("year")]
        public int Annee
        {
            get { return annee; }
            set { annee = value; }
        }
        // Étape 3 : relier Rarete au champ JSON rarity.
        [JsonProperty("rarity")]
        public string Rarete
        {
            get { return rarete; }
            set { rarete = value; }
        }
        #endregion
    }
}