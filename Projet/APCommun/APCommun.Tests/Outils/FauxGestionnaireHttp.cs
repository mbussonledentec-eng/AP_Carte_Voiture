using System.Net;
using System.Text;

namespace APCommun.Tests.Outils
{
    /// <summary>Une requête reçue par le faux serveur (gardée pour les vérifications).</summary>
    public class RequeteRecue
    {
        public string Methode { get; set; } = "";
        public string Chemin { get; set; } = "";
        public string? Corps { get; set; }
        public string? Autorisation { get; set; }
        public string? CleIdempotence { get; set; }
        public string? Correlation { get; set; }
    }

    /// <summary>
    /// Faux serveur : remplace l'API pendant les tests. On prépare les réponses à l'avance
    /// (Repondre), puis on vérifie les requêtes envoyées (Requetes).
    /// Aucune requête ne part sur Internet.
    /// </summary>
    public class FauxGestionnaireHttp : HttpMessageHandler
    {
        // Pour chaque « MÉTHODE chemin », la file des réponses à renvoyer dans l'ordre.
        // La dernière réponse d'une file est réutilisée pour les appels suivants.
        private readonly Dictionary<string, Queue<Func<HttpResponseMessage>>> reponses = new();

        public List<RequeteRecue> Requetes { get; } = new();

        public void Repondre(string methode, string chemin, int statut, string json = "{}")
        {
            Ajouter(methode, chemin, () => new HttpResponseMessage((HttpStatusCode)statut)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }

        /// <summary>Simule un réseau coupé (aucune réponse du serveur).</summary>
        public void CouperReseau(string methode, string chemin)
        {
            Ajouter(methode, chemin, () => throw new HttpRequestException("Réseau coupé (test)"));
        }

        /// <summary>Simule un serveur trop lent (délai de la requête dépassé).</summary>
        public void DepasserDelai(string methode, string chemin)
        {
            Ajouter(methode, chemin, () => throw new TaskCanceledException("Délai dépassé (test)"));
        }

        public int Nombre(string methode, string chemin) =>
            Requetes.Count(r => r.Methode == methode && r.Chemin == chemin);

        private void Ajouter(string methode, string chemin, Func<HttpResponseMessage> reponse)
        {
            string cle = methode + " " + chemin;
            if (!reponses.ContainsKey(cle)) reponses[cle] = new Queue<Func<HttpResponseMessage>>();
            reponses[cle].Enqueue(reponse);
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage requete, CancellationToken annulation)
        {
            string chemin = requete.RequestUri!.PathAndQuery.TrimStart('/');
            RequeteRecue recue = new RequeteRecue
            {
                Methode = requete.Method.Method,
                Chemin = chemin,
                Corps = requete.Content == null ? null : await requete.Content.ReadAsStringAsync(annulation),
                Autorisation = requete.Headers.Authorization?.ToString(),
                CleIdempotence = requete.Headers.TryGetValues("Idempotency-Key", out var v) ? v.First() : null,
                Correlation = requete.Headers.TryGetValues("X-Correlation-Id", out var c) ? c.First() : null
            };
            Requetes.Add(recue);

            string cle = recue.Methode + " " + chemin;
            if (!reponses.TryGetValue(cle, out var file) || file.Count == 0)
                return new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("{}") };

            Func<HttpResponseMessage> fabrique = file.Count > 1 ? file.Dequeue() : file.Peek();
            return fabrique();
        }
    }
}
