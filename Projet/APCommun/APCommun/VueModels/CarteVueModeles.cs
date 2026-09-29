using APCommun.Models;
using APCommun.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace APCommun.VueModels
{
    public partial class CarteVueModeles : ObservableObject
    {
        #region Instances
        private ServiceApi serviceApi = ServiceApi.Instance;

        [ObservableProperty]
        private ObservableCollection<CartePossedee> cartesPossedees
            = new ObservableCollection<CartePossedee>();

        [ObservableProperty]
        private CartePossedee? carteSelectionnee;

        [ObservableProperty]
        private string message = "";

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(EstDisponible))]
        private bool estOccupe;

        #endregion

        #region Proprietes

        public bool EstDisponible => !EstOccupe;

        #endregion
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
    }
}
