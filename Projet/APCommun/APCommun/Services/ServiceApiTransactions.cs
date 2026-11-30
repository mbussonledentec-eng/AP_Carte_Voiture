using APCommun.Models;
using Microsoft.Maui.Storage;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Globalization;
using System.Net.Http.Headers;
using System.Text;

namespace APCommun.Services
{
    // Achat, vente, réservation, ordres automatiques — routes issues du Swagger de l'API.
    public partial class ServiceApi
    {
        #region Routes (Swagger)
        private const string RouteAcheter = "orders/buy";                       // POST {offerId}
        private const string RouteCreerOffre = "offers";                        // POST {copyId, price}
        private static string RouteOffre(string id) => $"offers/{id}";          // PATCH {price} · DELETE
        private static string RouteReserver(string id) => $"offers/{id}/reservations"; // POST {durationMinutes}
        private static string RouteReservation(string id) => $"reservations/{id}";     // DELETE
        private const string RouteOrdres = "conditional-orders";                // GET · POST
        private static string RouteOrdre(string id) => $"conditional-orders/{id}"; // PATCH {threshold, expiresAt} · DELETE
        private const string RoutePortefeuille = "portfolio";
        private const string RouteMoi = "auth/me";
        #endregion

        // Valeurs du champ "type" des ordres conditionnels (le Swagger ne liste pas l'énumération : à ajuster si besoin)
        public const string TypeOrdreAchat = "buy";
        public const string TypeOrdreVente = "sell";
        public const int DureeReservationMinutes = 5;
        private const string CleReservations = "reservations_locales";

        private static readonly SemaphoreSlim verrouAuth = new(1, 1);

        /// <summary>Cartes déjà vues (marché, portefeuille) : sert aux listes déroulantes.</summary>
        public Dictionary<Guid, Carte> CartesConnues { get; } = new();
        public Moi? Profil { get; private set; }

        /// <summary>
        /// Jeton expiré : on se reconnecte avec les identifiants saisis sur la page de connexion.
        /// Sans connexion préalable, renvoie false (l'utilisateur doit passer par ConnexionPage).
        /// </summary>
        public async Task<bool> AssurerAuthentificationAsync()
        {
            if (EstAuthentifie) return true;
            if (identifiants == null) return false;
            await verrouAuth.WaitAsync();
            try
            {
                if (EstAuthentifie) return true;
                return await AuthentifierAsync(identifiants);
            }
            finally { verrouAuth.Release(); }
        }

        #region Profil
        public async Task<Moi> RecupererMoiAsync()
        {
            JToken? t = Analyser(await EnvoyerAsync(HttpMethod.Get, RouteMoi));
            JToken? u = Cle(t, "user") ?? t;
            Profil = new Moi
            {
                Id = Id(u, "id", "userId"),
                Username = Texte(u, "username"),
                DisplayName = Texte(u, "displayName", "name"),
                Solde = Nombre(u, "balance", "solde", "credits")
            };
            Session.Instance.MettreAJour(Profil);   // met à jour le solde en haut à droite
            return Profil;
        }
        #endregion

        #region Achat
        public async Task<List<Offre>> RecupererOffresAsync(Carte carte) =>
            ConstruireOffres(Analyser(await EnvoyerAsync(HttpMethod.Get, RouteOffres(carte.Id))), carte);

        public async Task<Recu> AcheterAsync(Offre offre, Carte? carte)
        {
            JToken? t = Analyser(await EnvoyerAsync(HttpMethod.Post, RouteAcheter, new JObject { { "offerId", offre.Id } }));
            MarquerReservationsTerminees(offre.Id);
            return new Recu
            {
                Reference = Id(t, "transactionId", "id", "reference") ?? "—",
                Montant = Nombre(t, "price", "amount", "total") ?? offre.Prix,
                Devise = offre.Devise,
                Date = Date(t, "createdAt", "date", "executedAt", "timestamp") ?? DateTime.Now,
                NomCarte = carte?.NomComplet ?? offre.NomCarte,
                Vendeur = offre.Vendeur
            };
        }
        #endregion

        #region Vente
        /// <summary>Portefeuille : chaque position correspond à un exemplaire (copyId).</summary>
        public async Task<List<PositionPortefeuille>> RecupererPortefeuilleAsync()
        {
            JToken? t = Analyser(await EnvoyerAsync(HttpMethod.Get, RoutePortefeuille));
            JToken? source = Cle(t, "positions", "items", "copies", "cards") ?? t;
            List<PositionPortefeuille> liste = new();
            foreach (JToken p in Liste(source))
            {
                Carte? c = LireCarte(Cle(p, "card")) ?? LireCarte(p);
                if (c == null) continue;
                CartesConnues[c.Id] = c;
                liste.Add(new PositionPortefeuille
                {
                    Id = Id(p, "copyId", "id", "identifiant") ?? "",
                    Carte = c,
                    Quantite = (int?)Nombre(p, "quantity", "qty", "count") ?? 1,
                    ValeurActuelle = Nombre(p, "currentValue", "value", "marketValue"),
                    CoutAcquisition = Nombre(p, "purchasePrice", "acquisitionPrice", "acquisitionCost",
                                             "boughtPrice", "buyPrice", "pricePaid", "paidPrice", "cost")
                });
            }
            return liste;
        }

