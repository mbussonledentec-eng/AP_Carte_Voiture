using APCommun.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.Maui.Storage;

namespace APCommun.Services
{
    /// <summary>
    /// Client REST de l'API (implémente <see cref="IServiceApi"/>).
    /// Une seule instance pour toute l'application : elle est enregistrée dans l'injection
    /// de dépendances (MauiProgram) et fournie aux ViewModels par leur constructeur,
    /// sous la forme de petites interfaces par domaine (IAuthentificationService, ICatalogueService…).
    /// </summary>
    public partial class ServiceApi : IServiceApi
    {
        #region Routes (à ajuster si besoin d'après /swagger)
        private static string RouteDetail(Guid id) => $"cards/{id}";
        private static string RouteHistorique(Guid id) => $"cards/{id}/quotes?limit=50";
        private static string RouteOffres(Guid id) => $"cards/{id}/offers";
        #endregion

        #region Attributs
        private readonly HttpClient client;
        private readonly Uri urlBase;
        private readonly ISession session;
        private string jeton = string.Empty;
        private string jetonRenouvellement = string.Empty;
        private const string CleStockageJeton = "auth.access";
        private const string CleStockageRenouvellement = "auth.refresh";
        #endregion

        // Créé par l'injection de dépendances (MauiProgram), qui fournit la session (solde, bandeaux).
        public ServiceApi(ISession session)
        {
            this.session = session;
            client = new HttpClient { Timeout = ConfigurationApi.DelaiRequete };
            urlBase = new Uri(ConfigurationApi.UrlBase);
        }

        public bool EstAuthentifie => !string.IsNullOrWhiteSpace(jeton);

        /// <summary>Jeton d'accès valide pour le canal temps réel (null si la session est perdue).</summary>
        public async Task<string?> ObtenirJetonAsync() =>
            await AssurerAuthentificationAsync() ? jeton : null;

        public async Task<bool> AuthentifierAsync(AuthentificationRequete requete)
        {
            jeton = "";
            string json = JsonConvert.SerializeObject(requete);
            using StringContent contenu = new StringContent(json, Encoding.UTF8, "application/json");
            using HttpResponseMessage reponse = await client.PostAsync(urlBase + "auth/login", contenu);
            Journal.Requete("POST", "auth/login", (int)reponse.StatusCode, Journal.Correlation(reponse));   // sans le mot de passe
            if (!reponse.IsSuccessStatusCode) { return false; }

            string corps = await reponse.Content.ReadAsStringAsync();
            AuthentificationReponse resultat =
                JsonConvert.DeserializeObject<AuthentificationReponse>(corps);
            if (resultat == null || string.IsNullOrWhiteSpace(resultat.Jeton)) { return false; }

            jeton = resultat.Jeton;
            jetonRenouvellement = resultat.JetonRenouvellement ?? string.Empty;
            await SauvegarderJetonsAsync();
            return true;
        }

        /// <summary>EF002 : les jetons ne sont conservés que dans le stockage sécurisé de la plateforme.</summary>
        private async Task SauvegarderJetonsAsync()
        {
            try
            {
                await SecureStorage.Default.SetAsync(CleStockageJeton, jeton);
                if (!string.IsNullOrEmpty(jetonRenouvellement))
                    await SecureStorage.Default.SetAsync(CleStockageRenouvellement, jetonRenouvellement);
                else
                    SecureStorage.Default.Remove(CleStockageRenouvellement);
            }
            catch { /* stockage indisponible : la session reste en mémoire uniquement */ }
        }

        private static void EffacerJetonsStockes()
        {
            try
            {
                SecureStorage.Default.Remove(CleStockageJeton);
                SecureStorage.Default.Remove(CleStockageRenouvellement);
            }
            catch { }
        }

        /// <summary>EF003 : renouvelle la session avec le jeton de renouvellement (une seule tentative).</summary>
        private async Task<bool> RenouvelerJetonAsync()
        {
            if (string.IsNullOrEmpty(jetonRenouvellement)) return false;
            try
            {
                string json = JsonConvert.SerializeObject(new { refreshToken = jetonRenouvellement });
                using StringContent contenu = new StringContent(json, Encoding.UTF8, "application/json");
                using HttpResponseMessage reponse = await client.PostAsync(urlBase + "auth/refresh", contenu);
                if (!reponse.IsSuccessStatusCode) { jetonRenouvellement = string.Empty; return false; }

                AuthentificationReponse? r = JsonConvert.DeserializeObject<AuthentificationReponse>(
                    await reponse.Content.ReadAsStringAsync());
                if (r == null || string.IsNullOrWhiteSpace(r.Jeton)) return false;

                jeton = r.Jeton;
                if (!string.IsNullOrWhiteSpace(r.JetonRenouvellement)) jetonRenouvellement = r.JetonRenouvellement;
                await SauvegarderJetonsAsync();
                return true;
            }
            catch { return false; }
        }

