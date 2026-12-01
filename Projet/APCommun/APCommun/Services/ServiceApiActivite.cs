using APCommun.Models;
using Newtonsoft.Json.Linq;

namespace APCommun.Services
{
    // Historique (GET /transactions), notifications (GET /notifications, PATCH /notifications/{id}/read)
    // et cadeaux (POST /gifts).
    public partial class ServiceApi
    {
        public async Task<List<LigneHistorique>> RecupererHistoriqueAsync()
        {
            JToken? t = Analyser(await EnvoyerAsync(HttpMethod.Get, "transactions?page=1&pageSize=50"));
            List<LigneHistorique> lignes = new();
            foreach (JToken tr in Liste(t))
            {
                Carte? c = LireCarte(Cle(tr, "card"));
                if (c == null && Guid.TryParse(Id(tr, "cardId"), out Guid cid) && CartesConnues.TryGetValue(cid, out Carte? connue))
                    c = connue;

                lignes.Add(new LigneHistorique
                {
                    Id = Id(tr, "id", "transactionId") ?? "",
                    TypeBrut = Texte(tr, "type", "kind", "side") ?? "",
                    NomCarte = c?.NomComplet ?? Texte(tr, "cardName") ?? "Carte",
                    CarteId = c?.Id ?? (Guid.TryParse(Id(tr, "cardId"), out Guid idCarte) ? (Guid?)idCarte : null),
                    Date = Date(tr, "createdAt", "date", "executedAt", "timestamp"),
                    StatutBrut = Texte(tr, "status", "state") ?? "",
                    Montant = Nombre(tr, "price", "amount", "total"),
                    Devise = Texte(tr, "currency") ?? c?.Devise
                });
            }
            return lignes.OrderByDescending(l => l.Date ?? DateTime.MinValue).ToList();
        }

        public async Task<List<NotificationApi>> RecupererNotificationsAsync()
        {
            JToken? t = Analyser(await EnvoyerAsync(HttpMethod.Get, "notifications"));
            List<NotificationApi> liste = new();
            foreach (JToken n in Liste(t))
            {
                JToken? lue = Cle(n, "read", "isRead", "readAt");
                liste.Add(new NotificationApi
                {
                    Id = Id(n, "id", "notificationId") ?? "",
                    TypeBrut = Texte(n, "type", "kind") ?? "",
                    Message = Texte(n, "message", "title", "text") ?? "Notification",
                    Date = Date(n, "createdAt", "date", "timestamp"),
                    Lue = lue != null && (lue.Type == JTokenType.Boolean ? lue.Value<bool>() : lue.Type == JTokenType.String)
                });
            }
            return liste.OrderByDescending(x => x.Date ?? DateTime.MinValue).ToList();
        }

        public Task MarquerNotificationLueAsync(NotificationApi notification) =>
            EnvoyerAsync(HttpMethod.Patch, $"notifications/{notification.Id}/read");

        /// <summary>RM009 : transfert de propriété sans prix, le bénéficiaire est identifié par son pseudonyme.</summary>
        public Task OffrirCarteAsync(PositionPortefeuille position, string destinataire, string cleIdempotence)
        {
            if (string.IsNullOrEmpty(position.Id))
                throw new ApiException(400, "Identifiant d'exemplaire (copyId) absent du portefeuille.");
            return EnvoyerAsync(HttpMethod.Post, "gifts",
                new JObject { { "copyId", position.Id }, { "recipientUsername", destinataire } },
                cleIdempotence: cleIdempotence);
        }
    }
}