        /// <summary>
        /// Prix d'achat de chaque exemplaire, lu dans l'historique (GET /transactions) :
        /// la transaction la plus récente sur un exemplaire est celle qui me l'a fait acquérir.
        /// Clé = copyId. Si la route ne répond pas, renvoie un dictionnaire vide.
        /// </summary>
        public async Task<Dictionary<string, double>> RecupererCoutsAchatAsync()
        {
            Dictionary<string, double> couts = new();
            try
            {
                JToken? t = Analyser(await EnvoyerAsync(HttpMethod.Get, "transactions"));
                var transactions = Liste(t)
                    .Select(tr => new
                    {
                        Copie = Id(tr, "copyId") ?? Id(Cle(tr, "copy"), "id"),
                        Prix = Nombre(tr, "price", "amount", "total"),
                        Date = Date(tr, "createdAt", "date", "executedAt", "timestamp") ?? DateTime.MinValue
                    })
                    .Where(tr => tr.Copie != null && tr.Prix != null)
                    .OrderBy(tr => tr.Date);

                foreach (var tr in transactions)
                    couts[tr.Copie!] = tr.Prix!.Value;   // la plus récente écrase les anciennes
            }
            catch { /* historique indisponible : le coût restera inconnu */ }
            return couts;
        }

        /// <summary>
        /// L'API n'a pas de route « mes offres » : on lit les offres de chaque carte possédée
        /// (GET /cards/{id}/offers) et on garde celles dont le vendeur est le joueur connecté.
        /// </summary>
        public async Task<List<Offre>> RecupererMesOffresAsync(IEnumerable<Carte> cartes)
        {
            Moi moi = Profil ?? await RecupererMoiAsync();
            List<Carte> distinctes = cartes.GroupBy(c => c.Id).Select(g => g.First()).ToList();

            List<Offre>[] resultats = await Task.WhenAll(distinctes.Select(async c =>
            {
                try { return await RecupererOffresAsync(c); }
                catch { return new List<Offre>(); }
            }));

            return resultats.SelectMany(x => x).Where(moi.EstVendeur).OrderBy(o => o.NomCarte).ToList();
        }

        public async Task CreerOffreAsync(PositionPortefeuille position, double prix)
        {
            if (string.IsNullOrEmpty(position.Id))
                throw new ApiException(400, "Identifiant d'exemplaire (copyId) absent du portefeuille.");
            await EnvoyerAsync(HttpMethod.Post, RouteCreerOffre,
                new JObject { { "copyId", position.Id }, { "price", prix } });
        }

        public Task ModifierOffreAsync(Offre offre, double prix) =>
            EnvoyerAsync(HttpMethod.Patch, RouteOffre(offre.Id), new JObject { { "price", prix } });

        public Task SupprimerOffreAsync(Offre offre) =>
            EnvoyerAsync(HttpMethod.Delete, RouteOffre(offre.Id));
        #endregion

        #region Réservations
        // L'API n'a pas de route « lister mes réservations » : on garde celles créées sur cet appareil.
        public async Task<Reservation> ReserverAsync(Offre offre)
        {
            JToken? t = Analyser(await EnvoyerAsync(HttpMethod.Post, RouteReserver(offre.Id),
                new JObject { { "durationMinutes", DureeReservationMinutes } }));

            Reservation r = ConstruireReservation(t, offre);
            r.ExpireLe ??= DateTime.Now.AddMinutes(DureeReservationMinutes);

            List<Reservation> locales = ChargerReservationsLocales();
            locales.Add(r);
            SauvegarderReservationsLocales(locales);
            return r;
        }

        public Task<List<Reservation>> RecupererReservationsAsync() =>
            Task.FromResult(ChargerReservationsLocales()
                .OrderByDescending(r => r.EstActive).ThenByDescending(r => r.ExpireLe).ToList());

        public async Task AnnulerReservationAsync(Reservation r)
        {
            if (!string.IsNullOrEmpty(r.Id))
                await EnvoyerAsync(HttpMethod.Delete, RouteReservation(r.Id));

            List<Reservation> locales = ChargerReservationsLocales();
            foreach (Reservation l in locales.Where(l => l.Id == r.Id && l.OffreId == r.OffreId))
                l.StatutBrut = "cancelled";
            SauvegarderReservationsLocales(locales);
        }

