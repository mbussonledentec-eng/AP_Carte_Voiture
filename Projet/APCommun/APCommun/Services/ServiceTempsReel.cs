using APCommun.Models;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Maui.ApplicationModel;
using System.Globalization;
using System.Text.Json;

namespace APCommun.Services
{
    /// <summary>
    /// Client temps réel SignalR (section 7.2, annexe A) sur /hubs/market.
    /// - connexion après authentification, avec le jeton d'accès ;
    /// - reconnexion avec temporisation progressive (0 s, 2 s, 5 s, 10 s, puis 30 s) ;
    /// - après chaque (re)connexion, événement Resynchronisation : les écrans relisent l'état par REST ;
    /// - événements appliqués sur le thread d'interface.
    /// </summary>
    public class ServiceTempsReel : ITempsReel
    {
        #region Noms des événements serveur
        // Noms de l'annexe A. Les variantes couvrent les écritures courantes côté serveur
        // (« QuoteUpdated », « quoteUpdated ») : à ajuster si le contrat réel en utilise d'autres.
        private static readonly string[] NomsCours = { "quote.updated", "QuoteUpdated", "quoteUpdated" };
        private static readonly string[] NomsOffre = { "offer.updated", "OfferUpdated", "offerUpdated" };
        private static readonly string[] NomsReservation = { "reservation.updated", "ReservationUpdated", "reservationUpdated" };
        private static readonly string[] NomsOrdre = { "order.executed", "OrderExecuted", "orderExecuted" };
        private static readonly string[] NomsCadeau = { "gift.received", "GiftReceived", "giftReceived" };
        #endregion

        #region Attributs
        private readonly IAuthentificationService api;
        private readonly IHorloge horloge;
        private HubConnection? connexion;
        private CancellationTokenSource? arret;
        private readonly SemaphoreSlim verrou = new(1, 1);
        private EtatTempsReel etat = EtatTempsReel.Deconnecte;

        // Augmente à chaque arrêt (déconnexion, passage en arrière-plan) : un message de l'ancienne
        // connexion encore en attente sur le thread d'interface est ignoré (DA-29).
        private int numeroConnexion;
        #endregion

        public ServiceTempsReel(IAuthentificationService api, IHorloge horloge)
        {
            this.api = api;
            this.horloge = horloge;
        }

        #region Propriétés et événements
        public EtatTempsReel Etat => etat;
        public DateTime DernierEvenement { get; private set; } = DateTime.MinValue;

        public event EventHandler<EtatTempsReel>? EtatChange;
        public event EventHandler<CoursRecu>? CoursMisAJour;
        public event EventHandler<OffreModifiee>? OffreMiseAJour;
        public event EventHandler<ReservationModifiee>? ReservationMiseAJour;
        public event EventHandler<OrdreExecute>? OrdreExecuteRecu;
        public event EventHandler<CadeauRecu>? CadeauArrive;
        public event EventHandler? Resynchronisation;
        #endregion

        #region Démarrage / arrêt
        public async Task DemarrerAsync()
        {
            await verrou.WaitAsync();
            try
            {
                if (connexion != null) return;   // déjà démarré : pas de doublon d'abonnements

                arret = new CancellationTokenSource();
                connexion = Construire();
                _ = BoucleConnexionAsync(connexion, arret.Token);
            }
            finally { verrou.Release(); }
        }

        public async Task ArreterAsync()
        {
            await verrou.WaitAsync();
            try
            {
                arret?.Cancel();
                arret = null;
                numeroConnexion++;
                if (connexion != null)
                {
                    HubConnection ancienne = connexion;
                    connexion = null;
                    try { await ancienne.StopAsync(); } catch { }
                    await ancienne.DisposeAsync();
                }
                ChangerEtat(EtatTempsReel.Arrete);
            }
            finally { verrou.Release(); }
        }

