using APCommun.Models;
using APCommun.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace APCommun.VueModels;

/// <summary>
/// Accueil : ouverture d'un booster de 3 voitures.
/// 1 pack gratuit par jour, sinon 1 000 pièces le pack.
/// Le tirage se fait selon la rareté et une même voiture peut sortir plusieurs fois.
/// </summary>
public partial class AccueilVueModele : ObservableObject
{
    #region Règles du pack
    private const int NombreCartesParPack = 3;
    private const int PrixPack = 1000;
    private const int PiecesDeDepart = 3000;
    #endregion

    #region Attributs
    private readonly IServiceApi api;

    // Services fournis par l'injection de dépendances (MauiProgram)
    public AccueilVueModele(IServiceApi api)
    {
        this.api = api;
    }

    // Chance de tomber sur chaque rareté (sur 100)
    private readonly Dictionary<string, int> chancesParRarete = new()
    {
        { "rare", 70 },
        { "epic", 25 },
        { "legendary", 5 }
    };
    // Une rareté inconnue (ex. « common » ajoutée plus tard par le serveur) a la chance de Rare
    private const int ChanceRareteInconnue = 70;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PiecesTexte))]
    private int pieces;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TexteBouton))]
    [NotifyPropertyChangedFor(nameof(TexteInfo))]
    private bool packGratuitDisponible;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AfficherBooster))]
    private bool packOuvert;

    [ObservableProperty] private bool estOccupe;

    // Révélation une par une : la carte affichée et sa position dans le paquet
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PositionTexte))]
    [NotifyPropertyChangedFor(nameof(TexteSuivant))]
    private Carte? carteAffichee;

    private int indexCarte;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AMessage))]
    private string message = "";
    #endregion

    #region Propriétés
    public ObservableCollection<Carte> CartesObtenues { get; } = new();

    public bool AfficherBooster => !PackOuvert;

    /// <summary>« Carte 2 / 3 »</summary>
    public string PositionTexte => $"Carte {indexCarte + 1} / {CartesObtenues.Count}";

    /// <summary>Indication sous la carte : suivante ou fermeture du paquet.</summary>
    public string TexteSuivant => indexCarte + 1 < CartesObtenues.Count
        ? "Touchez la carte pour voir la suivante"
        : "Touchez la carte pour fermer le paquet";
    public bool AMessage => !string.IsNullOrEmpty(Message);
    public string PiecesTexte => $"{Pieces:N0} pièces";

    public string TexteBouton => PackGratuitDisponible
        ? "Ouvrir mon pack gratuit"
        : $"Acheter un pack ({PrixPack:N0} pièces)";

    public string TexteInfo => PackGratuitDisponible
        ? "1 pack gratuit par jour · 3 voitures par pack"
        : "Pack gratuit déjà ouvert aujourd'hui, revenez demain !";

    // Pièces et date propres à chaque compte (le cache est isolé par compte)
    private static string Compte =>
        string.IsNullOrWhiteSpace(Session.Instance.Identifiant) ? "invite" : Session.Instance.Identifiant;
    private static string ClePieces => $"accueil.pieces.{Compte}";
    private static string CleDernierPackGratuit => $"accueil.dernier_pack.{Compte}";
    private static string Aujourdhui => DateTime.Today.ToString("yyyy-MM-dd");
    #endregion

    #region Méthodes publiques
    /// <summary>Relit les pièces et le pack du jour (appelé à chaque affichage de l'accueil).</summary>
    public void ChargerDonnees()
    {
        Pieces = Preferences.Default.Get(ClePieces, PiecesDeDepart);
        PackGratuitDisponible = Preferences.Default.Get(CleDernierPackGratuit, "") != Aujourdhui;
    }
    #endregion

    #region Commandes
    [RelayCommand]
    private async Task OuvrirPackAsync()
    {
        if (EstOccupe) return;   // EF035 : pas de double ouverture
        Message = "";
        ChargerDonnees();

        bool estGratuit = PackGratuitDisponible;

        // Pack payant : vérification des pièces puis confirmation (UX006)
        if (!estGratuit)
        {
            if (Pieces < PrixPack)
            {
                Message = $"Pas assez de pièces : il en faut {PrixPack:N0}.";
                return;
            }

            bool confirme = await Shell.Current.DisplayAlertAsync(
                "Acheter un pack",
                $"Acheter un pack de {NombreCartesParPack} voitures pour {PrixPack:N0} pièces ?\n" +
                $"Il vous restera {Pieces - PrixPack:N0} pièces.",
                "Acheter", "Annuler");
            if (!confirme) return;
        }

        try
        {
            EstOccupe = true;

            if (!await api.AssurerAuthentificationAsync())
            {
                Message = "Connexion à l'API impossible.";
                return;
            }

            List<Carte> catalogue = await api.RecupererCartesAsync();
            if (catalogue.Count == 0)
            {
                Message = "Aucune carte disponible pour le moment.";
                return;
            }

            CartesObtenues.Clear();
            for (int i = 0; i < NombreCartesParPack; i++)
                CartesObtenues.Add(TirerUneCarte(catalogue));

            // On « paye » seulement quand le tirage a réussi
            if (estGratuit)
                Preferences.Default.Set(CleDernierPackGratuit, Aujourdhui);
            else
                Preferences.Default.Set(ClePieces, Pieces - PrixPack);

            ChargerDonnees();

            // On commence par la première carte
            indexCarte = 0;
            CarteAffichee = CartesObtenues[0];
            OnPropertyChanged(nameof(PositionTexte));
            OnPropertyChanged(nameof(TexteSuivant));
            PackOuvert = true;
        }
        catch (Exception ex)
        {
            // Rien n'a été dépensé
            Message = ex is ApiException a ? a.Titre + " — " + a.Message
                                           : "Impossible d'ouvrir le pack : le serveur ne répond pas.";
        }
        finally
        {
            EstOccupe = false;
        }
    }

    /// <summary>
    /// Toucher la carte : on passe à la suivante.
    /// Après la dernière, le paquet se ferme et on revient au booster.
    /// </summary>
    [RelayCommand]
    private void CarteSuivante()
    {
        if (indexCarte + 1 < CartesObtenues.Count)
        {
            indexCarte++;
            CarteAffichee = CartesObtenues[indexCarte];
            // Si c'est la même voiture qu'avant (doublon), CarteAffichee ne change pas :
            // on prévient quand même la vue que la position a changé.
            OnPropertyChanged(nameof(PositionTexte));
            OnPropertyChanged(nameof(TexteSuivant));
        }
        else
        {
            FermerPack();
        }
    }

    [RelayCommand]
    private void FermerPack()
    {
        PackOuvert = false;
        CarteAffichee = null;
        indexCarte = 0;
    }
    #endregion

    #region Tirage selon la rareté
    private int Chance(string? rarete)
    {
        string cle = rarete?.ToLowerInvariant() ?? "";
        return chancesParRarete.TryGetValue(cle, out int chance) ? chance : ChanceRareteInconnue;
    }

    // 1) on tire une rareté (Rare plus fréquente que Légendaire)
    // 2) on tire une voiture au hasard parmi celles de cette rareté
    // Chaque carte est tirée séparément : une même voiture peut sortir plusieurs fois.
    private Carte TirerUneCarte(List<Carte> catalogue)
    {
        List<string> raretes = catalogue
            .Select(c => c.Rarete?.ToLowerInvariant() ?? "")
            .Distinct()
            .ToList();

        int total = raretes.Sum(Chance);
        int tirage = Random.Shared.Next(total);   // ex. 0 à 99 pour Rare 70 / Épique 25 / Légendaire 5

        string rareteTiree = raretes[0];
        int cumul = 0;
        foreach (string r in raretes)
        {
            cumul += Chance(r);
            if (tirage < cumul) { rareteTiree = r; break; }
        }

        List<Carte> candidates = catalogue
            .Where(c => (c.Rarete?.ToLowerInvariant() ?? "") == rareteTiree)
            .ToList();
        return candidates[Random.Shared.Next(candidates.Count)];
    }
    #endregion
}
