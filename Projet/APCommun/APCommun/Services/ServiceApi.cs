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
        // EF022 : l'API n'accepte que « limit » ; on demande les 500 derniers points,
        // puis la fiche garde ceux de la période choisie (PeriodeCours).
        private const int PointsHistorique = 500;
        private static string RouteHistorique(Guid id) => $"cards/{id}/quotes?limit={PointsHistorique}";
        private static string RouteOffres(Guid id) => $"cards/{id}/offers";
        #endregion

        #region Attributs
        private readonly HttpClient client;
        private readonly Uri urlBase;
        private readonly ISession session;
        private readonly ISecureStorage stockageSecurise;
        private readonly IPreferences preferences;
        private readonly IHorloge horloge;
        private readonly ICacheCatalogue cacheCatalogue;
        private string jeton = string.Empty;
        private string jetonRenouvellement = string.Empty;
        private const string CleStockageJeton = "auth.access";
        private const string CleStockageRenouvellement = "auth.refresh";
        #endregion

        // Créé par l'injection de dépendances (MauiProgram) : session, client HTTP, stockage sécurisé,
        // préférences, horloge et cache local sont tous substituables dans les tests.
        public ServiceApi(ISession session, HttpClient client, ISecureStorage stockageSecurise,
                          IPreferences preferences, IHorloge horloge, ICacheCatalogue cacheCatalogue)
        {
            this.session = session;
            this.client = client;
            this.stockageSecurise = stockageSecurise;
            this.preferences = preferences;
            this.horloge = horloge;
            this.cacheCatalogue = cacheCatalogue;
            urlBase = new Uri(ConfigurationApi.UrlBase);

            // Section 12 : pas de connexion non chiffrée, sauf environnement local explicite.
            if (urlBase.Scheme != Uri.UriSchemeHttps && !urlBase.IsLoopback)
                throw new InvalidOperationException("ConfigurationApi.UrlBase doit utiliser HTTPS.");
        }

        public bool EstAuthentifie => !string.IsNullOrWhiteSpace(jeton);

        /// <summary>Jeton d'accès valide pour le canal temps réel (null si la session est perdue).</summary>
        public async Task<string?> ObtenirJetonAsync() =>
            await AssurerAuthentificationAsync() ? jeton : null;

        public async Task<bool> AuthentifierAsync(AuthentificationRequete requete)
        {
            int generation = session.Generation;
            jeton = "";
            string json = JsonConvert.SerializeObject(requete);
            using StringContent contenu = new StringContent(json, Encoding.UTF8, "application/json");
            using HttpResponseMessage reponse = await client.PostAsync(urlBase + "auth/login", contenu);
            Journal.Requete("POST", "auth/login", (int)reponse.StatusCode, Journal.Correlation(reponse));   // sans le mot de passe
            if (!reponse.IsSuccessStatusCode) { return false; }

            string corps = await reponse.Content.ReadAsStringAsync();
            AuthentificationReponse? resultat =
                JsonConvert.DeserializeObject<AuthentificationReponse>(corps);   // null si le corps est vide
            if (resultat == null || string.IsNullOrWhiteSpace(resultat.Jeton)) { return false; }
            if (session.Generation != generation) { return false; }   // déconnecté pendant l'appel (DA-29)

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
                await stockageSecurise.SetAsync(CleStockageJeton, jeton);
                if (!string.IsNullOrEmpty(jetonRenouvellement))
                    await stockageSecurise.SetAsync(CleStockageRenouvellement, jetonRenouvellement);
                else
                    stockageSecurise.Remove(CleStockageRenouvellement);
            }
            catch { /* stockage indisponible : la session reste en mémoire uniquement */ }
        }

        private void EffacerJetonsStockes()
        {
            try
            {
                stockageSecurise.Remove(CleStockageJeton);
                stockageSecurise.Remove(CleStockageRenouvellement);
            }
            catch { }
        }

        /// <summary>EF003 : renouvelle la session avec le jeton de renouvellement (une seule tentative).</summary>
        private async Task<bool> RenouvelerJetonAsync()
        {
            if (string.IsNullOrEmpty(jetonRenouvellement)) return false;
            int generation = session.Generation;
            try
            {
                string json = JsonConvert.SerializeObject(new { refreshToken = jetonRenouvellement });
                using StringContent contenu = new StringContent(json, Encoding.UTF8, "application/json");
                using HttpResponseMessage reponse = await client.PostAsync(urlBase + "auth/refresh", contenu);
                if (!reponse.IsSuccessStatusCode)
                {
                    if (session.Generation == generation) jetonRenouvellement = string.Empty;
                    return false;
                }

                AuthentificationReponse? r = JsonConvert.DeserializeObject<AuthentificationReponse>(
                    await reponse.Content.ReadAsStringAsync());
                if (r == null || string.IsNullOrWhiteSpace(r.Jeton)) return false;
                // DA-29 : déconnecté pendant le renouvellement → ce jeton est celui de l'ancien compte, on l'oublie.
                if (session.Generation != generation) return false;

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
                string? acces = await stockageSecurise.GetAsync(CleStockageJeton);
                string? renouv = await stockageSecurise.GetAsync(CleStockageRenouvellement);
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
            int page, int taille = 20, CancellationToken annulation = default)
        {
            if (!EstAuthentifie)
                throw new InvalidOperationException("Authentifiez-vous avant de récupérer les cartes.");

            string json = (await GetBrutAsync($"cards?page={page}&pageSize={taille}", true, annulation))!;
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
        public async Task<List<Carte>> RecupererCartesAsync(CancellationToken annulation = default)
        {
            List<Carte> cartes = new List<Carte>();
            int page = 1, totalPages = 1;
            while (page <= totalPages)
            {
                var (items, total) = await RecupererPageCartesAsync(page, 20, annulation);
                cartes.AddRange(items);
                totalPages = total;
                page++;
            }
            return cartes;
        }
        #endregion

        #region Détail d'une carte (variation, mise à jour, offres, historique)
        public async Task<DetailCarte> RecupererDetailAsync(Carte carte, CancellationToken annulation = default)
        {
            // Trois appels en parallèle ; chacun est facultatif (null si la route n'existe pas).
            Task<string?> tRacine = GetBrutAsync(RouteDetail(carte.Id), false, annulation);
            Task<string?> tHisto = GetBrutAsync(RouteHistorique(carte.Id), false, annulation);
            Task<string?> tOffres = GetBrutAsync(RouteOffres(carte.Id), false, annulation);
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
        public async Task<CoursCarte?> RecupererCoursAsync(Guid idCarte, CancellationToken annulation = default)
        {
            string json = (await GetBrutAsync(RouteDetail(idCarte), true, annulation))!;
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
        // Lectures (GET) : jusqu'à 3 essais avec temporisation progressive (0,5 s puis 1 s), uniquement pour
        // une coupure réseau, un délai dépassé, 429 (Retry-After respecté) ou 502/503/504 (section 7.1, ENF005).
        // Les écritures ne sont jamais rejouées ici : elles passent par la clé d'idempotence.
        private const int EssaisLecture = 3;

        private static bool EstTransitoire(HttpResponseMessage reponse)
        {
            int code = (int)reponse.StatusCode;
            return code is 429 or 502 or 503 or 504;
        }

        private static TimeSpan AttenteAvantReprise(HttpResponseMessage? reponse, int essai)
        {
            if (reponse?.Headers.RetryAfter?.Delta is TimeSpan delta && delta > TimeSpan.Zero)
                return delta <= TimeSpan.FromSeconds(5) ? delta : TimeSpan.FromSeconds(5);
            return TimeSpan.FromMilliseconds(500 * Math.Pow(2, essai - 1));
        }

        /// <summary>
        /// Envoie une requête neuve à chaque essai, avec un identifiant de corrélation (en-tête X-Correlation-Id)
        /// propagé au serveur et repris dans le journal. Annulable : écran quitté ou recherche remplacée.
        /// </summary>
        private async Task<HttpResponseMessage> EnvoyerHttpAsync(Func<HttpRequestMessage> creer, bool rejouable, CancellationToken annulation)
        {
            int essais = rejouable ? EssaisLecture : 1;
            for (int essai = 1; ; essai++)
            {
                annulation.ThrowIfCancellationRequested();
                using HttpRequestMessage requete = creer();
                requete.Headers.TryAddWithoutValidation("X-Correlation-Id", Guid.NewGuid().ToString("N"));
                try
                {
                    HttpResponseMessage reponse = await client.SendAsync(requete, annulation);
                    if (essai < essais && EstTransitoire(reponse))
                    {
                        TimeSpan attente = AttenteAvantReprise(reponse, essai);
                        reponse.Dispose();
                        await Task.Delay(attente, annulation);
                        continue;
                    }
                    return reponse;
                }
                catch (HttpRequestException) when (essai < essais)
                {
                    await Task.Delay(AttenteAvantReprise(null, essai), annulation);
                }
                catch (TaskCanceledException) when (!annulation.IsCancellationRequested && essai < essais)
                {
                    await Task.Delay(AttenteAvantReprise(null, essai), annulation);   // délai dépassé : nouvel essai
                }
            }
        }

        /// <summary>Lecture (GET) protégée comme EnvoyerAsync : une réponse arrivée après une déconnexion est ignorée (DA-29).</summary>
        private async Task<string?> GetBrutAsync(string chemin, bool obligatoire, CancellationToken annulation = default)
        {
            int generation = session.Generation;
            try
            {
                string? texte = await LireAsync(chemin, obligatoire, annulation);
                VerifierGeneration(generation);
                return texte;
            }
            catch (Exception) when (session.Generation != generation)
            {
                throw new SessionChangeeException();
            }
        }

        private async Task<string?> LireAsync(string chemin, bool obligatoire, CancellationToken annulation)
        {
            try
            {
                using HttpResponseMessage reponse = await EnvoyerHttpAsync(() =>
                {
                    HttpRequestMessage requete = new(HttpMethod.Get, new Uri(urlBase, chemin));
                    if (EstAuthentifie)
                        requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
                    return requete;
                }, true, annulation);
                Journal.Requete("GET", chemin, (int)reponse.StatusCode, Journal.Correlation(reponse));

                if (obligatoire) return await LireReponseAsync(reponse, annulation);
                return reponse.IsSuccessStatusCode ? await reponse.Content.ReadAsStringAsync(annulation) : null;
            }
            catch (TaskCanceledException) when (obligatoire && !annulation.IsCancellationRequested)
            {
                throw new ApiException(0, "Le serveur ne répond pas.");
            }
            catch (HttpRequestException) when (obligatoire)
            {
                throw new ApiException(0, "Impossible de joindre le serveur.");
            }
            catch (OperationCanceledException) when (annulation.IsCancellationRequested)
            {
                throw;   // écran quitté : l'appelant ignore l'annulation
            }
            catch when (!obligatoire)
            {
                return null;
            }
        }

        private async Task<string> LireReponseAsync(HttpResponseMessage reponse, CancellationToken annulation = default)
        {
            string json = await reponse.Content.ReadAsStringAsync(annulation);
            if (!reponse.IsSuccessStatusCode)
                throw CreerErreur(reponse, json);
            return json;
        }

        /// <summary>
        /// Format d'erreur recommandé (annexe A) : { code, message, correlationId, errors[] }.
        /// Le code métier sert à choisir le message et l'action de reprise (CatalogueErreurs).
        /// </summary>
        private static ApiException CreerErreur(HttpResponseMessage reponse, string? corps)
        {
            JToken? t = Analyser(corps);
            string? code = Texte(t, "code", "errorCode");
            string? message = Texte(t, "message", "error", "detail", "title");
            string? correlation = Texte(t, "correlationId") ?? Journal.Correlation(reponse);
            return new ApiException((int)reponse.StatusCode, message, code, correlation, ExtraireErreurs(Cle(t, "errors")));
        }

        private static List<string> ExtraireErreurs(JToken? t)
        {
            List<string> messages = new();
            switch (t)
            {
                case JArray tableau:
                    foreach (JToken e in tableau)
                        messages.AddRange(e.Type == JTokenType.String
                            ? new List<string> { e.ToString() }
                            : new List<string> { Texte(e, "message", "description") ?? e.ToString(Formatting.None) });
                    break;
                case JObject objet:   // { "champ": ["message", ...] }
                    foreach (JProperty p in objet.Properties())
                        messages.AddRange(ExtraireErreurs(p.Value));
                    break;
                case JValue valeur when valeur.Type == JTokenType.String:
                    messages.Add(valeur.ToString());
                    break;
            }
            return messages;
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
