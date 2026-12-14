namespace APCommun.Services
{
    /// <summary>
    /// Levée par ServiceApi quand une réponse arrive après une déconnexion : elle appartient à
    /// l'ancien compte et ne doit rien modifier (DA-29). Elle hérite d'OperationCanceledException :
    /// les écrans la traitent comme une annulation, sans message d'erreur.
    /// </summary>
    public class SessionChangeeException : OperationCanceledException
    {
        public SessionChangeeException()
            : base("Réponse ignorée : le compte a changé pendant la requête.") { }
    }
}
