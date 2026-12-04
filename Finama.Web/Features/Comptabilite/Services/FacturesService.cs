using System.Net.Http.Json;
using Finama.Web.Core.Securite;

namespace Finama.Web.Features.Comptabilite.Services;

public interface IFacturesService
{
    Task<PagedResultDto<FactureDto>?> GetFacturesAsync(int page = 1, int pageSize = 20, bool inclureAnnulees = true);
    Task<FactureDto?> GetFactureAsync(Guid id);
    Task<FactureDto?> CreerFactureAsync(CreerFactureRequest request);
    Task<byte[]?> GetFacturePdfAsync(Guid id);

    // Brouillon et avoir (lèvent InvalidOperationException avec le message de l'API)
    Task<FactureDto?> ModifierBrouillonAsync(Guid id, CreerFactureRequest request);
    Task SupprimerBrouillonAsync(Guid id);
    Task<FactureDto?> EmettreAsync(Guid id);
    Task<FactureDto?> AnnulerParAvoirAsync(Guid id, string? motif);
    /// <summary>Remplace une facture émise : avoir sur l'ancienne + nouvelle facture émise (renvoie la nouvelle).</summary>
    Task<FactureDto?> CorrigerAsync(Guid id, CreerFactureRequest request);
}

public sealed class FacturesService : IFacturesService
{
    private readonly HttpClient _http;
    private readonly IdentifiantAppareil _appareil;

    public FacturesService(HttpClient http, IdentifiantAppareil appareil)
    {
        _http = http;
        _appareil = appareil;
    }

    // ─── Factures ─────────────────────────────────────────────────────────────
    public async Task<PagedResultDto<FactureDto>?> GetFacturesAsync(int page = 1, int pageSize = 20, bool inclureAnnulees = true)
    {
        await _appareil.GarantirAsync();
        return await _http.GetFromJsonAsync<PagedResultDto<FactureDto>>(
            $"api/factures?page={page}&pageSize={pageSize}&inclureAnnulees={inclureAnnulees.ToString().ToLowerInvariant()}");
    }

    public async Task<FactureDto?> GetFactureAsync(Guid id)
    {
        await _appareil.GarantirAsync();
        return await _http.GetFromJsonAsync<FactureDto>($"api/factures/{id}");
    }

    public async Task<FactureDto?> CreerFactureAsync(CreerFactureRequest request)
    {
        await _appareil.GarantirAsync();
        var r = await _http.PostAsJsonAsync("api/factures", request);
        if (!r.IsSuccessStatusCode)
            throw new InvalidOperationException(await ApiClient.LireMessageErreurAsync(r, "La facture n'a pas pu être créée."));
        return await r.Content.ReadFromJsonAsync<FactureDto>();
    }

    public async Task<byte[]?> GetFacturePdfAsync(Guid id)
    {
        await _appareil.GarantirAsync();
        var r = await _http.GetAsync($"api/factures/{id}/pdf");
        if (!r.IsSuccessStatusCode) return null;
        return await r.Content.ReadAsByteArrayAsync();
    }

    // ─── Brouillon et avoir ───────────────────────────────────────────────────
    public async Task<FactureDto?> ModifierBrouillonAsync(Guid id, CreerFactureRequest request)
    {
        await _appareil.GarantirAsync();
        return await LireAsync(await _http.PutAsJsonAsync($"api/factures/{id}", request), "Le brouillon n'a pas pu être enregistré.");
    }

    public async Task SupprimerBrouillonAsync(Guid id)
    {
        await _appareil.GarantirAsync();
        var r = await _http.DeleteAsync($"api/factures/{id}");
        if (!r.IsSuccessStatusCode)
            throw new InvalidOperationException(await ApiClient.LireMessageErreurAsync(r, "Le brouillon n'a pas pu être supprimé."));
    }

    public async Task<FactureDto?> EmettreAsync(Guid id)
    {
        await _appareil.GarantirAsync();
        return await LireAsync(await _http.PostAsync($"api/factures/{id}/emettre", null), "La facture n'a pas pu être émise.");
    }

    public async Task<FactureDto?> AnnulerParAvoirAsync(Guid id, string? motif)
    {
        await _appareil.GarantirAsync();
        return await LireAsync(await _http.PostAsJsonAsync($"api/factures/{id}/avoir", new { Motif = motif }), "L'avoir n'a pas pu être créé.");
    }

    public async Task<FactureDto?> CorrigerAsync(Guid id, CreerFactureRequest request)
    {
        await _appareil.GarantirAsync();
        return await LireAsync(await _http.PostAsJsonAsync($"api/factures/{id}/corriger", request), "La facture n'a pas pu être corrigée.");
    }

    private static async Task<FactureDto?> LireAsync(HttpResponseMessage r, string erreur)
    {
        if (!r.IsSuccessStatusCode)
            throw new InvalidOperationException(await ApiClient.LireMessageErreurAsync(r, erreur));
        return await r.Content.ReadFromJsonAsync<FactureDto>();
    }

}