        private void MarquerReservationsTerminees(string offreId)
        {
            List<Reservation> locales = ChargerReservationsLocales();
            bool change = false;
            foreach (Reservation l in locales.Where(l => l.OffreId == offreId && l.EstActive))
            { l.StatutBrut = "completed"; change = true; }
            if (change) SauvegarderReservationsLocales(locales);
        }

        private static List<Reservation> ChargerReservationsLocales()
        {
            try
            {
                JToken? t = Analyser(Preferences.Default.Get(CleReservations, ""));
                return Liste(t).Select(r => new Reservation
                {
                    Id = Texte(r, "id") ?? "",
                    OffreId = Texte(r, "offreId") ?? "",
                    NomCarte = Texte(r, "nomCarte") ?? "Carte",
                    Prix = Nombre(r, "prix") ?? 0,
                    Devise = Texte(r, "devise"),
                    ExpireLe = Date(r, "expireLe"),
                    StatutBrut = Texte(r, "statut") ?? "active"
                }).ToList();
            }
            catch { return new List<Reservation>(); }
        }

        private static void SauvegarderReservationsLocales(List<Reservation> liste)
        {
            JArray tableau = new();
            foreach (Reservation r in liste.Where(r => r.ExpireLe == null || r.ExpireLe > DateTime.Now.AddDays(-1)))
            {
                tableau.Add(new JObject
                {
                    { "id", r.Id }, { "offreId", r.OffreId }, { "nomCarte", r.NomCarte },
                    { "prix", r.Prix }, { "devise", r.Devise },
                    { "expireLe", r.ExpireLe?.ToUniversalTime().ToString("o") },
                    { "statut", r.StatutBrut }
                });
            }
            Preferences.Default.Set(CleReservations, tableau.ToString(Formatting.None));
        }
        #endregion

        #region Ordres automatiques (conditional-orders)
        public async Task<List<OrdreAuto>> RecupererOrdresAsync() =>
            Liste(Analyser(await EnvoyerAsync(HttpMethod.Get, RouteOrdres)))
                .Select(ConstruireOrdre).OrderByDescending(o => o.EstActif).ToList();

        private static string? Expiration(DateTime date) =>
            date.Date.AddDays(1).AddSeconds(-1).ToUniversalTime().ToString("o");

        /// <summary>Achat : copie = null. Vente : copie = exemplaire à vendre.</summary>
        public Task CreerOrdreAsync(Carte carte, PositionPortefeuille? copie, bool achat, double seuil, DateTime expiration) =>
            EnvoyerAsync(HttpMethod.Post, RouteOrdres, new JObject
            {
                { "type", achat ? TypeOrdreAchat : TypeOrdreVente },
                { "cardId", carte.Id },
                { "copyId", achat || copie == null || string.IsNullOrEmpty(copie.Id) ? JValue.CreateNull() : new JValue(copie.Id) },
                { "threshold", seuil },
                { "quantity", 1 },
                { "expiresAt", Expiration(expiration) }
            });

        // Le Swagger n'autorise que le seuil et l'expiration en modification.
        public Task ModifierOrdreAsync(OrdreAuto ordre, double seuil, DateTime expiration) =>
            EnvoyerAsync(HttpMethod.Patch, RouteOrdre(ordre.Id),
                new JObject { { "threshold", seuil }, { "expiresAt", Expiration(expiration) } });

        public Task AnnulerOrdreAsync(OrdreAuto ordre) =>
            EnvoyerAsync(HttpMethod.Delete, RouteOrdre(ordre.Id));
        #endregion

        #region Outils
        private async Task<string?> EnvoyerAsync(HttpMethod methode, string chemin, object? corps = null, bool reessai = true)
        {
            if (!await AssurerAuthentificationAsync())
                throw new ApiException(401, "Connexion à l'API impossible.");
            try
            {
                using HttpRequestMessage requete = new(methode, new Uri(urlBase, chemin));
                requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
                if (corps != null)
                    requete.Content = new StringContent(JsonConvert.SerializeObject(corps), Encoding.UTF8, "application/json");

                using HttpResponseMessage reponse = await client.SendAsync(requete);
                Console.WriteLine($"{methode} {chemin} -> {(int)reponse.StatusCode}");

                // Jeton expiré : on se reconnecte une fois, puis on rejoue la requête.
                if ((int)reponse.StatusCode == 401 && reessai)
                {
                    jeton = "";
                    return await EnvoyerAsync(methode, chemin, corps, false);
                }

                string texte = await reponse.Content.ReadAsStringAsync();
                if (!reponse.IsSuccessStatusCode)
                    throw new ApiException((int)reponse.StatusCode, ExtraireMessage(texte));
                return texte;
            }
            catch (TaskCanceledException) { throw new ApiException(0, "Le serveur ne répond pas."); }
            catch (HttpRequestException) { throw new ApiException(0, "Impossible de joindre le serveur."); }
        }

