
using APCommun.Models;
using APCommun.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace APCommun.VueModels
{
    public partial class CarteListeViewModel : ObservableObject
    {
        private ServiceApi serviceApi = ServiceApi.Instance;

        [ObservableProperty]
        private ObservableCollection<Carte> cartes = new();

        [ObservableProperty]
        private string message = "";

        [ObservableProperty]
        private bool estOccupe;
        public CarteListeViewModel()
        {
            _ = InitialiserAsync();
        }

        private async Task InitialiserAsync()
        {
            await ServiceApi.Instance.AuthentifierAsync(
                new AuthentificationRequete
                {
                    NomUtilisateur = "alice",
                    MotDePasse = "C@rtes-g4-3c42a19f"
                });

            await ChargerCartesCommand.ExecuteAsync(null);
        }

        [RelayCommand]
        private async Task ChargerCartesAsync()
        {
            if (EstOccupe)
                return;

            try
            {
                EstOccupe = true;

                Cartes.Clear();

                List<Carte> liste =
                    await serviceApi.RecupererCartesAsync();

                foreach (Carte carte in liste)
                {
                    Cartes.Add(carte);
                }

                if (Cartes.Count == 0)
                {
                    Message = "Aucune carte trouvée.";
                }
            }
            catch (Exception ex)
            {
                Message = ex.Message;
            }
            finally
            {
                EstOccupe = false;
            }
        }
    }
}