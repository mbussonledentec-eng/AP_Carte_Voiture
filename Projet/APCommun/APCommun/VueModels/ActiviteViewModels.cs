using APCommun.Models;
using APCommun.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace APCommun.VueModels
{
    internal static class MessagesErreur
    {
        // Annulation ou réponse de l'ancien compte (DA-29) : aucun message à afficher.
        public static string Texte(Exception ex) =>
            ex is OperationCanceledException ? ""
            : ex is ApiException a && a.Message != a.Titre ? $"{a.Titre} — {a.Message}"
            : ex is ApiException b ? b.Titre : ex.Message;
    }

    // ---------------------------------------------------------------- Historique (EF062)
    public partial class HistoriqueViewModel : ObservableObject, IQueryAttributable
    {
        // EF054 : quand on vient du garage, l'historique est limité à une seule carte
        private Guid? filtreCarte;
        private string? filtreNom;

        [ObservableProperty] private string titre = Textes.Titre_Historique;
        [ObservableProperty] private string sousTitre = Textes.SousTitre_Historique;

        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.TryGetValue("CarteId", out object? id) && id is Guid g) filtreCarte = g;
            if (query.TryGetValue("NomCarte", out object? nom) && nom is string n) filtreNom = n;
            if (filtreCarte != null || filtreNom != null)
            {
                Titre = Textes.Titre_HistoriqueCarte;
                SousTitre = string.Format(Textes.SousTitre_HistoriqueCarte, filtreNom ?? "Carte");
            }
        }

        private readonly IActiviteService activiteService;

        // Services fournis par l'injection de dépendances (MauiProgram)
        public HistoriqueViewModel(IActiviteService activiteService)
        {
            this.activiteService = activiteService;
        }

        [ObservableProperty] private ObservableCollection<LigneHistorique> lignes = new();
        [ObservableProperty] private bool estOccupe;
        [ObservableProperty] private bool estVide;
        [ObservableProperty] [NotifyPropertyChangedFor(nameof(AMessage))] private string message = "";
        public bool AMessage => !string.IsNullOrEmpty(Message);

        [RelayCommand]
        private async Task ChargerAsync()
        {
            if (EstOccupe) return;
            try
            {
                EstOccupe = true;
                Message = "";
                List<LigneHistorique> liste = await activiteService.RecupererHistoriqueAsync();

                // EF054 : seulement les opérations de la carte choisie dans le garage
                if (filtreCarte is Guid carte)
                    liste = liste.Where(l => l.CarteId == carte ||
                                             (l.CarteId == null && filtreNom != null && l.NomCarte == filtreNom)).ToList();
                else if (filtreNom != null)
                    liste = liste.Where(l => l.NomCarte == filtreNom).ToList();

                Lignes = new ObservableCollection<LigneHistorique>(liste);
                EstVide = liste.Count == 0;
            }
            catch (Exception ex) { Message = MessagesErreur.Texte(ex); EstVide = false; }
            finally { EstOccupe = false; }
        }
    }

    // ---------------------------------------------------------------- Notifications (EF063, EF064)
    public partial class NotificationsViewModel : ObservableObject
    {
        private readonly IActiviteService activiteService;
        private readonly ITempsReel tempsReel;

        // Services fournis par l'injection de dépendances (MauiProgram)
        public NotificationsViewModel(IActiviteService activiteService, ITempsReel tempsReel)
        {
            this.activiteService = activiteService;
            this.tempsReel = tempsReel;
        }

        [ObservableProperty] private ObservableCollection<NotificationApi> notifications = new();
        [ObservableProperty] private bool estOccupe;
        [ObservableProperty] private bool estVide;
        [ObservableProperty] [NotifyPropertyChangedFor(nameof(AMessage))] private string message = "";
        public bool AMessage => !string.IsNullOrEmpty(Message);

        [RelayCommand]
        private async Task ChargerAsync()
        {
            if (EstOccupe) return;
            try
            {
                EstOccupe = true;
                Message = "";
                List<NotificationApi> liste = await activiteService.RecupererNotificationsAsync();
                Notifications = new ObservableCollection<NotificationApi>(liste);
                EstVide = liste.Count == 0;
            }
            catch (Exception ex) { Message = MessagesErreur.Texte(ex); EstVide = false; }
            finally { EstOccupe = false; }
        }

        // ───── Temps réel : nouvelle notification après un ordre exécuté ou un cadeau reçu (EF063)
        private bool actif;

        public void Activer()
        {
            if (actif) return;
            actif = true;
            tempsReel.OrdreExecuteRecu += OnNouvelleActivite;
            tempsReel.CadeauArrive += OnNouvelleActivite;
            tempsReel.ReservationMiseAJour += OnNouvelleActivite;
        }

        public void Desactiver()
        {
            if (!actif) return;
            actif = false;
            tempsReel.OrdreExecuteRecu -= OnNouvelleActivite;
            tempsReel.CadeauArrive -= OnNouvelleActivite;
            tempsReel.ReservationMiseAJour -= OnNouvelleActivite;
        }

        private async void OnNouvelleActivite(object? sender, object e) => await ChargerCommand.ExecuteAsync(null);

        public async Task MarquerLueAsync(NotificationApi n)
        {
            if (n.Lue) return;
            try
            {
                await activiteService.MarquerNotificationLueAsync(n);
                n.Lue = true;
            }
            catch (Exception ex) { Message = MessagesErreur.Texte(ex); }
        }
    }

    // ---------------------------------------------------------------- Cadeau (EF060, EF061, UX006)
    public partial class CadeauViewModel : ObservableObject
    {
        private static readonly Color Rouge = Color.FromArgb("#F87171");
        private static readonly Color Vert = Color.FromArgb("#34D399");

        private readonly IAuthentificationService authService;
        private readonly ITransactionService transactionService;
        private readonly IActiviteService activiteService;

        // Services fournis par l'injection de dépendances (MauiProgram)
        public CadeauViewModel(IAuthentificationService authService, ITransactionService transactionService, IActiviteService activiteService)
        {
            this.authService = authService;
            this.transactionService = transactionService;
            this.activiteService = activiteService;
        }
        private string? cleCadeau;   // même clé tant que la réponse du serveur est inconnue

        [ObservableProperty] private ObservableCollection<PositionPortefeuille> positions = new();
        [ObservableProperty] private PositionPortefeuille? positionChoisie;
        [ObservableProperty] private string destinataire = "";
        [ObservableProperty] [NotifyPropertyChangedFor(nameof(PeutConfirmer))] private bool estOccupe;
        [ObservableProperty] private bool enConfirmation;
        [ObservableProperty] private string confirmationTexte = "";
        [ObservableProperty] [NotifyPropertyChangedFor(nameof(AMessage))] private string message = "";
        [ObservableProperty] private Color couleurMessage = Vert;
        public bool AMessage => !string.IsNullOrEmpty(Message);
        public bool PeutConfirmer => !EstOccupe;   // EF035 : bouton neutralisé pendant l'envoi

        private void Info(string t) { CouleurMessage = Vert; Message = t; }
        private void Erreur(string t) { CouleurMessage = Rouge; Message = t; }

        [RelayCommand]
        private async Task ChargerAsync()
        {
            if (EstOccupe) return;
            try
            {
                EstOccupe = true;
                var pos = await transactionService.RecupererPortefeuilleAsync();
                Positions = new ObservableCollection<PositionPortefeuille>(pos);
            }
            catch (Exception ex) { Erreur(MessagesErreur.Texte(ex)); }
            finally { EstOccupe = false; }
        }

        // Étape 1 : validation locale puis récapitulatif nommant la carte et le bénéficiaire.
        [RelayCommand]
        private void DemanderConfirmation()
        {
            Message = "";
            if (PositionChoisie == null) { Erreur("Choisissez la carte à offrir."); return; }
            if (string.IsNullOrWhiteSpace(Destinataire)) { Erreur("Saisissez l'identifiant du bénéficiaire."); return; }
            if (authService.Profil != null && string.Equals(authService.Profil.Username, Destinataire.Trim(), StringComparison.OrdinalIgnoreCase))
            { Erreur("Vous ne pouvez pas vous offrir une carte à vous-même."); return; }

            ConfirmationTexte = $"Offrir « {PositionChoisie.Carte.NomComplet} » à @{Destinataire.Trim()} ? " +
                                "Le transfert est définitif et sans contrepartie.";
            EnConfirmation = true;
        }

        [RelayCommand]
        private void AnnulerConfirmation() => EnConfirmation = false;

        // Étape 2 : envoi, protégé contre la double soumission.
        [RelayCommand]
        private async Task ConfirmerAsync()
        {
            if (EstOccupe || PositionChoisie == null) return;
            string cible = Destinataire.Trim();
            string nomCarte = PositionChoisie.Carte.NomComplet;
            try
            {
                EstOccupe = true;
                cleCadeau ??= Guid.NewGuid().ToString("N");
                await activiteService.OffrirCarteAsync(PositionChoisie, cible, cleCadeau);
                cleCadeau = null;
                EnConfirmation = false;
                PositionChoisie = null;
                Destinataire = "";
                Info($"« {nomCarte} » a été offerte à @{cible}.");
                EstOccupe = false;
                await ChargerAsync();   // la carte quitte le portefeuille
            }
            catch (Exception ex)
            {
                EnConfirmation = false;
                if (ex is ApiException { Statut: > 0 and < 500 }) cleCadeau = null;
                Erreur(Traduire(ex, cible));
            }
            finally { EstOccupe = false; }
        }

        // Messages de reprise propres au cadeau (conflit de propriété, bénéficiaire inconnu…).
        private static string Traduire(Exception ex, string cible)
        {
            if (ex is not ApiException a) return ex.Message;
            return a.Statut switch
            {
                404 => $"Bénéficiaire introuvable : vérifiez l'identifiant « {cible} ».",
                409 => "Cette carte est engagée dans une vente, une réservation ou un ordre. " +
                       "Retirez l'offre ou l'ordre concerné, puis réessayez.",
                0 or >= 500 => "Le résultat du transfert est inconnu. Consultez l'historique avant de recommencer.",
                _ => MessagesErreur.Texte(a)
            };
        }
    }
}
