namespace APCommun;

/// <summary>Message utilisateur et action de reprise associés à une erreur (EF036, catalogue des erreurs de la section 9.3).</summary>
public sealed record UserError(string Title, string Message, string RecoveryAction, bool Retryable, bool RefreshRequired);

/// <summary>
/// Traduit une erreur d'API en message compréhensible. Les messages techniques du serveur ne sont jamais affichés tels quels
/// (section 12). Les codes métier sont comparés sans casse ni séparateurs : la liste exacte des codes du serveur doit être
/// confirmée par l'encadrant (voir la validation du cahier des charges).
/// </summary>
public static class ErrorCatalog
{
    private static string Norm(string? s) =>
        s is null ? "" : new string(s.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();

    public static UserError Describe(Exception ex) => ex switch
    {
        ApiException api => Describe(api),
        OperationCanceledException => new UserError("Opération interrompue", "L'opération a été interrompue.", "Réessayer", true, false),
        _ => new UserError("Erreur inattendue", "Une erreur inattendue est survenue. Réessayez dans un instant.", "Réessayer", true, false)
    };

    public static UserError Describe(ApiException ex)
    {
        var code = Norm(ex.Code);
        if (code.Length > 0)
        {
            if (code.Contains("insufficient") || code.Contains("balance") || code.Contains("funds"))
                return new UserError("Solde insuffisant", "Votre solde ne permet pas cette opération.", "Choisir une offre moins chère", false, false);
            if (code.Contains("reservationexpired") || (code.Contains("reservation") && code.Contains("expired")))
                return new UserError("Réservation expirée", "La réservation n'est plus valable.", "Actualiser l'offre", false, true);
            if (code.Contains("offernotavailable") || code.Contains("offerunavailable") || code.Contains("offersold") || code.Contains("alreadysold"))
                return new UserError("Offre indisponible", "Cette offre n'est plus disponible : un autre membre l'a peut-être achetée.", "Actualiser les offres", false, true);
            if (code.Contains("offerexpired"))
                return new UserError("Offre expirée", "Cette offre a expiré.", "Actualiser les offres", false, true);
            if (code.Contains("owner") || code.Contains("notowned") || code.Contains("copynot"))
                return new UserError("Conflit de propriété", "Cet exemplaire ne vous appartient plus ou est déjà engagé.", "Actualiser le portefeuille", false, true);
            if (code.Contains("recipient") || code.Contains("usernotfound") || code.Contains("beneficiar"))
                return new UserError("Bénéficiaire introuvable", "Aucun membre ne correspond à cet identifiant.", "Vérifier l'identifiant", false, false);
            if (code.Contains("price") && (code.Contains("changed") || code.Contains("revised")))
                return new UserError("Prix modifié", "Le prix a changé. Vérifiez le nouveau montant avant de confirmer.", "Confirmer à nouveau", false, true);
            if (code.Contains("ordernotmodifiable") || code.Contains("orderexecuted") || code.Contains("orderalready"))
                return new UserError("Ordre non modifiable", "Cet ordre a déjà été exécuté ou n'est plus modifiable.", "Actualiser les ordres", false, true);
            if (code.Contains("engaged") || code.Contains("locked") || code.Contains("incompatible"))
                return new UserError("Carte engagée", "Cette carte est déjà engagée dans une autre opération.", "Actualiser le portefeuille", false, true);
            if (code.Contains("invalidcredentials") || code.Contains("badcredentials") || code.Contains("loginfailed"))
                return new UserError("Connexion refusée", "Identifiant ou mot de passe incorrect.", "Vérifier la saisie", false, false);
            if (code.Contains("usernametaken") || code.Contains("alreadyexists") || code.Contains("duplicateuser"))
                return new UserError("Identifiant déjà pris", "Cet identifiant est déjà utilisé.", "Choisir un autre identifiant", false, false);
        }

        return ex.Kind switch
        {
            ApiErrorKind.Network => new UserError("Réseau indisponible", "Impossible de joindre le serveur. Vérifiez votre connexion.", "Réessayer", true, false),
            ApiErrorKind.Timeout => new UserError("Délai dépassé", "Le serveur met trop de temps à répondre.", "Réessayer", true, false),
            ApiErrorKind.Unauthorized => new UserError("Session expirée", "Reconnectez-vous pour continuer.", "Se reconnecter", false, false),
            ApiErrorKind.Forbidden => new UserError("Action non autorisée", "Vous n'avez pas le droit d'effectuer cette action.", "Actualiser", false, true),
            ApiErrorKind.NotFound => new UserError("Élément introuvable", "Cet élément n'existe plus.", "Actualiser", false, true),
            ApiErrorKind.Validation => new UserError("Saisie invalide", ex.ValidationErrors.Count > 0
                ? "Corrigez la saisie : " + string.Join(", ", ex.ValidationErrors.Take(3))
                : "Certaines informations saisies ne sont pas valides.", "Corriger la saisie", false, false),
            ApiErrorKind.Conflict => new UserError("Conflit", "L'état a changé côté serveur pendant votre action.", "Actualiser", false, true),
            ApiErrorKind.RateLimited => new UserError("Trop de requêtes", "Patientez quelques secondes avant de réessayer.", "Réessayer plus tard", true, false),
            ApiErrorKind.Server => new UserError("Serveur indisponible", "Le serveur rencontre un problème. Réessayez dans un instant.", "Réessayer", true, false),
            ApiErrorKind.InvalidResponse => new UserError("Réponse inattendue", "Le serveur a renvoyé une réponse inexploitable.", "Réessayer", true, false),
            _ => new UserError("Erreur", "Une erreur est survenue.", "Réessayer", true, false)
        };
    }
}
