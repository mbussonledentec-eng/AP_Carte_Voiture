using APCommun.Models;
using APCommun.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace APCommun.VueModels
{
    public partial class ReservationsViewModel : VueModeleCompte
    {
        private readonly ITransactionService transactionService;
        private readonly ITempsReel tempsReel;

        // Services fournis par l'injection de dépendances (MauiProgram)
        public ReservationsViewModel(ITransactionService transactionService, ITempsReel tempsReel, ISession session)
            : base(session)
        {
            this.transactionService = transactionService;
            this.tempsReel = tempsReel;
        }
        private readonly HashSet<string> expireesSignalees = new();   // évite de recharger en boucle

        [ObservableProperty] private ObservableCollection<Reservation> reservations = new();
        [ObservableProperty] private bool estOccupe;
        [ObservableProperty] private bool aucuneReservation;
        [ObservableProperty] [NotifyPropertyChangedFor(nameof(AMessage))] private string message = "";

        public bool AMessage => !string.IsNullOrEmpty(Message);

        /// <summary>DA-29 : déconnexion → plus aucune réservation du compte précédent.</summary>
        protected override void ViderDonnees()
        {
            Reservations = new ObservableCollection<Reservation>();
            expireesSignalees.Clear();
            AucuneReservation = false;
            Message = "";
            EstOccupe = false;
        }

        [RelayCommand]
        private async Task ChargerAsync()
        {
            if (EstOccupe) return;
            try
            {
                EstOccupe = true;
                Message = "";
                var liste = await transactionService.RecupererReservationsAsync();
                Reservations = new ObservableCollection<Reservation>(liste);
                // Celles déjà expirées au chargement ont leur état serveur : pas besoin de recharger.
                foreach (Reservation r in liste.Where(r => r.Expiree)) expireesSignalees.Add(r.Id);
                AucuneReservation = liste.Count == 0;
            }
            catch (OperationCanceledException) { /* réponse de l'ancien compte (DA-29) : ignorée */ }
            catch (Exception ex) { Message = ex is ApiException a ? $"{a.Titre} — {a.Message}" : ex.Message; }
            finally { EstOccupe = false; }
        }

        /// <summary>
        /// Tick d'une seconde : met à jour les comptes à rebours.
        /// RM004 / REC08 : dès qu'une réservation active arrive à expiration, on relit
        /// l'état réel auprès du serveur (le bouton de confirmation disparaît avec elle).
        /// </summary>
        public void Tick()
        {
            bool vientDExpirer = false;
            foreach (Reservation r in Reservations)
            {
                r.Actualiser();
                // Expirée selon l'heure, et pas encore signalée : on demandera l'état au serveur.
                if (r.Expiree && expireesSignalees.Add(r.Id)) vientDExpirer = true;
            }

            if (vientDExpirer && !EstOccupe)
                _ = ChargerAsync();
        }

        // ───── Temps réel : reservation.updated met à jour le compte à rebours ou ferme l'action
        private bool actif;

        public void Activer()
        {
            if (actif) return;
            actif = true;
            tempsReel.ReservationMiseAJour += OnReservationMiseAJour;
            tempsReel.Resynchronisation += OnResynchronisation;
        }

        public void Desactiver()
        {
            if (!actif) return;
            actif = false;
            tempsReel.ReservationMiseAJour -= OnReservationMiseAJour;
            tempsReel.Resynchronisation -= OnResynchronisation;
        }

        private void OnReservationMiseAJour(object? sender, ReservationModifiee r)
        {
            Reservation? locale = Reservations.FirstOrDefault(x => x.Id == r.ReservationId);
            if (locale == null) return;
            if (!string.IsNullOrEmpty(r.Statut)) locale.StatutBrut = r.Statut.ToLowerInvariant();
            if (r.ExpireLe is DateTimeOffset fin) locale.ExpireLe = fin.LocalDateTime;   // RM011
            locale.Actualiser();
        }

        private async void OnResynchronisation(object? sender, EventArgs e) => await ChargerAsync();

        public async Task AnnulerAsync(Reservation reservation)
        {
            try
            {
                Message = "";
                await transactionService.AnnulerReservationAsync(reservation);
                reservation.StatutBrut = "cancelled";
                reservation.Actualiser();
            }
            catch (Exception ex) { Message = ex is ApiException a ? $"{a.Titre} — {a.Message}" : ex.Message; }
        }
    }
}
