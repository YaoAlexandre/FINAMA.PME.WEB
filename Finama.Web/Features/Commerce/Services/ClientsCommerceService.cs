using Microsoft.AspNetCore.Components;

namespace Finama.Web.Features.Commerce.Services;

public interface IClientsCommerceService
{
    Task<List<ClientCommerceDto>> RechercherClientsAsync(string? recherche = null, bool livreurs = false);
    /// <summary>Encaisse tout ou partie de ce que doit un client / livreur (ventes à crédit).</summary>
    Task<ReglementCreditCommerceDto?> EncaisserCreditAsync(Guid id, EncaisserCreditCommerceRequest request);
    Task<ClientDetailCommerceDto?> GetClientAsync(Guid id);
    /// <summary>Ventes confiées à un livreur, du jour <paramref name="du"/> au jour <paramref name="au"/> inclus.</summary>
    Task<List<LivraisonCommerceDto>> LivraisonsAsync(Guid livreurId, DateTime du, DateTime au);
    /// <summary>Toutes les livraisons (ou celles d'un livreur), du jour <paramref name="du"/> au jour <paramref name="au"/> inclus.</summary>
    Task<List<LivraisonCommerceDto>> ToutesLivraisonsAsync(Guid? livreurId, DateTime du, DateTime au);
    /// <summary>Versements reçus des livreurs (ou d'un livreur), du jour <paramref name="du"/> au jour <paramref name="au"/> inclus.</summary>
    Task<List<VersementLivreurCommerceDto>> VersementsLivreursAsync(Guid? livreurId, DateTime du, DateTime au);
    Task<ClientCommerceDto?> CreerClientAsync(SaveClientCommerceRequest request);
    Task<ClientCommerceDto?> ModifierClientAsync(Guid id, SaveClientCommerceRequest request);
    Task<bool> DefinirClientActifAsync(Guid id, bool actif);
}

public sealed class ClientsCommerceService : CommerceServiceBase, IClientsCommerceService
{
    public ClientsCommerceService(HttpClient http, ILocalStorage stockage, NavigationManager nav, ErreursCommerce erreurs)
        : base(http, stockage, nav, erreurs) { }

    // ─── CLIENTS ─────────────────────────────────────────────────────────────

    public async Task<List<ClientCommerceDto>> RechercherClientsAsync(string? recherche = null, bool livreurs = false)
    {
        var url = $"api/commerce/clients?livreurs={livreurs.ToString().ToLowerInvariant()}";
        if (!string.IsNullOrWhiteSpace(recherche)) url += $"&recherche={Uri.EscapeDataString(recherche)}";
        return await ListeAsync<ClientCommerceDto>(url);
    }

    public async Task<ReglementCreditCommerceDto?> EncaisserCreditAsync(Guid id, EncaisserCreditCommerceRequest request)
        => await LireAsync<ReglementCreditCommerceDto>(await EnvoyerAsync(HttpMethod.Post, $"api/commerce/credits/{id}/encaisser", request));

    public async Task<ClientDetailCommerceDto?> GetClientAsync(Guid id)
        => await LireAsync<ClientDetailCommerceDto>(await EnvoyerAsync(HttpMethod.Get, $"api/commerce/clients/{id}"));

    public async Task<List<LivraisonCommerceDto>> LivraisonsAsync(Guid livreurId, DateTime du, DateTime au)
        => await ListeAsync<LivraisonCommerceDto>($"api/commerce/clients/{livreurId}/livraisons?du={du:yyyy-MM-dd}&au={au:yyyy-MM-dd}");

    public async Task<List<LivraisonCommerceDto>> ToutesLivraisonsAsync(Guid? livreurId, DateTime du, DateTime au)
        => await ListeAsync<LivraisonCommerceDto>($"api/commerce/clients/livraisons?du={du:yyyy-MM-dd}&au={au:yyyy-MM-dd}{(livreurId is { } id ? $"&livreurId={id}" : "")}");

    public async Task<List<VersementLivreurCommerceDto>> VersementsLivreursAsync(Guid? livreurId, DateTime du, DateTime au)
        => await ListeAsync<VersementLivreurCommerceDto>($"api/commerce/clients/versements-livreurs?du={du:yyyy-MM-dd}&au={au:yyyy-MM-dd}{(livreurId is { } id ? $"&livreurId={id}" : "")}");

    public async Task<ClientCommerceDto?> CreerClientAsync(SaveClientCommerceRequest request)
        => await LireAsync<ClientCommerceDto>(await EnvoyerAsync(HttpMethod.Post, "api/commerce/clients", request));

    public async Task<ClientCommerceDto?> ModifierClientAsync(Guid id, SaveClientCommerceRequest request)
        => await LireAsync<ClientCommerceDto>(await EnvoyerAsync(HttpMethod.Put, $"api/commerce/clients/{id}", request));

    public async Task<bool> DefinirClientActifAsync(Guid id, bool actif)
        => Ok(await EnvoyerAsync(HttpMethod.Post, $"api/commerce/clients/{id}/actif?actif={actif.ToString().ToLower()}"));

}
