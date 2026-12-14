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
        private readonly Dictionary<string, Queue<Func<RequeteRecue, HttpResponseMessage>>> reponses = new();

        // Requêtes « retenues » : le faux serveur attend le feu vert du test avant de répondre.
        private readonly Dictionary<string, TaskCompletionSource> retenues = new();

        public List<RequeteRecue> Requetes { get; } = new();

        public void Repondre(string methode, string chemin, int statut, string json = "{}")
        {
            Ajouter(methode, chemin, _ => Reponse(statut, json));
        }

        /// <summary>
        /// Réponse calculée d'après la requête reçue (corps, clé d'idempotence…) : sert à simuler
        /// un serveur qui mémorise le résultat de chaque clé (RM006).
        /// </summary>
        public void RepondreSelon(string methode, string chemin, Func<RequeteRecue, HttpResponseMessage> reponse)
        {
            Ajouter(methode, chemin, reponse);
        }

        public static HttpResponseMessage Reponse(int statut, string json = "{}") =>
            new HttpResponseMessage((HttpStatusCode)statut)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };

        /// <summary>Simule un réseau coupé (aucune réponse du serveur).</summary>
        public void CouperReseau(string methode, string chemin)
        {
            Ajouter(methode, chemin, _ => throw new HttpRequestException("Réseau coupé (test)"));
        }

        /// <summary>Simule un serveur trop lent (délai de la requête dépassé).</summary>
        public void DepasserDelai(string methode, string chemin)
        {
            Ajouter(methode, chemin, _ => throw new TaskCanceledException("Délai dépassé (test)"));
        }

        /// <summary>
        /// La prochaine requête « méthode chemin » reste en attente jusqu'à ce que le test appelle
        /// SetResult() sur l'objet renvoyé : permet de se déconnecter pendant qu'une réponse est en route.
        /// </summary>
        public TaskCompletionSource Retenir(string methode, string chemin)
        {
            TaskCompletionSource feuVert = new(TaskCreationOptions.RunContinuationsAsynchronously);
            retenues[methode + " " + chemin] = feuVert;
            return feuVert;
        }

        public int Nombre(string methode, string chemin) =>
            Requetes.Count(r => r.Methode == methode && r.Chemin == chemin);

        private void Ajouter(string methode, string chemin, Func<RequeteRecue, HttpResponseMessage> reponse)
        {
            string cle = methode + " " + chemin;
            if (!reponses.ContainsKey(cle)) reponses[cle] = new Queue<Func<RequeteRecue, HttpResponseMessage>>();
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
            if (retenues.Remove(cle, out TaskCompletionSource? feuVert))
                await feuVert.Task;   // le test décide du moment où la réponse arrive

            if (!reponses.TryGetValue(cle, out var file) || file.Count == 0)
                return new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("{}") };

            Func<RequeteRecue, HttpResponseMessage> fabrique = file.Count > 1 ? file.Dequeue() : file.Peek();
            return fabrique(recue);
        }
    }
}