        private static string? ExtraireMessage(string? json)
        {
            JToken? t = Analyser(json);
            return Texte(t, "message", "error", "detail", "title");
        }

        private static string? Id(JToken? t, params string[] cles) => Cle(t, cles)?.ToString();

        private static Carte? LireCarte(JToken? t)
        {
            try
            {
                Carte? c = t?.ToObject<Carte>();
                return c != null && c.Id != Guid.Empty ? c : null;
            }
            catch { return null; }
        }

        private static List<Offre> ConstruireOffres(JToken? source, Carte? carte)
        {
            List<Offre> offres = new();
            foreach (JToken o in Liste(source))
            {
                Carte? c = carte ?? LireCarte(Cle(o, "card"));
                Guid? carteId = c?.Id;
                if (carteId == null && Guid.TryParse(Id(o, "cardId"), out Guid g)) carteId = g;

                // Le vendeur peut être un objet {id, username, displayName} ou des champs à plat.
                JToken? vend = Cle(o, "seller", "owner", "user");
                bool objet = vend is JObject;
                string? nom = objet ? Texte(vend, "displayName", "username", "name")
                                    : Texte(o, "sellerName", "sellerDisplayName", "seller", "username", "owner");
                string? username = objet ? Texte(vend, "username") : Texte(o, "sellerUsername", "username");
                string? ident = objet ? Id(vend, "id", "userId") : Id(o, "sellerId", "userId", "ownerId");

                Offre offre = new()
                {
                    Id = Id(o, "id", "offerId") ?? "",
                    Vendeur = nom ?? username ?? "Vendeur anonyme",
                    VendeurUsername = username,
                    VendeurId = ident,
                    Prix = Nombre(o, "price", "amount", "unitPrice") ?? 0,
                    Quantite = (int?)Nombre(o, "quantity", "qty"),
                    Devise = Texte(o, "currency") ?? c?.Devise ?? carte?.Devise,
                    ExpireLe = Date(o, "expiresAt", "expiration", "expireAt", "expiry"),
                    CarteId = carteId,
                    NomCarte = c?.NomComplet ?? Texte(o, "cardName") ?? ""
                };
                if (offre.Prix > 0) offres.Add(offre);
            }
            return offres.OrderBy(o => o.Prix).ToList();
        }

        private static Reservation ConstruireReservation(JToken? r, Offre? offre)
        {
            Carte? c = LireCarte(Cle(r, "card"));
            return new Reservation
            {
                Id = Id(r, "id", "reservationId") ?? "",
                OffreId = Id(r, "offerId") ?? offre?.Id ?? "",
                NomCarte = c?.NomComplet ?? Texte(r, "cardName") ?? offre?.NomCarte ?? "Carte",
                Prix = Nombre(r, "price", "amount") ?? offre?.Prix ?? 0,
                Devise = Texte(r, "currency") ?? c?.Devise ?? offre?.Devise,
                ExpireLe = Date(r, "expiresAt", "expiration", "expireAt"),
                StatutBrut = (Texte(r, "status") ?? "active").ToLowerInvariant()
            };
        }

        private OrdreAuto ConstruireOrdre(JToken r)
        {
            Carte? c = LireCarte(Cle(r, "card"));
            Guid? carteId = c?.Id;
            if (carteId == null && Guid.TryParse(Id(r, "cardId"), out Guid g)) carteId = g;
            if (c == null && carteId is Guid ident && CartesConnues.TryGetValue(ident, out Carte? connue)) c = connue;
            Guid? copie = Guid.TryParse(Id(r, "copyId"), out Guid cp) ? cp : null;

            string cote = (Texte(r, "type", "side") ?? TypeOrdreAchat).ToLowerInvariant();
            return new OrdreAuto
            {
                Id = Id(r, "id", "orderId") ?? "",
                CarteId = carteId,
                CopieId = copie,
                NomCarte = c?.NomComplet ?? Texte(r, "cardName") ?? "Carte",
                EstAchat = cote.Contains("buy") || cote.Contains("achat"),
                Seuil = Nombre(r, "threshold", "triggerPrice", "targetPrice", "price") ?? 0,
                Devise = Texte(r, "currency") ?? c?.Devise,
                ExpireLe = Date(r, "expiresAt", "expiration", "expireAt"),
                Statut = Texte(r, "status") ?? "active"
            };
        }
        #endregion
    }
}
