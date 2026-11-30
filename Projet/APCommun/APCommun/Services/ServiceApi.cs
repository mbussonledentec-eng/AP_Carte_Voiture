using APCommun.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Net.Http.Headers;
using System.Text;

namespace APCommun.Services
{
    public partial class ServiceApi
    {
        #region Routes (à ajuster si besoin d'après /swagger)
        private static string RouteDetail(Guid id) => $"cards/{id}";
        private static string RouteHistorique(Guid id) => $"cards/{id}/quotes?limit=50";
        private static string RouteOffres(Guid id) => $"cards/{id}/offers";
        #endregion

        #region Attributs
        private static ServiceApi instance = new ServiceApi();
        private HttpClient client;
        private Uri urlBase;
        private string jeton = string.Empty;
        #endregion

        private ServiceApi()
        {
            client = new HttpClient();
            urlBase = new Uri("https://api-cartes-g4.fldsio.com/");
            client.Timeout = TimeSpan.FromSeconds(15);
        }

        public static ServiceApi Instance => instance;

        public bool EstAuthentifie => !string.IsNullOrWhiteSpace(jeton);

        public async Task<bool> AuthentifierAsync(AuthentificationRequete requete)
        {
            jeton = "";
            string json = JsonConvert.SerializeObject(requete);
            using StringContent contenu = new StringContent(json, Encoding.UTF8, "application/json");
            using HttpResponseMessage reponse = await client.PostAsync(urlBase + "auth/login", contenu);
            Console.WriteLine("Statut authentification : " + (int)reponse.StatusCode);
            if (!reponse.IsSuccessStatusCode) { return false; }

            string corps = await reponse.Content.ReadAsStringAsync();
            AuthentificationReponse resultat =
                JsonConvert.DeserializeObject<AuthentificationReponse>(corps);
            if (resultat == null || string.IsNullOrWhiteSpace(resultat.Jeton)) { return false; }

            jeton = resultat.Jeton;
            return true;
        }

        #region Cartes
        /// <summary>Récupère UNE page de cartes (chargement progressif).</summary>
        public async Task<(List<Carte> Items, int TotalPages)> RecupererPageCartesAsync(
            int page, int taille = 20)
        {
            if (!EstAuthentifie)
                throw new InvalidOperationException("Authentifiez-vous avant de récupérer les cartes.");

            string json = (await GetBrutAsync($"cards?page={page}&pageSize={taille}", true))!;
            JObject enveloppe = JObject.Parse(json);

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

            d.PrixActuel = Nombre(racine, "price", "currentPrice", "lastPrice");
            d.MiseAJour = Date(racine, "updatedAt", "lastUpdate", "lastUpdatedAt", "lastUpdated", "priceUpdatedAt")
                          ?? d.Historique.LastOrDefault()?.Date;

            // Variation en % : valeur de l'API si fournie, sinon calculée sur l'historique.
            d.Variation = Nombre(racine, "changePercent", "priceChangePercent", "change24hPercent",
                                 "change24h", "variation", "change");
            if (d.Variation == null && d.Historique.Count >= 2 && d.Historique[0].Prix != 0)
            {
                double premier = d.Historique[0].Prix, dernier = d.Historique[^1].Prix;
                d.Variation = (dernier - premier) / premier * 100;
            }
            return d;
        }
        #endregion

        #region Portefeuille (existant)
        public async Task<ObservableCollection<CartePossedee>> RecupererCartesPossedeesAsync()
        {
            string json = (await GetBrutAsync("portfolio", true))!;
            Garage? garage = JsonConvert.DeserializeObject<Garage>(json);
            if (garage == null) throw new Exception("Le portefeuille est absent.");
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
                Console.WriteLine($"GET {chemin} -> {(int)reponse.StatusCode}");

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

        private static JToken? Analyser(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                return JsonConvert.DeserializeObject<JToken>(json,
                    new JsonSerializerSettings { DateParseHandling = DateParseHandling.None });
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

        private static double? Nombre(JToken? t, params string[] cles)
        {
            JToken? v = Cle(t, cles);
            if (v == null) return null;
            if (v.Type is JTokenType.Integer or JTokenType.Float) return v.Value<double>();
            if (v.Type == JTokenType.String &&
                double.TryParse(v.Value<string>(), NumberStyles.Float, CultureInfo.InvariantCulture, out double d))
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