        private HubConnection Construire()
        {
            Uri url = new Uri(new Uri(ConfigurationApi.UrlBase), ConfigurationApi.RouteHubMarche);

            HubConnection c = new HubConnectionBuilder()
                .WithUrl(url, options =>
                {
                    // Le jeton est demandé à chaque (re)connexion : il est renouvelé s'il a expiré.
                    options.AccessTokenProvider = () => api.ObtenirJetonAsync();
                })
                .WithAutomaticReconnect(new TemporisationProgressive())
                .Build();

            foreach (string nom in NomsCours)
                c.On<JsonElement>(nom, e => Publier(() => CoursMisAJour?.Invoke(this, LireCours(e))));
            foreach (string nom in NomsOffre)
                c.On<JsonElement>(nom, e => Publier(() => OffreMiseAJour?.Invoke(this, LireOffre(e))));
            foreach (string nom in NomsReservation)
                c.On<JsonElement>(nom, e => Publier(() => ReservationMiseAJour?.Invoke(this, LireReservation(e))));
            foreach (string nom in NomsOrdre)
                c.On<JsonElement>(nom, e => Publier(() => OrdreExecuteRecu?.Invoke(this, LireOrdre(e))));
            foreach (string nom in NomsCadeau)
                c.On<JsonElement>(nom, e => Publier(() => CadeauArrive?.Invoke(this, LireCadeau(e))));

            c.Reconnecting += erreur =>
            {
                ChangerEtat(EtatTempsReel.Reconnexion);
                return Task.CompletedTask;
            };
            c.Reconnected += idConnexion =>
            {
                ChangerEtat(EtatTempsReel.Connecte);
                // Section 7.2 : après une reconnexion, on recharge l'état de référence par REST.
                MainThread.BeginInvokeOnMainThread(() => Resynchronisation?.Invoke(this, EventArgs.Empty));
                return Task.CompletedTask;
            };
            // Paramètre nommé « erreur » et pas « _ » : avec un seul « _ », C# en fait un vrai paramètre,
            // et la ligne « _ = BoucleConnexionAsync(...) » essaierait d'y ranger une Task.
            c.Closed += erreur =>
            {
                // Les tentatives automatiques ont échoué : on relance la boucle (sauf arrêt volontaire).
                if (arret != null && !arret.IsCancellationRequested && connexion == c)
                    _ = BoucleConnexionAsync(c, arret.Token);
                else
                    ChangerEtat(EtatTempsReel.Deconnecte);
                return Task.CompletedTask;
            };
            return c;
        }

        /// <summary>Première connexion (et relance après fermeture) avec temporisation progressive.</summary>
        private async Task BoucleConnexionAsync(HubConnection c, CancellationToken jeton)
        {
            int essai = 0;
            while (!jeton.IsCancellationRequested)
            {
                try
                {
                    ChangerEtat(essai == 0 ? EtatTempsReel.Connexion : EtatTempsReel.Reconnexion);
                    await c.StartAsync(jeton);
                    ChangerEtat(EtatTempsReel.Connecte);
                    MainThread.BeginInvokeOnMainThread(() => Resynchronisation?.Invoke(this, EventArgs.Empty));
                    return;
                }
                catch (OperationCanceledException) { return; }
                catch
                {
                    ChangerEtat(EtatTempsReel.Reconnexion);
                    TimeSpan delai = TemporisationProgressive.Delai(essai++);
                    try { await Task.Delay(delai, jeton); }
                    catch (OperationCanceledException) { return; }
                }
            }
        }

        private void ChangerEtat(EtatTempsReel nouvel)
        {
            if (etat == nouvel) return;
            etat = nouvel;
            MainThread.BeginInvokeOnMainThread(() => EtatChange?.Invoke(this, nouvel));
        }