        /// <summary>
        /// REC01 : au lancement, reprend la session mémorisée (jeton lu dans le stockage sécurisé).
        /// Renvoie false si rien n'est mémorisé ou si la session n'est plus valide.
        /// </summary>
        public async Task<bool> RestaurerSessionAsync()
        {
            try
            {
                string? acces = await SecureStorage.Default.GetAsync(CleStockageJeton);
                string? renouv = await SecureStorage.Default.GetAsync(CleStockageRenouvellement);
                if (string.IsNullOrWhiteSpace(acces) && string.IsNullOrWhiteSpace(renouv)) return false;

                jeton = acces ?? string.Empty;
                jetonRenouvellement = renouv ?? string.Empty;
                Profil = null;
                await RecupererMoiAsync();   // 401 → EnvoyerAsync tente le renouvellement une fois
                return true;
            }
            catch
            {
                Deconnexion();
                return false;
            }
        }

        #region Cartes
        /// <summary>Récupère UNE page de cartes (chargement progressif).</summary>
        public async Task<(List<Carte> Items, int TotalPages)> RecupererPageCartesAsync(
            int page, int taille = 20)
        {
            if (!EstAuthentifie)
                throw new InvalidOperationException("Authentifiez-vous avant de récupérer les cartes.");

            string json = (await GetBrutAsync($"cards?page={page}&pageSize={taille}", true))!;
            // RM012 : les montants sont lus en decimal (pas de flottant binaire)
            JObject enveloppe = JsonConvert.DeserializeObject<JObject>(json, ReglagesJson)
                ?? throw new JsonSerializationException("Réponse vide pour les cartes.");

            if (enveloppe["items"] is not JArray items ||
                enveloppe["totalPages"]?.Type != JTokenType.Integer)
            {
                throw new JsonSerializationException("items ou totalPages absent du JSON des cartes.");
            }

            int totalPages = enveloppe["totalPages"]!.Value<int>();
            if (totalPages < 0 || totalPages > 1000)
                throw new JsonSerializationException("Nombre de pages incohérent.");

            List<Carte> lot = items.ToObject<List<Carte>>() ?? new List<Carte>();
            foreach (Carte c in lot) CartesConnues[c.Id] = c;
            return (lot, totalPages);
        }

        /// <summary>Récupère toutes les cartes (toutes les pages).</summary>
        public async Task<List<Carte>> RecupererCartesAsync()
        {
            List<Carte> cartes = new List<Carte>();
            int page = 1, totalPages = 1;
            while (page <= totalPages)
            {
                var (items, total) = await RecupererPageCartesAsync(page);
                cartes.AddRange(items);
                totalPages = total;
                page++;
            }
            return cartes;
        }
        #endregion

        #region Détail d'une carte (variation, mise à jour, offres, historique)
        public async Task<DetailCarte> RecupererDetailAsync(Carte carte)
        {
            // Trois appels en parallèle ; chacun est facultatif (null si la route n'existe pas).
            Task<string?> tRacine = GetBrutAsync(RouteDetail(carte.Id), false);
            Task<string?> tHisto = GetBrutAsync(RouteHistorique(carte.Id), false);
            Task<string?> tOffres = GetBrutAsync(RouteOffres(carte.Id), false);
            await Task.WhenAll(tRacine, tHisto, tOffres);

            JToken? racine = Analyser(tRacine.Result);
            JToken? histo = Analyser(tHisto.Result) ?? Cle(racine, "history", "priceHistory", "prices");
            JToken? offres = Analyser(tOffres.Result) ?? Cle(racine, "offers", "listings");

            DetailCarte d = new DetailCarte();

            d.Historique = Liste(histo)
                .Select(p => new { Prix = Nombre(p, "price", "value", "close", "amount", "quote"),
                                   Date = Date(p, "date", "timestamp", "time", "at", "recordedAt", "createdAt", "t") })
                .Where(p => p.Prix != null && p.Date != null)
                .Select(p => new PointCours { Prix = p.Prix!.Value, Date = p.Date!.Value })
                .OrderBy(p => p.Date)
                .ToList();

            d.Offres = ConstruireOffres(offres, carte);

            // Le cours officiel est dans l'objet "quote" : { price, change, currency, timestamp, version }.
            JToken? cours = Cle(racine, "quote");
            d.PrixActuel = Nombre(cours, "price") ?? Nombre(racine, "price", "currentPrice", "lastPrice");
            d.MiseAJour = Date(cours, "timestamp")
                          ?? Date(racine, "updatedAt", "lastUpdate", "lastUpdatedAt", "lastUpdated", "priceUpdatedAt")
                          ?? d.Historique.LastOrDefault()?.Date;

            // Variation en % : valeur de l'API si fournie, sinon calculée sur l'historique.
            d.Variation = Nombre(cours, "change")
                          ?? Nombre(racine, "changePercent", "priceChangePercent", "change24hPercent",
                                    "change24h", "variation", "change");
            if (d.Variation == null && d.Historique.Count >= 2 && d.Historique[0].Prix != 0)
            {
                decimal premier = d.Historique[0].Prix, dernier = d.Historique[^1].Prix;
                d.Variation = (dernier - premier) / premier * 100;
            }
            return d;
        }
        #endregion

