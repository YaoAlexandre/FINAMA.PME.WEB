using System.Globalization;
using Microsoft.Extensions.Localization;

namespace Finama.Web.Ressources;

/// <summary>
/// Langue de l'interface (fr par défaut, en), choisie par l'utilisateur et gardée dans le navigateur.
/// Appliquée au démarrage : changer de langue recharge l'application.
/// </summary>
public static class Langue
{
    public const string Francais = "fr";
    public const string Anglais = "en";

    /// <summary>Code de la langue active : "fr" ou "en".</summary>
    public static string Code { get; private set; } = Francais;

    public static bool EstAnglais => Code == Anglais;

    private static IStringLocalizer? _textes;

    /// <summary>Fixe la culture de l'application (textes, montants, dates).</summary>
    public static void Appliquer(string? code)
    {
        Code = code == Anglais ? Anglais : Francais;
        // en-GB : dates jj/mm/aaaa, comme en français
        var culture = new CultureInfo(EstAnglais ? "en-GB" : "fr-FR");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }

    internal static void Initialiser(IStringLocalizer<Textes> textes) => _textes = textes;

    /// <summary>Traduction depuis du code hors composant (services, notifications). Le français est renvoyé tel quel s'il n'a pas de traduction.</summary>
    public static string T(string texte) => _textes is null || string.IsNullOrEmpty(texte) ? texte : _textes[texte];

    public static string T(string texte, params object[] valeurs) => _textes is null ? string.Format(texte, valeurs) : _textes[texte, valeurs];

    /// <summary>Même traduction, première lettre en minuscule (clé déjà présente avec une majuscule).</summary>
    public static string TMin(string texte, params object[] valeurs) { var s = valeurs.Length == 0 ? T(texte) : T(texte, valeurs); return s.Length == 0 ? s : char.ToLowerInvariant(s[0]) + s[1..]; }

    /// <summary>Même traduction, première lettre en majuscule (clé déjà présente en minuscule).</summary>
    public static string TMaj(string texte, params object[] valeurs) { var s = valeurs.Length == 0 ? T(texte) : T(texte, valeurs); return s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..]; }
}
