namespace APCommun.Services
{
    /// <summary>Horloge injectable (section 13.1) : permet de figer le temps dans les tests (fraîcheur, expiration).</summary>
    public interface IHorloge
    {
        DateTime Maintenant { get; }
        DateTime Aujourdhui { get; }
        DateTimeOffset MaintenantUtc { get; }
    }

    public sealed class HorlogeSysteme : IHorloge
    {
        public DateTime Maintenant => DateTime.Now;
        public DateTime Aujourdhui => DateTime.Today;
        public DateTimeOffset MaintenantUtc => DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Accès à l'horloge pour les modèles d'affichage (Carte, Offre, Reservation), qui ne reçoivent
    /// pas de constructeur injecté. C'est la même instance que celle du conteneur ; un test la remplace
    /// en une ligne : <c>Horloge.Actuelle = new HorlogeFigee(...)</c>.
    /// </summary>
    public static class Horloge
    {
        public static IHorloge Actuelle { get; set; } = new HorlogeSysteme();
        public static DateTime Maintenant => Actuelle.Maintenant;
        public static DateTimeOffset MaintenantUtc => Actuelle.MaintenantUtc;
    }
}
