namespace APCommun.Models
{
    /// <summary>
    /// EF022 : période choisie pour l'historique du cours (1 heure, 24 heures, 7 jours, 30 jours, tout).
    /// L'API ne propose que le paramètre « limit » (nombre de points) : on reçoit les derniers points,
    /// puis on garde ici ceux de la période choisie.
    /// </summary>
    public class PeriodeCours
    {
        public string Libelle { get; }
        /// <summary>Durée de la période ; null = tout l'historique reçu.</summary>
        public TimeSpan? Duree { get; }

        public PeriodeCours(string libelle, TimeSpan? duree)
        {
            Libelle = libelle;
            Duree = duree;
        }

        public override string ToString() => Libelle;

        /// <summary>Périodes proposées dans la liste déroulante de la fiche.</summary>
        public static IReadOnlyList<PeriodeCours> Toutes { get; } = new[]
        {
            new PeriodeCours(Services.Textes.Periode_1h, TimeSpan.FromHours(1)),
            new PeriodeCours(Services.Textes.Periode_24h, TimeSpan.FromHours(24)),
            new PeriodeCours(Services.Textes.Periode_7j, TimeSpan.FromDays(7)),
            new PeriodeCours(Services.Textes.Periode_30j, TimeSpan.FromDays(30)),
            new PeriodeCours(Services.Textes.Periode_Tout, null),
        };

        /// <summary>Période affichée à l'ouverture de la fiche.</summary>
        public static PeriodeCours ParDefaut => Toutes[^1];

        /// <summary>
        /// Garde les points de la période, comptée à partir du point le plus récent
        /// (et non de l'heure du téléphone : si le dernier cours date d'hier, « 1 heure »
        /// montre quand même la dernière heure connue). Les points sont triés par date.
        /// </summary>
        public List<PointCours> Filtrer(IEnumerable<PointCours> points)
        {
            List<PointCours> tries = points.OrderBy(p => p.Date).ToList();
            if (Duree == null || tries.Count == 0) return tries;

            DateTime debut = tries[^1].Date - Duree.Value;
            return tries.Where(p => p.Date >= debut).ToList();
        }
    }
}
