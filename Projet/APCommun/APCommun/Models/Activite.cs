using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Maui.Graphics;

namespace APCommun.Models
{
    /// <summary>Ligne de l'historique (GET /transactions) : EF062.</summary>
    public class LigneHistorique
    {
        public string Id { get; set; } = "";
        public string TypeBrut { get; set; } = "";
        public string NomCarte { get; set; } = "Carte";
        /// <summary>Carte concernée (sert à l'historique d'une seule carte, EF054).</summary>
        public Guid? CarteId { get; set; }
        public DateTime? Date { get; set; }
        public string StatutBrut { get; set; } = "";
        public decimal? Montant { get; set; }
        public string? Devise { get; set; }

        public string TypeLibelle => TypeBrut.ToLowerInvariant() switch
        {
            "buy" or "purchase" or "bought" => "Achat",
            "sell" or "sale" or "sold" => "Vente",
            "gift" or "gift_sent" or "gift_received" => "Cadeau",
            "reservation" or "reserve" => "Réservation",
            "" => "Opération",
            var autre => char.ToUpper(autre[0]) + autre.Substring(1)
        };

        public string Icone => TypeLibelle switch
        {
            "Achat" => "🛒",
            "Vente" => "💰",
            "Cadeau" => "🎁",
            "Réservation" => "⏱️",
            _ => "🧾"
        };

        public string StatutLibelle => StatutBrut.ToLowerInvariant() switch
        {
            "success" or "succeeded" or "completed" or "complete" or "executed" or "filled" or "confirmed" => "Réussie",
            "failed" or "failure" or "rejected" or "refused" or "error" => "Échouée",
            "cancelled" or "canceled" => "Annulée",
            "pending" or "processing" => "En traitement",
            "" => "—",
            var autre => char.ToUpper(autre[0]) + autre.Substring(1)
        };

        // UX003 : le statut est toujours écrit en toutes lettres, la couleur ne fait que le renforcer.
        public Color CouleurStatut => StatutLibelle switch
        {
            "Réussie" => Color.FromArgb("#34D399"),
            "Échouée" => Color.FromArgb("#F87171"),
            "Annulée" => Color.FromArgb("#8B93B8"),
            _ => Color.FromArgb("#F59E0B")
        };

        public string MontantAffiche => Montant is decimal m ? Affichage.Prix(m, Devise) : "—";
        public string DateAffichee => Date is DateTime d ? d.ToString("g", Affichage.Fr) : "—";
    }

    public partial class NotificationApi : ObservableObject
    {
        public string Id { get; set; } = "";
        public string TypeBrut { get; set; } = "";
        public string Message { get; set; } = "";
        public DateTime? Date { get; set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(NonLue))]
        [NotifyPropertyChangedFor(nameof(EtatLibelle))]
        private bool lue;

        public bool NonLue => !Lue;
        public string EtatLibelle => Lue ? "Lue" : "Nouvelle";
        public string DateAffichee => Date is DateTime d ? d.ToString("g", Affichage.Fr) : "";
    }
}
