namespace APCommun.Vue.Controles;

/// <summary>
/// Courbe de l'historique des cours (EF021) dessinée avec GraphicsView : points ordonnés par date, repères de min/max
/// imprimés en texte par l'écran (la courbe seule ne porte jamais l'information : UX003).
/// </summary>
public sealed class PriceChartDrawable : IDrawable
{
    public IReadOnlyList<Quote> Points { get; set; } = Array.Empty<Quote>();

    public void Draw(ICanvas canvas, RectF dirty)
    {
        if (Points.Count < 2) return;
        var ordered = Points.OrderBy(p => p.Timestamp).ToList();
        var min = (float)ordered.Min(p => p.Price);
        var max = (float)ordered.Max(p => p.Price);
        var span = Math.Max(max - min, 0.0001f);
        const float pad = 10f;
        var w = dirty.Width - 2 * pad;
        var h = dirty.Height - 2 * pad;

        canvas.StrokeColor = Color.FromArgb("#8895A0");
        canvas.StrokeSize = 1;
        canvas.DrawLine(pad, dirty.Height - pad, dirty.Width - pad, dirty.Height - pad);

        var path = new PathF();
        for (var i = 0; i < ordered.Count; i++)
        {
            var x = pad + w * i / (ordered.Count - 1);
            var y = pad + h - h * ((float)ordered[i].Price - min) / span;
            if (i == 0) path.MoveTo(x, y); else path.LineTo(x, y);
        }
        canvas.StrokeColor = Color.FromArgb("#B7791F");
        canvas.StrokeSize = 3;
        canvas.StrokeLineJoin = LineJoin.Round;
        canvas.DrawPath(path);

        var last = path.LastPoint;
        canvas.FillColor = Color.FromArgb("#B7791F");
        canvas.FillCircle(last.X, last.Y, 5);
    }
}
