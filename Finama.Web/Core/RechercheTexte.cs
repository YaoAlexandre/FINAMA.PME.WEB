using System.Globalization;
using System.Text;

namespace Finama.Web.Core;

/// <summary>
/// Recherche tolérante : sans accents ni majuscules, mots dans n'importe quel ordre
/// (« panache adjama » trouve « ADJAMA Panaché »).
/// </summary>
public static class RechercheTexte
{
    public static string Normaliser(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";
        var d = s.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(d.Length);
        foreach (var ch in d)
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) sb.Append(ch);
        return sb.ToString();
    }

    /// <summary>Mots de la recherche, normalisés (vide : tout correspond).</summary>
    public static string[] Mots(string? recherche)
        => Normaliser(recherche).Split(' ', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Vrai si chaque mot apparaît dans au moins un des champs.</summary>
    public static bool Correspond(string[] mots, params string?[] champs)
    {
        if (mots.Length == 0) return true;
        var texte = string.Join(' ', champs.Where(c => !string.IsNullOrWhiteSpace(c)).Select(Normaliser));
        return mots.All(texte.Contains);
    }
}
