using System.Text;

namespace TalosChallenge.WebApi.Application.Common;

/// <summary>
/// Utilidades de normalización y sanitización de formato para entradas de texto.
/// </summary>
public static class TextNormalizer
{
    /// <summary>
    /// Recorta whitespace, colapsa espacios consecutivos, elimina caracteres de control y normaliza Unicode (NFC).
    /// Preserva caracteres válidos como apóstrofos (ej. <c>O'Brien</c>).
    /// </summary>
    public static string Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;

        var sb = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            if (char.IsWhiteSpace(c))
            {
                if (sb.Length > 0 && sb[^1] != ' ') sb.Append(' ');
            }
            else if (!char.IsControl(c))
            {
                sb.Append(c);
            }
        }

        return sb.ToString().TrimEnd().Normalize(NormalizationForm.FormC);
    }

    /// <summary>
    /// Limpia y normaliza un email en lowercase.
    /// </summary>
    public static string Email(string? value) => Clean(value).ToLowerInvariant();

    /// <summary>
    /// Limpia y normaliza un código (ej. código ISO de moneda) en uppercase.
    /// </summary>
    public static string Code(string? value) => Clean(value).ToUpperInvariant();
}
