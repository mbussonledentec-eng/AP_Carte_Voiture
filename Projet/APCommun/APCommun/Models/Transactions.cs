using APCommun.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Maui.Graphics;
using System;
using System.Collections.Generic;

namespace APCommun.Models
{
    /// <summary>Erreur renvoyée par l'API, avec un titre lisible (solde insuffisant, offre expirée…).</summary>
    public class ApiException : Exception
    {
        public int Statut { get; }
        public string Titre { get; }

        /// <summary>Code métier stable renvoyé par l'API (ex. OFFER_NOT_AVAILABLE), s'il existe.</summary>
        public string? Code { get; }

        /// <summary>Identifiant de corrélation du serveur ou de la requête : à citer pour le diagnostic.</summary>
        public string? CorrelationId { get; }

        /// <summary>Erreurs de validation champ par champ, si l'API en fournit.</summary>
        public IReadOnlyList<string> Erreurs { get; }

        /// <summary>Action de reprise proposée à l'utilisateur.</summary>
        public string Reprise { get; }

        public ApiException(int statut, string? detailApi, string? code = null, string? correlationId = null,
                            IReadOnlyList<string>? erreurs = null)
            : base(MessageUtilisateur(statut, detailApi, code, correlationId))
        {
            Statut = statut;
            Code = code;
            CorrelationId = correlationId;
            Erreurs = erreurs ?? Array.Empty<string>();
            Titre = CatalogueErreurs.Chercher(code)?.Titre ?? Traduire(statut, detailApi);
            Reprise = CatalogueErreurs.Chercher(code)?.Reprise ?? CatalogueErreurs.RepriseParStatut(statut);
        }

        // Section 12 : un code connu donne un message maîtrisé ; une panne serveur n'expose pas son détail interne.
        private static string MessageUtilisateur(int statut, string? detailApi, string? code, string? correlationId)
        {
            if (CatalogueErreurs.Chercher(code) is { } connue) return connue.Message;
            string texte = statut >= 500 || string.IsNullOrWhiteSpace(detailApi) ? Traduire(statut, null) : detailApi!;
            if (statut >= 500 && !string.IsNullOrWhiteSpace(correlationId))
                texte += $" (référence {correlationId![..Math.Min(8, correlationId.Length)]})";
            return texte;
        }

        public static string Traduire(int statut, string? api)
        {
            string a = (api ?? "").ToLowerInvariant();
            if (statut == 402 || a.Contains("insufficient") || a.Contains("solde") || a.Contains("balance"))
                return Textes.Erreur_SoldeInsuffisant;
            if (statut == 410 || a.Contains("expire"))
                return Textes.Erreur_OffreExpiree;
            if (statut == 409 || a.Contains("reserved") || a.Contains("réserv") || a.Contains("sold") || a.Contains("vendu"))
                return Textes.Erreur_OffreIndisponible;
            return statut switch
            {
                0 => Textes.Erreur_ConnexionImpossible,
                401 => Textes.Erreur_SessionExpiree,
                403 => Textes.Erreur_NonAutorise,
                404 => Textes.Erreur_Introuvable,
                400 or 422 => Textes.Erreur_DemandeInvalide,
                >= 500 => Textes.Erreur_Serveur,
                _ => Textes.Erreur_OperationImpossible
            };
        }
    }

    public class Recu
    {
        public string Reference { get; set; } = "—";
        public string NomCarte { get; set; } = "";
        public string Vendeur { get; set; } = "";
        public decimal Montant { get; set; }
        public string Devise { get; set; }
        public DateTime Date { get; set; } = APCommun.Services.Horloge.Maintenant;
        public string Statut { get; set; } = "Confirmé";

        public string MontantAffiche => Affichage.Prix(Montant, Devise);
        public string DateAffichee => Date.ToString("g", Affichage.Fr);
    }

    public partial class Reservation : ObservableObject
    {
        public string Id { get; set; } = "";
        public string OffreId { get; set; } = "";
        public string NomCarte { get; set; } = "Carte";
        public decimal Prix { get; set; }
        public string Devise { get; set; }
        public DateTime? ExpireLe { get; set; }
        public string StatutBrut { get; set; } = "active";

        public string PrixAffiche => Affichage.Prix(Prix, Devise);
        private bool Terminee => StatutBrut is "cancelled" or "canceled" or "expired" or "completed" or "purchased" or "bought";
        public bool Expiree => ExpireLe is DateTime d && d <= APCommun.Services.Horloge.Maintenant;
        public bool EstActive => !Terminee && !Expiree;

        public string StatutLibelle => StatutBrut switch
        {
            "cancelled" or "canceled" => "Annulée",
            "completed" or "purchased" or "bought" => "Terminée",
            "expired" => "Expirée",
            _ => Expiree ? "Expirée" : "Active"
        };

        public string TempsRestantTexte =>
            EstActive && ExpireLe is DateTime d ? Affichage.Compte(d - APCommun.Services.Horloge.Maintenant) : "—";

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
        public decimal Seuil { get; set; }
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
            ? "Expire le " + d.ToString("d", Affichage.Fr) : "Sans expiration";
        // EF042 : les états actif, en cours d'exécution, exécuté, annulé, expiré et rejeté sont distingués
        public string StatutLibelle => Statut?.ToLowerInvariant() switch
        {
            "executed" or "filled" or "completed" => "Exécuté",
            "executing" or "processing" or "pending" => "En cours d'exécution",
            "cancelled" or "canceled" => "Annulé",
            "expired" => "Expiré",
            "rejected" or "failed" or "refused" => "Rejeté",
            _ => "Actif"
        };
        public bool EstActif => StatutLibelle == "Actif";

        /// <summary>RM007 : modification et annulation seulement dans un état autorisé.</summary>
        public bool PeutEtreModifie => EstActif;

        public Color CouleurStatut => StatutLibelle switch
        {
            "Actif" => Color.FromArgb("#34D399"),
            "En cours d'exécution" => Color.FromArgb("#FBBF24"),
            "Exécuté" => Color.FromArgb("#A78BFA"),
            "Rejeté" => Color.FromArgb("#F87171"),
            _ => Color.FromArgb("#8B93B8")
        };
    }

    public class PositionPortefeuille
    {
        public string Id { get; set; } = "";
        public Carte Carte { get; set; } = new();
        public int Quantite { get; set; } = 1;
        public decimal? ValeurActuelle { get; set; }
        /// <summary>Prix payé pour cet exemplaire (null si l'API ne le fournit pas).</summary>
        public decimal? CoutAcquisition { get; set; }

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
        public decimal? Solde { get; set; }

        public bool EstVendeur(Offre o) =>
            (!string.IsNullOrEmpty(Id) && string.Equals(Id, o.VendeurId, StringComparison.OrdinalIgnoreCase)) ||
            (!string.IsNullOrEmpty(Username) && (string.Equals(Username, o.VendeurUsername, StringComparison.OrdinalIgnoreCase) ||
                                                 string.Equals(Username, o.Vendeur, StringComparison.OrdinalIgnoreCase))) ||
            (!string.IsNullOrEmpty(DisplayName) && string.Equals(DisplayName, o.Vendeur, StringComparison.OrdinalIgnoreCase));
    }
}