        private void Publier(Action action)
        {
            int numero = numeroConnexion;
            DernierEvenement = horloge.Maintenant;
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (numero != numeroConnexion) return;   // reçu avant l'arrêt, traité après : ignoré
                try { action(); }
                catch { /* un message mal formé ne doit pas arrêter l'application (ENF005) */ }
            });
        }
        #endregion

        #region Lecture des messages
        // internal (et non private) : vérifiées par les tests unitaires (APCommun.Tests)
        internal static CoursRecu LireCours(JsonElement e) => new()
        {
            CarteId = LireGuid(e, "cardId"),
            Prix = Nombre(e, "price") ?? 0,
            Variation = Nombre(e, "change") ?? 0,
            Devise = Texte(e, "currency"),
            Horodatage = Date(e, "timestamp"),
            Version = (long)(Nombre(e, "version") ?? 0)
        };

        internal static OffreModifiee LireOffre(JsonElement e) => new()
        {
            OffreId = Texte(e, "offerId") ?? "",
            CarteId = LireGuid(e, "cardId"),
            Statut = Texte(e, "status") ?? "",
            Prix = Nombre(e, "price"),
            Version = (long)(Nombre(e, "version") ?? 0)
        };

        internal static ReservationModifiee LireReservation(JsonElement e) => new()
        {
            ReservationId = Texte(e, "reservationId") ?? "",
            Statut = Texte(e, "status") ?? "",
            ExpireLe = Date(e, "expiresAt")
        };

        internal static OrdreExecute LireOrdre(JsonElement e) => new()
        {
            OrdreId = Texte(e, "orderId") ?? "",
            TransactionId = Texte(e, "transactionId"),
            Statut = Texte(e, "status") ?? "",
            ExecuteLe = Date(e, "executedAt")
        };

        internal static CadeauRecu LireCadeau(JsonElement e)
        {
            // « sender » peut être un texte ou un objet { username, displayName }
            string? expediteur = Texte(e, "sender");
            if (expediteur == null && Propriete(e, "sender") is JsonElement s && s.ValueKind == JsonValueKind.Object)
                expediteur = Texte(s, "displayName") ?? Texte(s, "username");

            return new CadeauRecu
            {
                CadeauId = Texte(e, "giftId") ?? "",
                CarteId = LireGuid(e, "cardId"),
                Expediteur = expediteur,
                RecuLe = Date(e, "receivedAt")
            };
        }

        private static JsonElement? Propriete(JsonElement e, string nom)
        {
            if (e.ValueKind != JsonValueKind.Object) return null;
            foreach (JsonProperty p in e.EnumerateObject())
                if (string.Equals(p.Name, nom, StringComparison.OrdinalIgnoreCase))
                    return p.Value;
            return null;
        }

        private static string? Texte(JsonElement e, string nom) =>
            Propriete(e, nom) is JsonElement v
                ? v.ValueKind switch
                {
                    JsonValueKind.String => v.GetString(),
                    JsonValueKind.Number => v.GetRawText(),
                    _ => null
                }
                : null;

        // RM012 : les montants sont lus directement en decimal
        private static decimal? Nombre(JsonElement e, string nom)
        {
            if (Propriete(e, nom) is not JsonElement v) return null;
            if (v.ValueKind == JsonValueKind.Number && v.TryGetDecimal(out decimal d)) return d;
            if (v.ValueKind == JsonValueKind.String &&
                decimal.TryParse(v.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out decimal t)) return t;
            return null;
        }

        private static Guid LireGuid(JsonElement e, string nom) =>
            Guid.TryParse(Texte(e, nom), out Guid g) ? g : Guid.Empty;

        // RM011 : dates reçues en UTC, converties plus tard dans le fuseau de l'appareil
        private static DateTimeOffset? Date(JsonElement e, string nom) =>
            DateTimeOffset.TryParse(Texte(e, nom), CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out DateTimeOffset d) ? d : null;
        #endregion

        /// <summary>Temporisation progressive des reconnexions : 0 s, 2 s, 5 s, 10 s, puis 30 s.</summary>
        internal class TemporisationProgressive : IRetryPolicy
        {
            private static readonly TimeSpan[] Paliers =
            {
                TimeSpan.Zero, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5),
                TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30)
            };

            public static TimeSpan Delai(int essai) => Paliers[Math.Min(essai, Paliers.Length - 1)];

            // On ne s'arrête jamais : la boucle continue toutes les 30 s tant que l'utilisateur est connecté.
            public TimeSpan? NextRetryDelay(RetryContext contexte) =>
                Delai((int)Math.Min(contexte.PreviousRetryCount, int.MaxValue));
        }
    }
}
