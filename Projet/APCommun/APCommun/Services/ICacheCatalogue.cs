using APCommun.Models;
using Microsoft.Maui.Storage;
using Newtonsoft.Json;

namespace APCommun.Services
{
    /// <summary>
    /// Cache local limité du catalogue (section 2.1) : la dernière liste reçue est relue quand le réseau est coupé.
    /// Isolé par compte et effacé à la déconnexion (section 12, EF004).
    /// </summary>
    public interface ICacheCatalogue
    {
        Task SauvegarderAsync(string compte, IReadOnlyCollection<Carte> cartes);
        Task<List<Carte>?> ChargerAsync(string compte);
        void EffacerTout();
    }

    public sealed class CacheCatalogue : ICacheCatalogue
    {
        private const string Prefixe = "catalogue_";
        private readonly IFileSystem fichiers;

        public CacheCatalogue(IFileSystem fichiers) => this.fichiers = fichiers;

        // Le nom du compte devient un nom de fichier sûr (aucun séparateur de chemin).
        private string Chemin(string compte)
        {
            string sur = new string((compte ?? "").Where(char.IsLetterOrDigit).ToArray());
            return Path.Combine(fichiers.CacheDirectory, Prefixe + (sur.Length == 0 ? "anonyme" : sur.ToLowerInvariant()) + ".json");
        }

        public async Task SauvegarderAsync(string compte, IReadOnlyCollection<Carte> cartes)
        {
            try { await File.WriteAllTextAsync(Chemin(compte), JsonConvert.SerializeObject(cartes)); }
            catch { /* le cache est facultatif : une écriture ratée ne bloque jamais l'écran */ }
        }

        public async Task<List<Carte>?> ChargerAsync(string compte)
        {
            try
            {
                string chemin = Chemin(compte);
                if (!File.Exists(chemin)) return null;
                return JsonConvert.DeserializeObject<List<Carte>>(await File.ReadAllTextAsync(chemin));
            }
            catch { return null; }
        }

        public void EffacerTout()
        {
            try
            {
                foreach (string f in Directory.GetFiles(fichiers.CacheDirectory, Prefixe + "*.json"))
                    File.Delete(f);
            }
            catch { }
        }
    }
}
