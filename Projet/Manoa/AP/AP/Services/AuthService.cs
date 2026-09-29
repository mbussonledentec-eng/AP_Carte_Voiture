using System.Collections.ObjectModel;
using System.Net.Http.Headers;
using System.Text;
using Newtonsoft.Json;
using AP.Model;

namespace AP.Services;

public class AuthService
{
    #region Attributs

    private static AuthService instance = new AuthService();
    private HttpClient client;

    #endregion

    #region Constructeurs

    private AuthService()
    {
        client = new HttpClient();
        client.BaseAddress = new Uri("https://api-cartes-g4.fldsio.com/");
        client.Timeout = TimeSpan.FromSeconds(15);
    }

    #endregion

    #region Getter/Setter

    public static AuthService Instance
    {
        get { return instance; }
    }

    #endregion

    #region Methodes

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

    public async Task SeConnecterAsync(
        string identifiant, string motDePasse)
    {
        DemandeConnexion demande = new DemandeConnexion
        {
            Identifiant = identifiant,
            MotDePasse = motDePasse
        };
        string json = JsonConvert.SerializeObject(demande);
        using StringContent contenu = new StringContent(
            json, Encoding.UTF8, "application/json");
        using HttpResponseMessage reponse =
            await client.PostAsync("auth/login", contenu);
        string resultat = await LireReponseAsync(reponse);
        ReponseConnexion? connexion = JsonConvert
            .DeserializeObject<ReponseConnexion>(resultat);

        if (connexion == null ||
            string.IsNullOrWhiteSpace(connexion.JetonAcces))
            throw new Exception("Le jeton est absent.");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer", connexion.JetonAcces);
    }

    public async Task<ObservableCollection<CartePossedee>>
        RecupererCartesPossedeesAsync()
    {
        using HttpResponseMessage reponse =
            await client.GetAsync("portfolio");
        string json = await LireReponseAsync(reponse);
        Portefeuille? portefeuille = JsonConvert
            .DeserializeObject<Portefeuille>(json);

        if (portefeuille == null)
            throw new Exception("Le portefeuille est absent.");

        return portefeuille.CartesPossedees;
    }
    #endregion
}