using System.Diagnostics;

namespace APCommun.Services
{
    /// <summary>
    /// Journal technique (ENF008, section 12).
    /// - n'écrit que dans la sortie de débogage (rien dans un fichier, rien en production) ;
    /// - ne reçoit jamais de mot de passe, de jeton ni d'en-tête d'autorisation :
    ///   seulement la méthode, le chemin, le statut et l'identifiant de corrélation.
    /// </summary>
    public static class Journal
    {
        public static void Requete(string methode, string chemin, int statut, string? correlation = null)
        {
            string suffixe = string.IsNullOrEmpty(correlation) ? "" : $" [corrélation {correlation}]";
            Ecrire(statut >= 400 ? "ERREUR" : "INFO", $"{methode} {Nettoyer(chemin)} -> {statut}{suffixe}");
        }

        public static void Erreur(string contexte, Exception ex) =>
            Ecrire("ERREUR", $"{contexte} : {ex.GetType().Name} — {ex.Message}");

        [Conditional("DEBUG")]
        private static void Ecrire(string niveau, string message) =>
            Debug.WriteLine($"[{DateTime.Now:HH:mm:ss}] [{niveau}] {message}");

        // On retire la partie « ?… » d'une adresse : elle pourrait contenir des données saisies.
        private static string Nettoyer(string chemin)
        {
            int i = chemin.IndexOf('?');
            return i < 0 ? chemin : chemin[..i];
        }

        /// <summary>Identifiant de corrélation renvoyé par le serveur (en-tête), s'il existe.</summary>
        public static string? Correlation(HttpResponseMessage reponse)
        {
            foreach (string nom in new[] { "X-Correlation-Id", "X-Request-Id", "Request-Id" })
                if (reponse.Headers.TryGetValues(nom, out IEnumerable<string>? valeurs))
                    return valeurs.FirstOrDefault();

            // Pas d'identifiant côté serveur : on cite celui que l'application a envoyé (X-Correlation-Id).
            if (reponse.RequestMessage?.Headers.TryGetValues("X-Correlation-Id", out IEnumerable<string>? envoyes) == true)
                return envoyes.FirstOrDefault();
            return null;
        }
    }
}
