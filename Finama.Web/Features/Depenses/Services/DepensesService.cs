using System.Net.Http.Headers;
using System.Net.Http.Json;
using Finama.Web.Core.Http;
using Finama.Web.Features.Depenses.Models;
using Microsoft.AspNetCore.Components.Forms;

namespace Finama.Web.Features.Depenses.Services;

/// <summary>Demandes de dépense : registre, bon, décision, paiements, justificatifs.</summary>
public sealed class DepensesService
{
    private const string Base = "api/depenses";
    public const long TaillePieceMax = 5 * 1024 * 1024;

    private readonly ApiClient _api;
    private readonly HttpClient _http;

    public DepensesService(ApiClient api, HttpClient http)
    {
        _api = api;
        _http = http;
    }

    public Task<ResultatApi<RegistreDepensesDto>> RegistreAsync(DateTime? du, DateTime? au)
    {
        var filtres = new List<string>();
        if (du is { } d) filtres.Add($"du={d:yyyy-MM-dd}");
        if (au is { } a) filtres.Add($"au={a:yyyy-MM-dd}");
        return _api.GetAsync<RegistreDepensesDto>(filtres.Count == 0 ? $"{Base}/registre" : $"{Base}/registre?{string.Join('&', filtres)}");
    }

    public Task<ResultatApi<DepenseDetailDto>> DetailAsync(Guid id) => _api.GetAsync<DepenseDetailDto>($"{Base}/{id}");

    public Task<ResultatApi<ParametresDepensesDto>> EnregistrerParametresAsync(decimal seuil)
        => _api.PutAsync<ParametresDepensesDto>($"{Base}/parametres", new ParametresDepensesDto(seuil), succes: "Réglage enregistré.");

    // ── Caisse, budgets, dépenses récurrentes ──

    public Task<ResultatApi<List<CaisseOuverteDto>>> CaissesAsync() => _api.GetAsync<List<CaisseOuverteDto>>($"{Base}/caisses");

    public Task<ResultatApi<BudgetsDepensesDto>> BudgetsAsync(int annee, int mois)
        => _api.GetAsync<BudgetsDepensesDto>($"{Base}/budgets?annee={annee}&mois={mois}");

    public Task<ResultatApi<BudgetsDepensesDto>> EnregistrerBudgetsAsync(List<SaveCategorieDepenseRequest> r)
        => _api.PutAsync<BudgetsDepensesDto>($"{Base}/budgets", r, succes: "Budgets enregistrés.");

    public Task<ResultatApi<List<DepenseRecurrenteDto>>> RecurrentesAsync() => _api.GetAsync<List<DepenseRecurrenteDto>>($"{Base}/recurrentes");

    public Task<ResultatApi<DepenseRecurrenteDto>> EnregistrerRecurrenteAsync(Guid? id, SaveDepenseRecurrenteRequest r)
        => id is { } i
            ? _api.PutAsync<DepenseRecurrenteDto>($"{Base}/recurrentes/{i}", r, succes: "Dépense récurrente enregistrée.")
            : _api.PostAsync<DepenseRecurrenteDto>($"{Base}/recurrentes", r, succes: "Dépense récurrente programmée.");

    public Task<ResultatApi> SupprimerRecurrenteAsync(Guid id) => _api.DeleteAsync($"{Base}/recurrentes/{id}", succes: "Dépense récurrente supprimée.");

    public Task<ResultatApi<DepenseDetailDto>> GenererRecurrenteAsync(Guid id)
        => _api.PostAsync<DepenseDetailDto>($"{Base}/recurrentes/{id}/generer", null, succes: "Demande créée.");

    public Task<ResultatApi<DepenseDetailDto>> CreerAsync(SaveDepenseRequest r)
        => _api.PostAsync<DepenseDetailDto>(Base, r, succes: "Demande envoyée à la direction.");

    public Task<ResultatApi<DepenseDetailDto>> ModifierAsync(Guid id, SaveDepenseRequest r)
        => _api.PutAsync<DepenseDetailDto>($"{Base}/{id}", r, succes: "Demande modifiée et renvoyée à la direction.");

