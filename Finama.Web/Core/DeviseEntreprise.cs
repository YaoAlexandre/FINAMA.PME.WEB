using Finama.Web.Core.Stockage;

namespace Finama.Web.Core;

/// <summary>
/// Devise de l'entreprise connectée (symbole enregistré à la connexion : « FCFA », « € », « FG »…).
/// Les pages appellent <see cref="ChargerAsync"/> à l'ouverture ; les composants lisent ensuite <see cref="Symbole"/>.
/// </summary>
public sealed class DeviseEntreprise
{
    private readonly ILocalStorage _stockage;
    public DeviseEntreprise(ILocalStorage stockage) => _stockage = stockage;

    /// <summary>Symbole complet, pour les libellés et les reçus (ex. « FCFA »).</summary>
    public string Symbole { get; private set; } = "FCFA";

    /// <summary>Forme courte pour les montants serrés : « F » pour le franc CFA, sinon le symbole.</summary>
    public string Court => Symbole is "FCFA" or "F CFA" or "CFA" ? "F" : Symbole;

    /// <summary>Relit la devise (elle change en mode support ou après une reconnexion).</summary>
    public async Task<string> ChargerAsync()
    {
        var s = await _stockage.LireAsync(ClesStockage.Devise);
        Symbole = string.IsNullOrWhiteSpace(s) ? "FCFA" : s.Trim();
        return Symbole;
    }

    /// <summary>« 12 500 FCFA »</summary>
    public string Montant(decimal m) => $"{m:N0} {Symbole}";

    /// <summary>« 12 500 F »</summary>
    public string MontantCourt(decimal m) => $"{m:N0} {Court}";
}
