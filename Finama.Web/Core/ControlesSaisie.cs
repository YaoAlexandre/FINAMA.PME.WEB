using System.Text.RegularExpressions;

namespace Finama.Web.Core;

/// <summary>
/// Mêmes règles que le serveur (Finama.Core.Validation.ValidationContact), pour un message immédiat à l'écran.
/// Téléphone : norme UIT E.164 = 15 chiffres max ; saisie 17 caractères max (« + » et espaces).
/// </summary>
public static partial class ControlesSaisie
{
    public const int TelephoneSaisieMax = 17;
    public const int TelephoneChiffresMin = 8;
    public const int TelephoneChiffresMax = 15;

    [GeneratedRegex(@"^\+?[0-9 ]+$")] private static partial Regex Tel();
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$")] private static partial Regex Mail();

    /// <summary>Message d'erreur, ou null si la valeur est vide ou correcte.</summary>
    public static string? Telephone(string? v)
    {
        if (string.IsNullOrWhiteSpace(v)) return null;
        var t = v.Trim();
        if (t.Length > TelephoneSaisieMax) return Langue.T("{0} caractères maximum.", TelephoneSaisieMax);
        if (!Tel().IsMatch(t)) return Langue.T("Chiffres, espaces et « + » initial uniquement.");
        var n = t.Replace(" ", "").TrimStart('+').Length;
        if (n < TelephoneChiffresMin) return Langue.T("{0} chiffres au minimum.", TelephoneChiffresMin);
        if (n > TelephoneChiffresMax) return Langue.T("{0} chiffres au maximum (norme internationale).", TelephoneChiffresMax);
        return null;
    }

    public static string? Email(string? v)
    {
        if (string.IsNullOrWhiteSpace(v)) return null;
        var e = v.Trim();
        return e.Length > 254 || !Mail().IsMatch(e) ? Langue.T("Adresse invalide : format attendu nom@domaine.com") : null;
    }

    public static string? Nom(string? v, int min = 2, int max = 150)
    {
        if (string.IsNullOrWhiteSpace(v)) return Langue.T("Obligatoire.");
        var n = v.Trim().Length;
        return n < min ? Langue.T("{0} caractères au minimum.", min) : n > max ? Langue.T("{0} caractères au maximum.", max) : null;
    }
}
