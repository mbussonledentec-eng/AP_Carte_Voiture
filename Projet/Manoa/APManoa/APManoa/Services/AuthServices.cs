using APManoa.Model;
using Newtonsoft.Json;
using System.Collections.ObjectModel;
using System.Net.Http.Headers;
using System.Text;

namespace APManoa.Services;

public class AuthService
{
    #region Attributs
    private static AuthService instance = new AuthService();

    public static AuthService Instance
    {
        get { return instance; }
    }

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


    #endregion

    #region Methodes

    private async Task<string> LireReponseAsync(HttpResponseMessage reponse)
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

            if (reponse.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                throw new Exception(
                    "Connexion refusée ou expirée. Reconnectez-vous.");

            throw new Exception(erreur?.Message ??
                "Le serveur ne peut pas traiter la demande.");
        }

        return json;
    }

    public async Task SeConnecterAsync(
    string identifiant,
    string motDePasse)
    {
        DemandeConnexion demande = new DemandeConnexion
        {
            Identifiant = identifiant,
            MotDePasse = motDePasse
        };

        string json = JsonConvert.SerializeObject(demande);

        using StringContent contenu = new StringContent(
            json,
            Encoding.UTF8,
            "application/json");

        using HttpResponseMessage reponse =
            await client.PostAsync("auth/login", contenu);

        string resultat = await LireReponseAsync(reponse);

        ReponseConnexion? connexion =
            JsonConvert.DeserializeObject<ReponseConnexion>(resultat);

        if (connexion == null ||
            string.IsNullOrWhiteSpace(connexion.JetonAcces))
        {
            throw new Exception("Le jeton est absent.");
        }

        await SecureStorage.Default.SetAsync(
            "accessToken",
            connexion.JetonAcces);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                connexion.JetonAcces);
    }
    public async Task InscriptionAsync(
    string username,
    string displayName,
    string password)
    {
        DemandeRegistre demande = new()
        {
            Username = username,
            DisplayName = displayName,
            Password = password
        };

        string json = JsonConvert.SerializeObject(demande);

        using StringContent contenu = new(
            json,
            Encoding.UTF8,
            "application/json");

        using HttpResponseMessage reponse =
            await client.PostAsync(
                "auth/register",
                contenu);

        await LireReponseAsync(reponse);
    }
    public void Deconnexion()
    {
        SecureStorage.Default.Remove("accessToken");

        client.DefaultRequestHeaders.Authorization = null;
    }
}
    #endregion
