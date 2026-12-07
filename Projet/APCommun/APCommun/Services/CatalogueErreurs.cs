namespace APCommun.Services
{
    /// <summary>
    /// Catalogue des erreurs métier (section 9.3) : un code stable renvoyé par l'API devient un titre,
    /// un message pour l'utilisateur et une action de reprise. Le message technique du serveur n'est
    /// jamais affiché tel quel pour un code connu. Voir aussi Documentation/CatalogueErreurs.md.
    /// </summary>
    public static class CatalogueErreurs
    {
        public sealed record Entree(string Titre, string Message, string Reprise);

        private static readonly Dictionary<string, Entree> Table = new(StringComparer.OrdinalIgnoreCase)
        {
            ["OFFER_NOT_AVAILABLE"]   = new("Offre indisponible", "Cette offre vient d'être vendue, réservée ou retirée.", "Actualisez la liste des offres et choisissez-en une autre."),
            ["OFFER_EXPIRED"]         = new("Offre expirée", "Cette offre n'est plus valable.", "Actualisez la liste des offres."),
            ["INSUFFICIENT_FUNDS"]    = new("Solde insuffisant", "Votre solde ne permet pas cette opération.", "Choisissez une offre moins chère ou vendez une carte."),
            ["RESERVATION_EXPIRED"]   = new("Réservation expirée", "Le délai de la réservation est dépassé.", "Actualisez l'offre puis réservez-la de nouveau."),
            ["NOT_OWNER"]             = new("Carte non possédée", "Vous ne possédez plus cet exemplaire.", "Actualisez votre garage."),
            ["CARD_LOCKED"]           = new("Carte engagée", "Cette carte est déjà engagée dans une vente, une réservation ou un ordre.", "Retirez l'offre ou l'ordre concerné, puis réessayez."),
            ["ORDER_NOT_MODIFIABLE"]  = new("Ordre non modifiable", "Cet ordre a déjà été exécuté, annulé ou a expiré.", "Actualisez la liste des ordres pour voir son état final."),
            ["USER_NOT_FOUND"]        = new("Bénéficiaire introuvable", "Aucun membre ne porte cet identifiant.", "Vérifiez l'identifiant saisi."),
            ["VALIDATION_ERROR"]      = new("Saisie invalide", "Une valeur saisie n'est pas acceptée par le serveur.", "Corrigez les champs indiqués puis réessayez."),
            ["RATE_LIMITED"]          = new("Trop de demandes", "Le serveur limite temporairement vos demandes.", "Patientez quelques secondes puis réessayez."),
            ["UNAUTHORIZED"]          = new("Session expirée", "Votre session n'est plus valide.", "Reconnectez-vous.")
        };

        public static Entree? Chercher(string? code) =>
            !string.IsNullOrWhiteSpace(code) && Table.TryGetValue(code.Trim(), out Entree? e) ? e : null;

        /// <summary>Action de reprise pour un statut HTTP, quand le serveur ne fournit pas de code.</summary>
        public static string RepriseParStatut(int statut) => statut switch
        {
            0 => "Vérifiez votre connexion, puis réessayez.",
            401 => "Reconnectez-vous.",
            403 => "Cette action n'est pas autorisée pour votre compte.",
            404 => "Actualisez l'écran : l'élément n'existe plus.",
            409 => "Actualisez l'écran pour voir l'état actuel, puis réessayez.",
            400 or 422 => "Corrigez la saisie puis réessayez.",
            429 => "Patientez quelques secondes puis réessayez.",
            >= 500 => "Le serveur est indisponible : réessayez dans un instant.",
            _ => "Réessayez."
        };
    }
}
