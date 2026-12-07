using APCommun.Models;
using Microsoft.Maui.Graphics;

namespace APCommun.Vues;

/// <summary>Courbe de l'historique du cours, dessinée avec Microsoft.Maui.Graphics (aucun paquet en plus).</summary>
public class GraphiqueCoursDrawable : IDrawable
{
    private static readonly Color Accent = Color.FromArgb("#7C5CFF");
    private static readonly Color Grille = Color.FromArgb("#272E55");
    private static readonly Color Texte = Color.FromArgb("#8B93B8");

    public IReadOnlyList<PointCours> Points { get; set; } = Array.Empty<PointCours>();

    /// <summary>Unité des prix (devise ou unité virtuelle), écrite au-dessus de l'axe (EF022).</summary>
    public string Unite { get; set; } = "";

    public void Draw(ICanvas canvas, RectF zone)
    {
        if (Points.Count < 2) return;

        const float gauche = 56, droite = 14, haut = 24, bas = 28;
        float l = zone.Width - gauche - droite;
        float h = zone.Height - haut - bas;
        if (l <= 0 || h <= 0) return;

        // Les prix sont des decimal (RM012) : on les convertit en double uniquement pour le dessin.
        double min = (double)Points.Min(p => p.Prix), max = (double)Points.Max(p => p.Prix);
        if (Math.Abs(max - min) < 1e-9) { min -= 1; max += 1; }
        else { double marge = (max - min) * 0.1; min -= marge; max += marge; }

        DateTime t0 = Points[0].Date, t1 = Points[^1].Date;
        double duree = (t1 - t0).TotalSeconds;

        PointF Pos(int i)
        {
            double fx = duree > 0 ? (Points[i].Date - t0).TotalSeconds / duree : (double)i / (Points.Count - 1);
            double fy = ((double)Points[i].Prix - min) / (max - min);
            return new PointF(gauche + (float)fx * l, haut + (float)(1 - fy) * h);
        }

        // Grille + repères de prix
        canvas.FontSize = 10;
        canvas.FontColor = Texte;
        if (Unite.Length > 0)
            canvas.DrawString(Unite, 0, 0, gauche - 8, 14, HorizontalAlignment.Right, VerticalAlignment.Top);
        canvas.StrokeSize = 1;
        canvas.StrokeColor = Grille;
        for (int k = 0; k < 4; k++)
        {
            float y = haut + h * k / 3f;
            canvas.DrawLine(gauche, y, gauche + l, y);
            double valeur = max - (max - min) * k / 3.0;
            canvas.DrawString(valeur.ToString("#,##0.##", Affichage.Fr), 0, y - 8, gauche - 8, 16,
                HorizontalAlignment.Right, VerticalAlignment.Center);
        }

        // Courbe et zone dégradée
        PathF ligne = new PathF();
        PathF zoneRemplie = new PathF();
        PointF premier = Pos(0);
        ligne.MoveTo(premier);
        zoneRemplie.MoveTo(premier.X, haut + h);
        zoneRemplie.LineTo(premier);
        for (int i = 1; i < Points.Count; i++)
        {
            PointF p = Pos(i);
            ligne.LineTo(p);
            zoneRemplie.LineTo(p);
        }
        PointF dernier = Pos(Points.Count - 1);
        zoneRemplie.LineTo(dernier.X, haut + h);
        zoneRemplie.Close();

        LinearGradientPaint degrade = new LinearGradientPaint
        {
            StartColor = Accent.WithAlpha(0.40f),
            EndColor = Accent.WithAlpha(0f),
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1)
        };
        canvas.SetFillPaint(degrade, new RectF(gauche, haut, l, h));
        canvas.FillPath(zoneRemplie);

        canvas.StrokeColor = Accent;
        canvas.StrokeSize = 2.5f;
        canvas.StrokeLineJoin = LineJoin.Round;
        canvas.DrawPath(ligne);

        canvas.FillColor = Accent;
        canvas.FillCircle(dernier, 5);

        // Repères de dates
        // ENF009 : jour/mois et heure au format de l'appareil
        string format = duree > 2 * 86400 ? Affichage.Fr.DateTimeFormat.MonthDayPattern : "g";
        canvas.FontColor = Texte;
        canvas.DrawString(t0.ToString(format, Affichage.Fr), gauche, haut + h + 6, 90, 16,
            HorizontalAlignment.Left, VerticalAlignment.Center);
        canvas.DrawString(t1.ToString(format, Affichage.Fr), gauche + l - 90, haut + h + 6, 90, 16,
            HorizontalAlignment.Right, VerticalAlignment.Center);
    }
}
