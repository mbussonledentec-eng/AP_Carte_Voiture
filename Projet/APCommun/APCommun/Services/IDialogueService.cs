using Microsoft.Maui.Networking;

namespace APCommun.Services
{
    /// <summary>Confirmations et alertes : les ViewModels ne dépendent plus de Shell.Current (testabilité, UX006).</summary>
    public interface IDialogueService
    {
        /// <summary>Demande une confirmation ; renvoie vrai si l'utilisateur accepte.</summary>
        Task<bool> ConfirmerAsync(string titre, string message, string accepter, string refuser);

        /// <summary>Affiche une information avec un seul bouton (ex. « Session expirée »).</summary>
        Task InformerAsync(string titre, string message, string ok);
    }

    public sealed class DialogueShell : IDialogueService
    {
        public async Task<bool> ConfirmerAsync(string titre, string message, string accepter, string refuser) =>
            Shell.Current != null && await Shell.Current.DisplayAlertAsync(titre, message, accepter, refuser);

        public async Task InformerAsync(string titre, string message, string ok)
        {
            if (Shell.Current != null) await Shell.Current.DisplayAlertAsync(titre, message, ok);
        }
    }
}
