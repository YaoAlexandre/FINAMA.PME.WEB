using System.Net.Http.Json;
using Microsoft.AspNetCore.Components.Authorization;

namespace Finama.Web.Features.TableauBord.Services;

/// <summary>
/// Modules ouverts à l'entreprise connectée (menus, accueil des modules, garde de navigation).
/// Chargé une fois par session ; l'API reste la vraie barrière (403 MODULE_INACTIF).
/// </summary>
public class ModulesService
{
    private readonly HttpClient _http;
    private Task<ModulesEntreprise>? _chargement;

    public ModulesService(HttpClient http, AuthenticationStateProvider auth)
    {
        _http = http;
        // Changement de compte ou d'entreprise (mode support) : les modules sont relus
        auth.AuthenticationStateChanged += _ => Reinitialiser();
    }

    public void Reinitialiser()
    {
        _chargement = null;
        Actuels = ModulesEntreprise.Tous;
    }

    public ModulesEntreprise Actuels { get; private set; } = ModulesEntreprise.Tous;

    public async Task<ModulesEntreprise> ChargerAsync(bool forcer = false)
    {
        if (forcer) _chargement = null;
        _chargement ??= LireAsync();
        Actuels = await _chargement;
        return Actuels;
    }

    private async Task<ModulesEntreprise> LireAsync()
    {
        try
        {
            return await _http.GetFromJsonAsync<ModulesEntreprise>("api/entreprise/modules") ?? ModulesEntreprise.Tous;
        }
        catch
        {
            _chargement = null;               // nouvel essai au prochain appel
            return ModulesEntreprise.Tous;    // en cas de panne réseau on n'enlève rien : l'API protège de toute façon
        }
    }

    /// <summary>Code de module utilisé par MainLayout : COMPTA, COMMERCE, ADMIN, MODULES.</summary>
    public bool EstActif(string codeModule) => codeModule switch
    {
        "COMPTA" => Actuels.Comptabilite,
        "COMMERCE" => Actuels.Commerce,
        "VENTES" => Actuels.GestionCommerciale,
        "DEPENSES" => Actuels.Depenses,
        _ => true
    };
}

/// <summary>Abonnement de l'entreprise : formule, échéance, délai de grâce et essai des fonctions payantes.</summary>
/// <param name="Plan">Trial, Starter, Pro ou Business.</param>
/// <param name="FinAcces">Échéance + délai de grâce : au-delà, l'accès est bloqué.</param>
/// <param name="EnGrace">Échéance dépassée, encore dans le délai de grâce.</param>
/// <param name="EssaiProJusquau">Essai : fonctions payantes ouvertes jusqu'à cette date (null sinon).</param>
public record AbonnementEntreprise(string Plan, DateTime? ExpireAt, int JoursGrace, DateTime? FinAcces, bool EnGrace, DateTime? EssaiProJusquau);

/// <param name="SansEntreprise">Compte plateforme (SuperAdmin hors mode support) : aucune donnée d'entreprise.</param>
/// <param name="AbonnementPayant">Faux pendant l'essai gratuit : les fonctions réservées sont verrouillées.</param>
/// <param name="FinEssai">Date de fin de l'essai gratuit (null si l'entreprise paie) : bandeau « il vous reste X jours ».</param>
/// <param name="Depenses">Module optionnel « Dépenses », activé par le SuperAdmin pour certaines entreprises.</param>
public record ModulesEntreprise(int Modules, bool Comptabilite, bool GestionCommerciale, bool Commerce, bool SansEntreprise = false,
    bool AbonnementPayant = true, DateTime? FinEssai = null, bool Depenses = false, AbonnementEntreprise? Abonnement = null)
{
    public static readonly ModulesEntreprise Tous = new(7, true, true, true);
}