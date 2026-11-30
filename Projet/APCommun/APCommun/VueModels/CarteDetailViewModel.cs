using APCommun.Models;
using APCommun.Services;
using APCommun.Vues;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace APCommun.VueModels
{
    public partial class CarteDetailViewModel : ObservableObject, IQueryAttributable
    {
        private static readonly Color Vert = Color.FromArgb("#34D399");
        private static readonly Color Rouge = Color.FromArgb("#F87171");
        private static readonly Color Gris = Color.FromArgb("#8B93B8");

        [ObservableProperty] private Carte carte = new();
        [ObservableProperty] private string prixTexte = "";
        [ObservableProperty] private string variationTexte = "Variation indisponible";
        [ObservableProperty] private Color variationCouleur = Gris;
        [ObservableProperty] private Color variationFond = Gris.WithAlpha(0.15f);
        [ObservableProperty] private string miseAJourTexte = "";
        [ObservableProperty] private ObservableCollection<Offre> offres = new();
        [ObservableProperty] private List<PointCours> historique = new();
        [ObservableProperty] private bool estOccupe;
        [ObservableProperty] private bool aucuneOffre;
        [ObservableProperty] private bool graphiqueVide;

        [RelayCommand]
        private async Task AcheterAsync() =>
            await Shell.Current.GoToAsync(nameof(AchatPage), new ShellNavigationQueryParameters { { "Carte", Carte } });

        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.TryGetValue("Carte", out object? valeur) && valeur is Carte c)
            {
                Carte = c;
                PrixTexte = c.PrixAffiche;
                _ = ChargerDetailAsync();
            }
        }

        private async Task ChargerDetailAsync()
        {
            try
            {
                EstOccupe = true;
                DetailCarte d = await ServiceApi.Instance.RecupererDetailAsync(Carte);

                if (d.PrixActuel is double p) PrixTexte = Affichage.Prix(p, Carte.Devise);

                Offres = new ObservableCollection<Offre>(d.Offres);
                AucuneOffre = d.Offres.Count == 0;

                Historique = d.Historique;
                GraphiqueVide = d.Historique.Count < 2;

                MiseAJourTexte = d.MiseAJour is DateTime t
                    ? "Mis à jour le " + t.ToString("dd/MM/yyyy 'à' HH:mm", Affichage.Fr)
                    : "Heure de mise à jour indisponible";

                if (d.Variation is double v)
                {
                    Color couleur = v > 0 ? Vert : v < 0 ? Rouge : Gris;
                    string fleche = v > 0 ? "▲ +" : v < 0 ? "▼ " : "■ ";
                    VariationTexte = fleche + v.ToString("0.##", Affichage.Fr) + " %";
                    VariationCouleur = couleur;
                    VariationFond = couleur.WithAlpha(0.15f);
                }
            }
            catch (Exception ex)
            {
                MiseAJourTexte = ex.Message;
            }
            finally
            {
                EstOccupe = false;
            }
        }
    }
}
