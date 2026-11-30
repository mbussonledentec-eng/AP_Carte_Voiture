using APCommun.Models;
using Newtonsoft.Json;
<<<<<<< HEAD
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Net.Http.Headers;
using System.Runtime.Intrinsics.Arm;
=======
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
>>>>>>> 21aed9a39e1aebb448abf920c8920c24a500a2de
using System.Text;

namespace APCommun.Services
{
    public class ServiceApi
    {
        #region Attributs

        private static ServiceApi instance = new ServiceApi();
        private HttpClient client;
        private Uri urlBase;
        private string jeton = string.Empty;

        #endregion
        private ServiceApi()
        {
            client = new HttpClient();
            urlBase = new Uri(
                "https://api-cartes-g4.fldsio.com/");
            client.Timeout = TimeSpan.FromSeconds(15);
        }
        public static ServiceApi Instance
        {
            get { return instance; }
        }
<<<<<<< HEAD
        public async Task<bool> AuthentifierAsync(
        AuthentificationRequete requete)
        {
            // Étape 1 : vider l'ancien jeton et sérialiser la requête.
            jeton = "";
            string json = JsonConvert.SerializeObject(requete);
            // Étape 2 : préparer un contenu JSON en UTF-8.
            using StringContent contenu = new StringContent(
            json, Encoding.UTF8, "application/json");
            // Étape 3 : envoyer le POST sur la route documentée.
            using HttpResponseMessage reponse = await client.PostAsync(
            urlBase + "auth/login", contenu);
            // Étape 4 : contrôler le statut avant le JSON de succès.
            Console.WriteLine("Statut authentification : " +
            (int)reponse.StatusCode);
            if (!reponse.IsSuccessStatusCode) { return false; }
            // Étape 5 : lire le JSON de réponse.
            string corps = await reponse.Content.ReadAsStringAsync();
            // Étape 6 : reconstruire le modèle de réponse.
            AuthentificationReponse resultat =
            JsonConvert.DeserializeObject<AuthentificationReponse>(corps);
            // Étape 7 : mémoriser uniquement le accessToken reçu.
            if (resultat == null || string.IsNullOrWhiteSpace(resultat.Jeton))
            {
                return false;
            }
            jeton = resultat.Jeton;
            // Étape 8 : le serveur a accepté et fourni un jeton.
            return true;
        }
        public async Task<List<Carte>> RecupererCartesAsync()
        {
            // Étape 1 : respecter l'authentification préalable de la fiche.
            if (string.IsNullOrWhiteSpace(jeton))
            {
                throw new InvalidOperationException(
                "Authentifiez-vous avant de récupérer les cartes.");
            }
            List<Carte> cartes = new List<Carte>();
            int page = 1;
            int totalPages = 1;
            while (page <= totalPages)
            {
                // Étape 2 : préparer le GET de la page courante.
                string url = urlBase + "cards?page=" + page + "&pageSize=20";
                using HttpRequestMessage requete = new HttpRequestMessage(HttpMethod.Get, url);
                // Étape 3 : transmettre le jeton dans Authorization.
                requete.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", jeton);
                // Étape 4 : envoyer la requête HTTP.
                using HttpResponseMessage reponse =
                await client.SendAsync(requete);
                // Étape 5 : refuser une erreur avant désérialisation.
                Console.WriteLine("Statut cartes page " + page + " : " +
                (int)reponse.StatusCode);
                reponse.EnsureSuccessStatusCode();
                // Étape 6 : lire le corps JSON accepté.
                string corps = await reponse.Content.ReadAsStringAsync();
                JObject enveloppe = JObject.Parse(corps);
                // Étape 7 : désérialiser items, et non l'objet racine.
                if (!(enveloppe["items"] is JArray items) ||
                enveloppe["totalPages"]?.Type != JTokenType.Integer)
                {
                    throw new JsonSerializationException(
                    "items ou totalPages absent du JSON des cartes.");
                }
                List<Carte> lot = items.ToObject<List<Carte>>();
                cartes.AddRange(lot);
                totalPages = enveloppe["totalPages"].Value<int>();
                if (totalPages < 0 || totalPages > 1000)
                {
                    throw new JsonSerializationException(
                    "Nombre de pages incohérent.");
                }
                page++;
            }
            // Étape 8 : retourner toutes les cartes après les pages.
            return cartes;
        }
=======
>>>>>>> 21aed9a39e1aebb448abf920c8920c24a500a2de
        private async Task<string> LireReponseAsync(
        HttpResponseMessage reponse)
        {
            string json = await reponse.Content.ReadAsStringAsync();
<<<<<<< HEAD
=======

            if (!reponse.IsSuccessStatusCode)
            {
                ErreurApi? erreur = null;
                try
                {
                    erreur = JsonConvert
                        .DeserializeObject<ErreurApi>(json);
                }
                catch (JsonException)
                {
                    // Le serveur peut renvoyer une réponse non JSON.
                }

                if (reponse.StatusCode ==
                    System.Net.HttpStatusCode.Unauthorized)
                    throw new Exception(
                        "Connexion refusée ou expirée. Reconnectez-vous.");

                throw new Exception(erreur?.Message ??
                    "Le serveur ne peut pas traiter la demande.");
            }

            return json;
        }
        public async Task<ObservableCollection<CartePossedee>>
        RecupererCartesPossedeesAsync()
        {
            using HttpResponseMessage reponse =
                await client.GetAsync("portfolio");
            string json = await LireReponseAsync(reponse);
            Garage? garage = JsonConvert
                .DeserializeObject<Garage>(json);

            if (garage == null)
                throw new Exception("Le portefeuille est absent.");

            return garage.CartesPossedees;
        }

>>>>>>> 21aed9a39e1aebb448abf920c8920c24a500a2de

            if (!reponse.IsSuccessStatusCode)
            {
                ErreurApi? erreur = null;
                try
                {
                    erreur = JsonConvert
                        .DeserializeObject<ErreurApi>(json);
                }
                catch (JsonException)
                {
                    // Le serveur peut renvoyer une réponse non JSON.
                }

                if (reponse.StatusCode ==
                    System.Net.HttpStatusCode.Unauthorized)
                    throw new Exception(
                        "Connexion refusée ou expirée. Reconnectez-vous.");

                throw new Exception(erreur?.Message ??
                    "Le serveur ne peut pas traiter la demande.");
            }

            return json;
        }
        public async Task<ObservableCollection<CartePossedee>>
        RecupererCartesPossedeesAsync()
        {
            using HttpResponseMessage reponse =
                await client.GetAsync("portfolio");
            string json = await LireReponseAsync(reponse);
            Garage? garage = JsonConvert.DeserializeObject<Garage>(json);
            if (garage == null)
                throw new Exception("Le portefeuille est absent.");

            return garage.CartesPossedees;
        }
    }
}
