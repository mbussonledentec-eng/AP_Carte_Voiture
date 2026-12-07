using APCommun.Models;
using Newtonsoft.Json;
using System.Text;
using Microsoft.Maui.Storage;

namespace APCommun.Services
{
    // Connexion, inscription et déconnexion (repris de l'AuthService de Manoa).
    public partial class ServiceApi
    {
        #region Attributs
        /// <summary>
        /// Identifiants saisis à la connexion : servent à renouveler le jeton s'il expire et que l'API
        /// n'a pas fourni de jeton de renouvellement. Gardés en mémoire seulement (jamais sur le disque,
        /// jamais dans le journal) et effacés à la déconnexion.
        /// </summary>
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
            catch (TaskCanceledException) { throw new Exception(Textes.Message_ServeurNeRepondPas); }
            catch (HttpRequestException) { throw new Exception(Textes.Message_ServeurInjoignable); }

            if (!reussi)
                throw new Exception(Textes.Message_IdentifiantsIncorrects);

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
            catch (TaskCanceledException) { throw new Exception(Textes.Message_ServeurNeRepondPas); }
            catch (HttpRequestException) { throw new Exception(Textes.Message_ServeurInjoignable); }
        }

        public void Deconnexion()
        {
            // EF004 : on nettoie les données privées (réservations locales du compte, jetons stockés).
            SupprimerReservationsLocales();
            jeton = "";
            jetonRenouvellement = "";
            EffacerJetonsStockes();
            identifiants = null;
            Profil = null;
            CartesConnues.Clear();   // cache isolé par compte (section 12)
            cacheCatalogue.EffacerTout();   // cache local du catalogue : données du compte précédent supprimées
            session.Vider();
        }

        /// <summary>Relit le solde affiché en haut à droite (au plus une fois toutes les 5 secondes).</summary>
        public async Task ActualiserSoldeAsync()
        {
            if (!EstAuthentifie || !session.ActualisationDue(TimeSpan.FromSeconds(5))) return;
            try { await RecupererMoiAsync(); }
            catch { /* le solde garde sa dernière valeur */ }
        }
        #endregion
    }
}
