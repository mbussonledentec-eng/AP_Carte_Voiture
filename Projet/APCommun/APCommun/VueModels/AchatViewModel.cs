using APCommun.Models;
using APCommun.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace APCommun.VueModels
{
    // Étapes : 0 liste des offres · 1 confirmation · 2 reçu · 3 erreur · 4 réservation confirmée
    public partial class AchatViewModel : ObservableObject, IQueryAttributable
    {
        private readonly ServiceApi api = ServiceApi.Instance;

        [ObservableProperty] private Carte carte = new();
        [ObservableProperty] private ObservableCollection<Offre> offres = new();
        [ObservableProperty] private Offre? offreChoisie;
        [ObservableProperty] private Recu? recu;
        [ObservableProperty] private Reservation? reservation;
        [ObservableProperty] private string erreurTitre = "";
        [ObservableProperty] private string erreurDetail = "";
        [ObservableProperty] private string soldeTexte = "";
        [ObservableProperty] private bool estOccupe;
        [ObservableProperty] private bool aucuneOffre;
        [ObservableProperty] private bool etapeListe = true;
        [ObservableProperty] private bool etapeConfirmation;
        [ObservableProperty] private bool etapeRecu;
        [ObservableProperty] private bool etapeErreur;
        [ObservableProperty] private bool etapeReservation;

        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.TryGetValue("Carte", out object? v) && v is Carte c)
            {
                Carte = c;
                _ = ChargerAsync();
            }
        }

        private void Aller(int etape)
        {
            EtapeListe = etape == 0;
            EtapeConfirmation = etape == 1;
            EtapeRecu = etape == 2;
            EtapeErreur = etape == 3;
            EtapeReservation = etape == 4;
        }

        private void MontrerErreur(Exception ex)
        {
            string titre = ex is ApiException a ? a.Titre : "Opération impossible";
            ErreurTitre = titre;
            ErreurDetail = ex.Message == titre ? "" : ex.Message;
            Aller(3);
        }

        [RelayCommand]
        private async Task ChargerAsync()
        {
            try
            {
                EstOccupe = true;
                List<Offre> liste = await api.RecupererOffresAsync(Carte);
                Offres = new ObservableCollection<Offre>(liste);
                AucuneOffre = liste.Count == 0;
                await ActualiserSoldeAsync();
            }
            catch (Exception ex) { OffreChoisie = null; MontrerErreur(ex); }
            finally { EstOccupe = false; }
        }

        private async Task ActualiserSoldeAsync()
        {
            try
            {
                Moi moi = await api.RecupererMoiAsync();
                SoldeTexte = moi.Solde is double s ? "Votre solde : " + Affichage.Prix(s, Carte.Devise) : "";
            }
            catch { SoldeTexte = ""; }
        }

        public void Choisir(Offre offre)
        {
            OffreChoisie = offre;
            Aller(1);
        }

        [RelayCommand]
        private async Task RetourListeAsync()
        {
            OffreChoisie = null;
            Aller(0);
            await ChargerAsync();
        }

        [RelayCommand]
        private async Task ReessayerAsync()
        {
            if (OffreChoisie == null) { Aller(0); await ChargerAsync(); }
            else Aller(1);
        }

        [RelayCommand]
        private async Task ConfirmerAchatAsync()
        {
            if (OffreChoisie == null || EstOccupe) return;
            if (OffreChoisie.Expiree)
            {
                MontrerErreur(new ApiException(410, "Cette offre a expiré avant la confirmation."));
                return;
            }
            if (api.Profil != null && api.Profil.EstVendeur(OffreChoisie))
            {
                MontrerErreur(new ApiException(400, "Vous ne pouvez pas acheter votre propre offre."));
                return;
            }
            if (api.Profil?.Solde is double solde && solde < OffreChoisie.Prix)
            {
                MontrerErreur(new ApiException(402,
                    "Il vous manque " + Affichage.Prix(OffreChoisie.Prix - solde, OffreChoisie.Devise) + " pour acheter cette offre."));
                return;
            }
            try
            {
                EstOccupe = true;
                Recu = await api.AcheterAsync(OffreChoisie, Carte);
                Aller(2);
                await ActualiserSoldeAsync();
            }
            catch (Exception ex) { MontrerErreur(ex); }
            finally { EstOccupe = false; }
        }

        [RelayCommand]
        private async Task ReserverAsync()
        {
            if (OffreChoisie == null || EstOccupe) return;
            try
            {
                EstOccupe = true;
                Reservation = await api.ReserverAsync(OffreChoisie);
                Aller(4);
            }
            catch (Exception ex) { MontrerErreur(ex); }
            finally { EstOccupe = false; }
        }

        [RelayCommand]
        private async Task TerminerAsync() => await Shell.Current.GoToAsync("..");

        [RelayCommand]
        private async Task VoirReservationsAsync() => await Shell.Current.GoToAsync("//ReservationsPage");
    }
}
