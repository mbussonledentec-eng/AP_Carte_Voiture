using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Text;

namespace APCommun.Models
{
    public class AuthentificationReponse
    {
        #region Attributs
        // Étape 1 : déclarer les champs utiles du JSON réel.
        private string jeton;
        #endregion
        #region Constructeurs
        // Étape 2 : conserver un constructeur sans paramètres.
        public AuthentificationReponse() { }
        #endregion
        #region Propriétés
        // Étape 3 : relier Jeton au champ JSON accessToken.
        [JsonProperty("accessToken")]
        public string Jeton
        {
            get { return jeton; }
            set { jeton = value; }
        }

        // Jeton de renouvellement (POST /auth/refresh) : absent de certaines réponses, d'où la valeur par défaut.
        [JsonProperty("refreshToken")]
        public string JetonRenouvellement { get; set; }
        #endregion
        #region Méthodes
        #endregion
    }
}