        #region Cours seul (actualisation de la fiche)
        /// <summary>
        /// EF021 : relit seulement le cours d'une carte (GET /cards/{id}, objet "quote").
        /// Appelé régulièrement par la fiche pour suivre le cours sans rechargement manuel.
        /// </summary>
        public async Task<CoursCarte?> RecupererCoursAsync(Guid idCarte)
        {
            string json = (await GetBrutAsync(RouteDetail(idCarte), true))!;
            JToken? racine = Analyser(json);
            return Cle(racine, "quote")?.ToObject<CoursCarte>();
        }
        #endregion

        #region Portefeuille (existant)
        public async Task<ObservableCollection<CartePossedee>> RecupererCartesPossedeesAsync()
        {
            string json = (await GetBrutAsync("portfolio", true))!;
            Garage? garage = JsonConvert.DeserializeObject<Garage>(json);
            if (garage == null) throw new Exception(Textes.Message_PortefeuilleAbsent);
            return garage.CartesPossedees;
        }
        #endregion

        #region Outils HTTP / JSON
        private async Task<string?> GetBrutAsync(string chemin, bool obligatoire)
        {
            try
            {
                using HttpRequestMessage requete = new HttpRequestMessage(HttpMethod.Get, new Uri(urlBase, chemin));
                if (EstAuthentifie)
                    requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);

                using HttpResponseMessage reponse = await client.SendAsync(requete);
                Journal.Requete("GET", chemin, (int)reponse.StatusCode, Journal.Correlation(reponse));

                if (obligatoire) return await LireReponseAsync(reponse);
                return reponse.IsSuccessStatusCode ? await reponse.Content.ReadAsStringAsync() : null;
            }
            catch when (!obligatoire)
            {
                return null;
            }
        }

        private async Task<string> LireReponseAsync(HttpResponseMessage reponse)
        {
            string json = await reponse.Content.ReadAsStringAsync();
            if (!reponse.IsSuccessStatusCode)
                throw new ApiException((int)reponse.StatusCode, ExtraireMessage(json));
            return json;
        }

        /// <summary>
        /// Lecture JSON commune : dates gardées en texte (converties ensuite en heure locale, RM011)
        /// et nombres à virgule lus en decimal (RM012).
        /// </summary>
        private static readonly JsonSerializerSettings ReglagesJson = new()
        {
            DateParseHandling = DateParseHandling.None,
            FloatParseHandling = FloatParseHandling.Decimal
        };

        private static JToken? Analyser(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                return JsonConvert.DeserializeObject<JToken>(json, ReglagesJson);
            }
            catch { return null; }
        }

        private static JToken? Cle(JToken? t, params string[] cles)
        {
            if (t is not JObject o) return null;
            foreach (string k in cles)
                if (o.TryGetValue(k, StringComparison.OrdinalIgnoreCase, out JToken? v) && v.Type != JTokenType.Null)
                    return v;
            return null;
        }

        private static IEnumerable<JToken> Liste(JToken? t)
        {
            if (t is JArray a) return a;
            if (Cle(t, "items", "points", "data", "history", "offers", "results") is JArray b) return b;
            return Enumerable.Empty<JToken>();
        }

        private static string? Texte(JToken? t, params string[] cles)
        {
            JToken? v = Cle(t, cles);
            return v?.Type == JTokenType.String ? v.Value<string>() : null;
        }

        private static decimal? Nombre(JToken? t, params string[] cles)
        {
            JToken? v = Cle(t, cles);
            if (v == null) return null;
            if (v.Type is JTokenType.Integer or JTokenType.Float) return v.Value<decimal>();
            if (v.Type == JTokenType.String &&
                decimal.TryParse(v.Value<string>(), NumberStyles.Float, CultureInfo.InvariantCulture, out decimal d))
                return d;
            return null;
        }

        private static DateTime? Date(JToken? t, params string[] cles)
        {
            JToken? v = Cle(t, cles);
            if (v == null) return null;
            if (v.Type == JTokenType.Integer)
            {
                long n = v.Value<long>();
                return (n > 100_000_000_000
                    ? DateTimeOffset.FromUnixTimeMilliseconds(n)
                    : DateTimeOffset.FromUnixTimeSeconds(n)).LocalDateTime;
            }
            if (v.Type == JTokenType.String &&
                DateTime.TryParse(v.Value<string>(), CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime d))
                return d.ToLocalTime();
            return null;
        }
        #endregion
    }
}
