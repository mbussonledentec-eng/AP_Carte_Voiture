using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Maui.Graphics;
using System;

namespace APCommun.Models
{
    /// <summary>Erreur renvoyée par l'API, avec un titre lisible (solde insuffisant, offre expirée…).</summary>
    public class ApiException : Exception
    {
        public int Statut { get; }
        public string Titre { get; }

        public ApiException(int statut, string? detailApi)
            : base(string.IsNullOrWhiteSpace(detailApi) ? Traduire(statut, null) : detailApi)
        {
            Statut = statut;
            Titre = Traduire(statut, detailApi);
        }

        public static string Traduire(int statut, string? api)
        {
            string a = (api ?? "").ToLowerInvariant();
            if (statut == 402 || a.Contains("insufficient") || a.Contains("solde") || a.Contains("balance"))
                return "Solde insuffisant";
            if (statut == 410 || a.Contains("expire"))
                return "Offre expirée";
            if (statut == 409 || a.Contains("reserved") || a.Contains("réserv") || a.Contains("sold") || a.Contains("vendu"))
                return "Offre indisponible";
            return statut switch
            {
                0 => "Connexion impossible",
                401 => "Session expirée",
                403 => "Action non autorisée",
                404 => "Élément introuvable",
                400 or 422 => "Demande invalide",
                >= 500 => "Erreur du serveur",
                _ => "Opération impossible"
            };
        }
    }

    public class Recu
    {
        public string Reference { get; set; } = "—";
        public string NomCarte { get; set; } = "";
        public string Vendeur { get; set; } = "";
        public double Montant { get; set; }
        public string Devise { get; set; }
        public DateTime Date { get; set; } = DateTime.Now;
        public string Statut { get; set; } = "Confirmé";

        public string MontantAffiche => Affichage.Prix(Montant, Devise);
        public string DateAffichee => Date.ToString("dd/MM/yyyy 'à' HH:mm", Affichage.Fr);
    }

    public partial class Reservation : ObservableObject
    {
        public string Id { get; set; } = "";
        public string OffreId { get; set; } = "";
        public string NomCarte { get; set; } = "Carte";
        public double Prix { get; set; }
        public string Devise { get; set; }
        public DateTime? ExpireLe { get; set; }
        public string StatutBrut { get; set; } = "active";

        public string PrixAffiche => Affichage.Prix(Prix, Devise);
        private bool Terminee => StatutBrut is "cancelled" or "canceled" or "expired" or "completed" or "purchased" or "bought";
        public bool Expiree => ExpireLe is DateTime d && d <= DateTime.Now;
        public bool EstActive => !Terminee && !Expiree;

        public string StatutLibelle => StatutBrut switch
        {
            "cancelled" or "canceled" => "Annulée",
            "completed" or "purchased" or "bought" => "Terminée",
            "expired" => "Expirée",
            _ => Expiree ? "Expirée" : "Active"
        };

        public string TempsRestantTexte =>
            EstActive && ExpireLe is DateTime d ? Affichage.Compte(d - DateTime.Now) : "—";

        public Color CouleurStatut => StatutLibelle switch
        {
            "Active" => Color.FromArgb("#34D399"),
            "Terminée" => Color.FromArgb("#A78BFA"),
            "Expirée" => Color.FromArgb("#F87171"),
            _ => Color.FromArgb("#8B93B8")
        };
        public Color FondStatut => CouleurStatut.WithAlpha(0.15f);

        /// <summary>Appelé chaque seconde pour rafraîchir le compte à rebours.</summary>
        public void Actualiser() => OnPropertyChanged(string.Empty);
    }

    public class OrdreAuto
    {
        public string Id { get; set; } = "";
        public Guid? CarteId { get; set; }
        public Guid? CopieId { get; set; }
        public string NomCarte { get; set; } = "Carte";
        public bool EstAchat { get; set; }
        public double Seuil { get; set; }
        public string Devise { get; set; }
        public DateTime? ExpireLe { get; set; }
        public string Statut { get; set; } = "active";

        public string TypeLibelle => EstAchat ? "Achat automatique" : "Vente automatique";
        public Color CouleurType => Color.FromArgb(EstAchat ? "#34D399" : "#F59E0B");
        public Color FondType => CouleurType.WithAlpha(0.15f);
        public string Condition => EstAchat
            ? $"Achète si le cours ≤ {Affichage.Prix(Seuil, Devise)}"
            : $"Vend si le cours ≥ {Affichage.Prix(Seuil, Devise)}";
        public string ExpirationAffichee => ExpireLe is DateTime d
            ? "Expire le " + d.ToString("dd/MM/yyyy", Affichage.Fr) : "Sans expiration";
        public string StatutLibelle => Statut?.ToLowerInvariant() switch
        {
            "executed" or "filled" or "completed" => "Exécuté",
            "cancelled" or "canceled" => "Annulé",
            "expired" => "Expiré",
            _ => "Actif"
        };
        public bool EstActif => StatutLibelle == "Actif";
    }

    public class PositionPortefeuille
    {
        public string Id { get; set; } = "";
        public Carte Carte { get; set; } = new();
        public int Quantite { get; set; } = 1;
        public double? ValeurActuelle { get; set; }
        /// <summary>Prix payé pour cet exemplaire (null si l'API ne le fournit pas).</summary>
        public double? CoutAcquisition { get; set; }

        public string Libelle => Quantite > 1 ? $"{Carte.NomComplet} · {Carte.Annee} (×{Quantite})" : $"{Carte.NomComplet} · {Carte.Annee}";
        public override string ToString() => Libelle;
    }
}

namespace APCommun.Models
{
    /// <summary>Profil du joueur connecté (GET /auth/me).</summary>
    public class Moi
    {
        public string? Id { get; set; }
        public string? Username { get; set; }
        public string? DisplayName { get; set; }
        public double? Solde { get; set; }

        public bool EstVendeur(Offre o) =>
            (!string.IsNullOrEmpty(Id) && string.Equals(Id, o.VendeurId, StringComparison.OrdinalIgnoreCase)) ||
            (!string.IsNullOrEmpty(Username) && (string.Equals(Username, o.VendeurUsername, StringComparison.OrdinalIgnoreCase) ||
                                                 string.Equals(Username, o.Vendeur, StringComparison.OrdinalIgnoreCase))) ||
            (!string.IsNullOrEmpty(DisplayName) && string.Equals(DisplayName, o.Vendeur, StringComparison.OrdinalIgnoreCase));
    }
}
