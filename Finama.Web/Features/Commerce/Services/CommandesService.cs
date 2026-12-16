using Microsoft.AspNetCore.Components;

namespace Finama.Web.Features.Commerce.Services;

/// <summary>Commandes clients (abonnés payants) : réserver des articles, puis les vendre à la caisse ou annuler.</summary>
public interface ICommandesService
{
    Task<List<CommandeDto>> ListerAsync(StatutCommande? statut, Guid? magasinId = null);
    Task<CommandeDto?> ObtenirAsync(Guid id);
    Task<CommandeDto?> CreerAsync(CreerCommandeRequest request);
    Task<CommandeDto?> AnnulerAsync(Guid id, string? motif);
    Task<CommandeDto?> ChangerDateAsync(Guid id, DateTime? datePrevue);
    Task<int> NombreEnAttenteAsync(Guid? magasinId = null);
    Task<List<BesoinCommandeDto>> BesoinsAsync(Guid? magasinId = null);
}

public sealed class CommandesService : CommerceServiceBase, ICommandesService
{
    private const string Base = "api/commerce/commandes";

    public CommandesService(HttpClient http, ILocalStorage stockage, NavigationManager nav, ErreursCommerce erreurs)
        : base(http, stockage, nav, erreurs) { }

    public async Task<List<CommandeDto>> ListerAsync(StatutCommande? statut, Guid? magasinId = null)
    {
        var filtres = new List<string>();
        if (statut.HasValue) filtres.Add($"statut={(int)statut.Value}");
        if (magasinId.HasValue) filtres.Add($"magasinId={magasinId}");
        return await ListeAsync<CommandeDto>(filtres.Count == 0 ? Base : $"{Base}?{string.Join('&', filtres)}");
    }

    public async Task<CommandeDto?> ObtenirAsync(Guid id)
        => await LireAsync<CommandeDto>(await EnvoyerAsync(HttpMethod.Get, $"{Base}/{id}"));

    public async Task<CommandeDto?> CreerAsync(CreerCommandeRequest request)
        => await LireAsync<CommandeDto>(await EnvoyerAsync(HttpMethod.Post, Base, request));

    public async Task<CommandeDto?> AnnulerAsync(Guid id, string? motif)
        => await LireAsync<CommandeDto>(await EnvoyerAsync(HttpMethod.Post, $"{Base}/{id}/annuler", new { motif }));

    /// <summary>Nouvelle date « pour le » (null = tout de suite).</summary>
    public async Task<CommandeDto?> ChangerDateAsync(Guid id, DateTime? datePrevue)
        => await LireAsync<CommandeDto>(await EnvoyerAsync(HttpMethod.Post, $"{Base}/{id}/date", new { datePrevue = datePrevue?.ToString("yyyy-MM-dd") }));

    public async Task<int> NombreEnAttenteAsync(Guid? magasinId = null)
        => (await LireAsync<NombreReponse>(await EnvoyerAsync(HttpMethod.Get,
               magasinId.HasValue ? $"{Base}/en-attente/nombre?magasinId={magasinId}" : $"{Base}/en-attente/nombre")))?.Nombre ?? 0;

    public async Task<List<BesoinCommandeDto>> BesoinsAsync(Guid? magasinId = null)
        => await ListeAsync<BesoinCommandeDto>(magasinId.HasValue ? $"{Base}/besoins?magasinId={magasinId}" : $"{Base}/besoins");

    private sealed record NombreReponse(int Nombre);
}
