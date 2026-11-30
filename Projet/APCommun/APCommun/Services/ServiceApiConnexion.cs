using APCommun.Models;
using Newtonsoft.Json;
using System.Text;

namespace APCommun.Services
{
    // Connexion, inscription et déconnexion (repris de l'AuthService de Manoa).
    public partial class ServiceApi
    {
        #region Attributs
        /// <summary>Identifiants saisis à la connexion : servent à renouveler le jeton s'il expire.</summary>
        private AuthentificationRequete? identifiants;
        #endregion

        #region Méthodes
        public async Task SeConnecterAsync(string identifiant, string motDePasse)
        {
            AuthentificationRequete requete = new AuthentificationRequete
            {
                NomUtilisateur = identifiant,
                MotDePasse = motDePasse
            };

            bool reussi;
            try
            {
                reussi = await AuthentifierAsync(requete);
            }
            catch (TaskCanceledException) { throw new Exception("Le serveur ne répond pas."); }
            catch (HttpRequestException) { throw new Exception("Impossible de joindre le serveur."); }

            if (!reussi)
                throw new Exception("Identifiant ou mot de passe incorrect.");

            identifiants = requete;
            Profil = null;
            await RecupererMoiAsync();   // nom + solde pour l'en-tête
        }

        public async Task InscriptionAsync(string username, string displayName, string password)
        {
            string json = JsonConvert.SerializeObject(new
            {
                username = username,
                displayName = displayName,
                password = password
            });

            using StringContent contenu = new StringContent(json, Encoding.UTF8, "application/json");
            try
            {
                using HttpResponseMessage reponse = await client.PostAsync(urlBase + "auth/register", contenu);
                if (!reponse.IsSuccessStatusCode)
                {
                    string corps = await reponse.Content.ReadAsStringAsync();
                    throw new Exception(ExtraireMessage(corps) ?? "L'inscription a échoué.");
                }
            }
            catch (TaskCanceledException) { throw new Exception("Le serveur ne répond pas."); }
            catch (HttpRequestException) { throw new Exception("Impossible de joindre le serveur."); }
        }

        public void Deconnexion()
        {
            jeton = "";
            identifiants = null;
            Profil = null;
            Session.Instance.Vider();
        }
        #endregion
    }
}
