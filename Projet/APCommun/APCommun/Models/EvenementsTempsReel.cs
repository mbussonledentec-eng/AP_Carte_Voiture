namespace APCommun.Models
{
    /// <summary>État du canal temps réel (section 8.2 : connexion temps réel).</summary>
    public enum EtatTempsReel
    {
        Deconnecte,
        Connexion,
        Connecte,
        Reconnexion,
        Arrete
    }

    /// <summary>quote.updated : cardId, price, change, currency, timestamp, version (annexe A).</summary>
    public class CoursRecu
    {
        public Guid CarteId { get; set; }
        public decimal Prix { get; set; }
        public decimal Variation { get; set; }
        public string? Devise { get; set; }
        public DateTimeOffset? Horodatage { get; set; }
        public long Version { get; set; }

        /// <summary>Converti dans le format utilisé par Carte.Cours.</summary>
        public CoursCarte VersCours() => new CoursCarte
        {
            Prix = Prix,
            Variation = Variation,
            Devise = Devise,
            Horodatage = Horodatage,
            Version = Version
        };
    }

    /// <summary>offer.updated : offerId, cardId, status, price, version.</summary>
    public class OffreModifiee
    {
        public string OffreId { get; set; } = "";
        public Guid CarteId { get; set; }
        public string Statut { get; set; } = "";
        public decimal? Prix { get; set; }
        public long Version { get; set; }
    }

    /// <summary>reservation.updated : reservationId, status, expiresAt.</summary>
    public class ReservationModifiee
    {
        public string ReservationId { get; set; } = "";
        public string Statut { get; set; } = "";
        public DateTimeOffset? ExpireLe { get; set; }
    }

    /// <summary>order.executed : orderId, transactionId, status, executedAt.</summary>
    public class OrdreExecute
    {
        public string OrdreId { get; set; } = "";
        public string? TransactionId { get; set; }
        public string Statut { get; set; } = "";
        public DateTimeOffset? ExecuteLe { get; set; }
    }

    /// <summary>gift.received : giftId, cardId, sender, receivedAt.</summary>
    public class CadeauRecu
    {
        public string CadeauId { get; set; } = "";
        public Guid CarteId { get; set; }
        public string? Expediteur { get; set; }
        public DateTimeOffset? RecuLe { get; set; }
    }
}
