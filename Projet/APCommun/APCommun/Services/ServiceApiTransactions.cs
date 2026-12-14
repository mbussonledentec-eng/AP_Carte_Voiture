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

        /// <summary>Clé de préférences propre au compte connecté (isolation entre comptes d'un même appareil).</summary>
        private string CleReservationsCompte
        {
            get
            {
                string? compte = Profil?.Id ?? Profil?.Username;
                return CleReservations + "_" + (string.IsNullOrWhiteSpace(compte) ? "anonyme" : compte.Trim().ToLowerInvariant());
            }
        }

        private void SupprimerReservationsLocales()
        {
            try
            {
                preferences.Remove(CleReservationsCompte);
                preferences.Remove(CleReservations);   // ancienne clé globale
            }
            catch { }
        }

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
            await verrouAuth.WaitAsync();
            try
            {
                if (EstAuthentifie) return true;
                if (await RenouvelerJetonAsync()) return true;
                if (identifiants == null) return false;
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
            session.MettreAJour(Profil);   // met à jour le solde en haut à droite
            return Profil;
        }
        #endregion

        #region Achat
        public async Task<List<Offre>> RecupererOffresAsync(Carte carte, CancellationToken annulation = default) =>
            ConstruireOffres(Analyser(await EnvoyerAsync(HttpMethod.Get, RouteOffres(carte.Id), annulation: annulation)), carte);

        // RM005 : seuls ces statuts finaux positifs valident un achat. Tout le reste (statut absent,
        // inconnu, en attente, en cours, échoué…) est refusé : pas de reçu.
        private static readonly string[] StatutsReussis =
            { "success", "succeeded", "successful", "completed", "complete", "confirmed", "executed", "done", "paid" };

        // Statuts « en attente » : l'issue est inconnue ; l'écran renvoie la même demande avec la même clé (DA-27).
        private static readonly string[] StatutsEnAttente =
            { "pending", "processing", "in_progress", "in-progress", "requested", "queued", "unknown" };

        /// <summary>
        /// RM005 / RM006 : le reçu n'est produit que si le serveur renvoie un statut final positif
        /// ET un identifiant de transaction. <paramref name="cleIdempotence"/> reste identique tant que
        /// la même intention d'achat est rejouée (réponse perdue, délai dépassé) : le serveur renvoie
        /// alors le résultat de la première demande, donc le reçu exact de cette offre (DA-27).
        /// </summary>
        public async Task<Recu> AcheterAsync(Offre offre, Carte? carte, string cleIdempotence)
        {
            JToken? t = Analyser(await EnvoyerAsync(HttpMethod.Post, RouteAcheter,
                new JObject { { "offerId", offre.Id } }, cleIdempotence: cleIdempotence));

            ControlerStatutAchat(Texte(t, "status", "state") ?? Texte(Cle(t, "transaction"), "status", "state"));

            string? transaction = Id(t, "transactionId", "transaction_id")
                                  ?? Id(Cle(t, "transaction"), "id")
                                  ?? Id(t, "id");
            if (string.IsNullOrWhiteSpace(transaction))
                throw new ApiException(502, "Réponse incomplète : aucun identifiant de transaction. " +
                                            "Vérifiez votre historique avant de recommencer.");

            MarquerReservationsTerminees(offre.Id);
            return new Recu
            {
                Reference = transaction,
                Montant = Nombre(t, "price", "amount", "total") ?? offre.Prix,
                Devise = offre.Devise,
                Date = Date(t, "createdAt", "date", "executedAt", "timestamp") ?? horloge.Maintenant,
                NomCarte = carte?.NomComplet ?? offre.NomCarte,
                Vendeur = offre.Vendeur
            };
        }

        /// <summary>
        /// Valide le statut renvoyé par POST /orders/buy. Absent, inconnu ou non final : exception.
        /// Un statut « en attente » est traité comme une réponse inconnue (code 502 : l'écran renvoie
        /// la même demande avec la même clé, DA-27).
        /// </summary>
        internal static void ControlerStatutAchat(string? statutBrut)
        {
            string statut = (statutBrut ?? "").Trim().ToLowerInvariant();
            if (statut.Length == 0)
                throw new ApiException(502, "Réponse incomplète : le serveur n'a indiqué aucun statut pour l'achat. " +
                                            "Vérifiez votre historique avant de recommencer.");
            if (Array.IndexOf(StatutsReussis, statut) >= 0) return;
            if (Array.IndexOf(StatutsEnAttente, statut) >= 0)
                throw new ApiException(502, "L'achat n'est pas encore confirmé par le serveur (statut : " + statut + "). " +
                                            "Vérifiez votre historique avant de recommencer.");
            if (statut is "failed" or "failure" or "rejected" or "error" or "cancelled" or "canceled" or "refused")
                throw new ApiException(409, "Le serveur a refusé l'achat (statut : " + statut + ").");
            throw new ApiException(502, "Statut d'achat inconnu : « " + statut + " ». " +
                                        "Vérifiez votre historique avant de recommencer.");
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
        public async Task<Dictionary<string, decimal>> RecupererCoutsAchatAsync()
        {
            Dictionary<string, decimal> couts = new();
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
            catch (OperationCanceledException) { throw; }   // compte changé (DA-29) : ne pas continuer avec l'ancien portefeuille
            catch { /* historique indisponible : le coût restera inconnu */ }
            return couts;
        }

        /// <summary>
        /// L'API n'a pas de route « mes offres » : on lit les offres de chaque carte possédée
        /// (GET /cards/{id}/offers) et on garde celles dont le vendeur est le joueur connecté.
        /// </summary>
        public async Task<List<Offre>> RecupererMesOffresAsync(IEnumerable<Carte> cartes)
        {
            int generation = session.Generation;
            Moi moi = Profil ?? await RecupererMoiAsync();
            List<Carte> distinctes = cartes.GroupBy(c => c.Id).Select(g => g.First()).ToList();

            List<Offre>[] resultats = await Task.WhenAll(distinctes.Select(async c =>
            {
                try { return await RecupererOffresAsync(c); }
                catch (Exception e) when (e is not OperationCanceledException) { return new List<Offre>(); }
            }));
            VerifierGeneration(generation);   // DA-29 : les offres de l'ancien compte ne sont jamais renvoyées

            return resultats.SelectMany(x => x).Where(moi.EstVendeur).OrderBy(o => o.NomCarte).ToList();
        }

        public async Task CreerOffreAsync(PositionPortefeuille position, decimal prix)
        {
            if (string.IsNullOrEmpty(position.Id))
                throw new ApiException(400, "Identifiant d'exemplaire (copyId) absent du portefeuille.");
            await EnvoyerAsync(HttpMethod.Post, RouteCreerOffre,
                new JObject { { "copyId", position.Id }, { "price", prix } });
        }

        public Task ModifierOffreAsync(Offre offre, decimal prix) =>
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
            r.ExpireLe ??= horloge.Maintenant.AddMinutes(DureeReservationMinutes);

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

        private List<Reservation> ChargerReservationsLocales()
        {
            try
            {
                JToken? t = Analyser(preferences.Get(CleReservationsCompte, ""));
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

        private void SauvegarderReservationsLocales(List<Reservation> liste)
        {
            JArray tableau = new();
            foreach (Reservation r in liste.Where(r => r.ExpireLe == null || r.ExpireLe > horloge.Maintenant.AddDays(-1)))
            {
                tableau.Add(new JObject
                {
                    { "id", r.Id }, { "offreId", r.OffreId }, { "nomCarte", r.NomCarte },
                    { "prix", r.Prix }, { "devise", r.Devise },
                    { "expireLe", r.ExpireLe?.ToUniversalTime().ToString("o") },
                    { "statut", r.StatutBrut }
                });
            }
            try { preferences.Set(CleReservationsCompte, tableau.ToString(Formatting.None)); }
            catch { /* stockage indisponible : la réservation reste valable côté serveur */ }
        }
        #endregion

        #region Ordres automatiques (conditional-orders)
        public async Task<List<OrdreAuto>> RecupererOrdresAsync() =>
            Liste(Analyser(await EnvoyerAsync(HttpMethod.Get, RouteOrdres)))
                .Select(ConstruireOrdre).OrderByDescending(o => o.EstActif).ToList();

        private static string? Expiration(DateTime date) =>
            date.Date.AddDays(1).AddSeconds(-1).ToUniversalTime().ToString("o");

        /// <summary>Achat : copie = null. Vente : copie = exemplaire à vendre.</summary>
        public Task CreerOrdreAsync(Carte carte, PositionPortefeuille? copie, bool achat, decimal seuil, DateTime expiration, int quantite = 1) =>
            EnvoyerAsync(HttpMethod.Post, RouteOrdres, new JObject
            {
                { "type", achat ? TypeOrdreAchat : TypeOrdreVente },
                { "cardId", carte.Id },
                { "copyId", achat || copie == null || string.IsNullOrEmpty(copie.Id) ? JValue.CreateNull() : new JValue(copie.Id) },
                { "threshold", seuil },
                { "quantity", quantite },
                { "expiresAt", Expiration(expiration) }
            });

        // Le Swagger n'autorise que le seuil et l'expiration en modification.
        public Task ModifierOrdreAsync(OrdreAuto ordre, decimal seuil, DateTime expiration) =>
            EnvoyerAsync(HttpMethod.Patch, RouteOrdre(ordre.Id),
                new JObject { { "threshold", seuil }, { "expiresAt", Expiration(expiration) } });

        public Task AnnulerOrdreAsync(OrdreAuto ordre) =>
            EnvoyerAsync(HttpMethod.Delete, RouteOrdre(ordre.Id));
        #endregion

        #region Outils
        /// <summary>
        /// Envoie une requête authentifiée. DA-29 : le numéro de session est noté au départ ; si l'utilisateur
        /// s'est déconnecté avant la réponse, celle-ci (ou son erreur) appartient à l'ancien compte : elle est
        /// ignorée (SessionChangeeException) et ne modifie ni le jeton, ni le profil, ni les écrans.
        /// </summary>
        private async Task<string?> EnvoyerAsync(HttpMethod methode, string chemin, object? corps = null, bool reessai = true,
                                                  string? cleIdempotence = null, CancellationToken annulation = default)
        {
            int generation = session.Generation;
            try
            {
                string? texte = await EnvoyerPourSessionAsync(generation, methode, chemin, corps, reessai, cleIdempotence, annulation);
                VerifierGeneration(generation);
                return texte;
            }
            catch (Exception) when (session.Generation != generation)
            {
                throw new SessionChangeeException();
            }
        }

        private async Task<string?> EnvoyerPourSessionAsync(int generation, HttpMethod methode, string chemin, object? corps,
                                                            bool reessai, string? cleIdempotence, CancellationToken annulation)
        {
            if (!await AssurerAuthentificationAsync())
            {
                VerifierGeneration(generation);   // déconnecté entre-temps : ne pas fermer la session du compte suivant
                SignalerSessionExpiree();
                throw new ApiException(401, "Connexion à l'API impossible.");
            }

            // RM006 / EF035 : toute création (POST) porte une clé d'idempotence, conservée lors du rejeu après 401.
            if (methode == HttpMethod.Post) cleIdempotence ??= Guid.NewGuid().ToString("N");
            string? contenu = corps == null ? null : JsonConvert.SerializeObject(corps);
            try
            {
                // Seules les lectures sont rejouées automatiquement (section 7.1) ; une écriture ne l'est jamais ici.
                using HttpResponseMessage reponse = await EnvoyerHttpAsync(() =>
                {
                    HttpRequestMessage requete = new(methode, new Uri(urlBase, chemin));
                    requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);
                    if (cleIdempotence != null)
                        requete.Headers.TryAddWithoutValidation("Idempotency-Key", cleIdempotence);
                    if (contenu != null)
                        requete.Content = new StringContent(contenu, Encoding.UTF8, "application/json");
                    return requete;
                }, methode == HttpMethod.Get, annulation);
                VerifierGeneration(generation);   // avant de toucher au jeton : il peut appartenir au compte suivant
                Journal.Requete(methode.Method, chemin, (int)reponse.StatusCode, Journal.Correlation(reponse));

                // Jeton expiré : on renouvelle la session une fois, puis on rejoue la requête (EF003, REC15).
                if ((int)reponse.StatusCode == 401 && reessai)
                {
                    jeton = "";
                    return await EnvoyerPourSessionAsync(generation, methode, chemin, corps, false, cleIdempotence, annulation);
                }

                // Toujours 401 après le renouvellement : la session est perdue (pas de boucle, EF003)
                if ((int)reponse.StatusCode == 401) SignalerSessionExpiree();

                string texte = await reponse.Content.ReadAsStringAsync(annulation);
                if (!reponse.IsSuccessStatusCode)
                    throw CreerErreur(reponse, texte);
                return texte;
            }
            catch (TaskCanceledException) when (!annulation.IsCancellationRequested) { throw new ApiException(0, "Le serveur ne répond pas."); }
            catch (HttpRequestException) { throw new ApiException(0, "Impossible de joindre le serveur."); }
        }

        /// <summary>DA-29 : la session a changé depuis l'envoi → la réponse appartient à l'ancien compte.</summary>
        private void VerifierGeneration(int generation)
        {
            if (session.Generation != generation) throw new SessionChangeeException();
        }

        public event EventHandler? SessionExpiree;

        // Prévenu seulement si une session était ouverte (profil chargé) : Deconnexion() remet
        // Profil à null, donc l'événement n'est envoyé qu'une fois et ne tourne pas en boucle.
        private void SignalerSessionExpiree()
        {
            if (Profil != null) SessionExpiree?.Invoke(this, EventArgs.Empty);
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
