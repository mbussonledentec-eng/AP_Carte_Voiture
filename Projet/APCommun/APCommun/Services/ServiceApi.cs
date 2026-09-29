using APCommun.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace APCommun.Services
{
    public class ServiceApi
    {
        #region Attributs

        private static ServiceApi instance = new ServiceApi();
        private HttpClient client;

        #endregion
        private ServiceApi()
        {
            client = new HttpClient();
            client.BaseAddress = new Uri(
                "https://api-cartes-g4.fldsio.com/");
            client.Timeout = TimeSpan.FromSeconds(15);
        }
        public static ServiceApi Instance
        {
            get { return instance; }
        }
        private async Task<string> LireReponseAsync(
        HttpResponseMessage reponse)
        {
            string json = await reponse.Content.ReadAsStringAsync();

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


    }
}
