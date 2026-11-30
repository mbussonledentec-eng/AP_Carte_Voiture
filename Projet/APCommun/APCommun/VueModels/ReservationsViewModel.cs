using APCommun.Models;
using APCommun.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace APCommun.VueModels
{
    public partial class ReservationsViewModel : ObservableObject
    {
        private readonly ServiceApi api = ServiceApi.Instance;

        [ObservableProperty] private ObservableCollection<Reservation> reservations = new();
        [ObservableProperty] private bool estOccupe;
        [ObservableProperty] private bool aucuneReservation;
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
                var liste = await api.RecupererReservationsAsync();
                Reservations = new ObservableCollection<Reservation>(liste);
                AucuneReservation = liste.Count == 0;
            }
            catch (Exception ex) { Message = ex is ApiException a ? $"{a.Titre} — {a.Message}" : ex.Message; }
            finally { EstOccupe = false; }
        }

        /// <summary>Tick d'une seconde : met à jour les comptes à rebours.</summary>
        public void Tick()
        {
            foreach (Reservation r in Reservations) r.Actualiser();
        }

        public async Task AnnulerAsync(Reservation reservation)
        {
            try
            {
                Message = "";
                await api.AnnulerReservationAsync(reservation);
                reservation.StatutBrut = "cancelled";
                reservation.Actualiser();
            }
            catch (Exception ex) { Message = ex is ApiException a ? $"{a.Titre} — {a.Message}" : ex.Message; }
        }
    }
}