    public Task<ResultatApi<DepenseDetailDto>> DeciderAsync(Guid id, DecisionDepenseRequest r)
        => _api.PostAsync<DepenseDetailDto>($"{Base}/{id}/decision", r, succes: "Décision enregistrée.");

    public Task<ResultatApi<DepenseDetailDto>> PayerAsync(Guid id, PaiementDepenseRequest r)
        => _api.PostAsync<DepenseDetailDto>($"{Base}/{id}/paiements", r, succes: "Paiement enregistré.");

    public async Task<ResultatApi<DepenseDetailDto>> SupprimerPaiementAsync(Guid id, Guid paiementId)
        => await EnvoyerAsync(new HttpRequestMessage(HttpMethod.Delete, $"{Base}/{id}/paiements/{paiementId}"), "Suppression impossible.");

    public Task<ResultatApi<DepenseDetailDto>> AnnulerAsync(Guid id, string? motif)
        => _api.PostAsync<DepenseDetailDto>($"{Base}/{id}/annuler", new AnnulerDepenseRequest(motif), succes: "Demande annulée.");

    public async Task<ResultatApi<DepenseDetailDto>> SupprimerPieceAsync(Guid id, Guid pieceId)
        => await EnvoyerAsync(new HttpRequestMessage(HttpMethod.Delete, $"{Base}/{id}/pieces/{pieceId}"), "Suppression impossible.");

    /// <summary>Envoie un justificatif ; les photos sont réduites (1600 px) pour rester légères.</summary>
    public async Task<ResultatApi<DepenseDetailDto>> AjouterPieceAsync(Guid id, IBrowserFile fichier, int type)
    {
        var estImage = fichier.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase);
        var estPdf = fichier.ContentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase);
        if (!estImage && !estPdf) return new(false, null, "Choisissez une photo ou un fichier PDF.");

        try
        {
            var source = fichier;
            var nom = fichier.Name;
            if (estImage && fichier.Size > 700_000)
            {
                source = await fichier.RequestImageFileAsync("image/jpeg", 1600, 1600);
                nom = Path.ChangeExtension(fichier.Name, ".jpg");
            }
            if (source.Size > TaillePieceMax) return new(false, null, "Fichier trop lourd : 5 Mo au maximum.");

            await using var flux = source.OpenReadStream(TaillePieceMax);
            using var contenu = new StreamContent(flux);
            contenu.Headers.ContentType = new MediaTypeHeaderValue(source.ContentType);
            using var formulaire = new MultipartFormDataContent
            {
                { contenu, "fichier", nom },
                { new StringContent(type.ToString()), "type" }
            };
            return await EnvoyerAsync(new HttpRequestMessage(HttpMethod.Post, $"{Base}/{id}/pieces") { Content = formulaire }, "Envoi impossible.");
        }
        catch (IOException) { return new(false, null, "Fichier trop lourd : 5 Mo au maximum."); }
    }

    public string UrlPiece(Guid id, Guid pieceId) => $"{Base}/{id}/pieces/{pieceId}";

    public Task<ResultatApi<byte[]>> PieceAsync(Guid id, Guid pieceId) => _api.GetOctetsAsync(UrlPiece(id, pieceId));

    public static string UrlExport(DateTime du, DateTime au) => $"{Base}/export?du={du:yyyy-MM-dd}&au={au:yyyy-MM-dd}";

    private async Task<ResultatApi<DepenseDetailDto>> EnvoyerAsync(HttpRequestMessage requete, string erreur)
    {
        try
        {
            using (requete)
            using (var reponse = await _http.SendAsync(requete))
            {
                if (!reponse.IsSuccessStatusCode)
                    return new(false, null, await ApiClient.LireMessageErreurAsync(reponse, erreur), reponse.StatusCode);
                var detail = await reponse.Content.ReadFromJsonAsync<DepenseDetailDto>();
                return new(true, detail, "", reponse.StatusCode);
            }
        }
        catch (HttpRequestException) { return new(false, null, ApiClient.MessageReseau); }
        catch (TaskCanceledException) { return new(false, null, ApiClient.MessageReseau); }
    }
}
