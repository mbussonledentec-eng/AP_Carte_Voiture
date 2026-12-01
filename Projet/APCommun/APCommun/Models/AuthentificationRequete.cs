using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Text;

namespace APCommun.Models
{
    public class AuthentificationRequete
    {
        #region Attributs
        // Étape 1 : déclarer les champs utiles du JSON réel.
        private string nomUtilisateur;
        private string motDePasse;
        #endregion
        #region Constructeurs
        // Étape 2 : conserver un constructeur sans paramètres.
        public AuthentificationRequete() { }
        #endregion
        #region Propriétés
        // Étape 3 : relier NomUtilisateur au champ JSON username.
        [JsonProperty("username")]
        public string NomUtilisateur
        {
            get { return nomUtilisateur; }
            set { nomUtilisateur = value; }
        }
        // Étape 3 : relier MotDePasse au champ JSON password.
        [JsonProperty("password")]
        public string MotDePasse
        {
            get { return motDePasse; }
            set { motDePasse = value; }
        }
        #endregion
        #region Méthodes
        // Sécurité : si l'objet est affiché par erreur (journal, débogueur), le mot de passe n'apparaît pas.
        public override string ToString() => $"AuthentificationRequete({NomUtilisateur}, ********)";
        #endregion
    }
}
