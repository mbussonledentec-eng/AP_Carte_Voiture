using System.Text;

namespace APCommun.Services.Infrastructure;

/// <summary>Construit une chaîne de requête encodée (aucune concaténation de valeurs non validées).</summary>
internal sealed class QueryBuilder
{
    private readonly StringBuilder _sb = new();

    public QueryBuilder Add(string name, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return this;
        _sb.Append(_sb.Length == 0 ? '?' : '&')
           .Append(Uri.EscapeDataString(name)).Append('=').Append(Uri.EscapeDataString(value.Trim()));
        return this;
    }

    public QueryBuilder Add(string name, int value) => Add(name, value.ToString(CultureInfo.InvariantCulture));

    public override string ToString() => _sb.ToString();
}
