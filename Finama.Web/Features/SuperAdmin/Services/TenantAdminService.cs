using System.Net.Http.Json;

namespace Finama.Web.Features.SuperAdmin.Services;

public interface ITenantAdminService
{
    // Entreprises
    Task<List<TenantAdminDto>> ObtenirTenantsAsync();
    Task<DashboardStatsDto?> ObtenirStatsAsync();
    Task<ResultatApi> ChangerStatutTenantAsync(Guid tenantId, bool actif);
    Task<ResultatApi> ActiverAbonnementAsync(Guid tenantId, ActiverAbonnementRequest request);
    Task<ResultatApi> ModifierEcheanceAsync(Guid tenantId, ModifierEcheanceRequest request);
    Task<ResultatApi> ModifierAccesAbonnementAsync(Guid tenantId, ModifierAccesAbonnementRequest request);
    Task<ResultatApi> InitialiserComptabiliteAsync(Guid tenantId);

    // Utilisateurs
    Task<List<UtilisateurAdminDto>> ObtenirUtilisateursAsync(Guid tenantId);
    Task<ResultatApi> ChangerStatutUtilisateurAsync(Guid utilisateurId, bool actif);
    Task<ResultatApi> ReinitialiserMotDePasseAsync(Guid utilisateurId);
    Task<ResultatApi> SupprimerUtilisateurAsync(Guid utilisateurId);

    // Demandes d'accès
    Task<List<DemandeAccesResponseDto>> ObtenirDemandesAsync();
    Task<ResultatApi> ApprouverDemandeAsync(Guid demandeId);
    Task<ResultatApi> RefuserDemandeAsync(Guid demandeId, string? motif = null, bool envoyerEmail = false);
    Task<ResultatApi> SupprimerTenantAsync(Guid tenantId, string confirmationNom);

    // Relance des inscrits qui ne se sont jamais connectés
    Task<List<ProspectARelancerDto>> ObtenirProspectsARelancerAsync();
    Task<ResultatApi> RelancerProspectAsync(Guid tenantId);

    // Paiements d'abonnement
    Task<List<PaiementAbonnementDto>> ObtenirPaiementsAsync(DateTime? duUtc, DateTime? auUtc, Guid? tenantId = null);
    Task<ResumePaiementsDto?> ObtenirResumePaiementsAsync();
    Task<ResultatApi> AnnulerPaiementAsync(Guid paiementId);

    // Activité des clients
    Task<List<ActiviteClientDto>> ObtenirActiviteClientsAsync();
    Task<ResultatApi> RelancerInactifAsync(Guid tenantId);

    // Tableau de bord SaaS
    Task<TableauDeBordSaasDto?> ObtenirTableauDeBordAsync();

    // Message à tous les clients
    Task<DestinatairesMessageDto?> CompterDestinatairesAsync(string cible);
    Task<(ResultatMessageDto? Resultat, string? Erreur)> EnvoyerMessageClientsAsync(MessageClientsRequest request);

    // Journal des actions
    Task<List<JournalAdminDto>> ObtenirJournalAsync(DateTime? duUtc, DateTime? auUtc, string? recherche);

    // Équipe Finama
    Task<List<MembreEquipeDto>> ObtenirEquipeAsync();
    Task<ResultatApi> AjouterMembreEquipeAsync(CreerMembreEquipeRequest request);
    Task<ResultatApi> ChangerRoleMembreAsync(Guid id, int role);
    Task<ResultatApi> ChangerStatutMembreAsync(Guid id, bool actif);
    Task<ResultatApi> ReinitialiserMembreAsync(Guid id);
}

public class TenantAdminService : ITenantAdminService
{
    private const string Base = "api/superadmin";
    private readonly HttpClient _http;

    public TenantAdminService(HttpClient http) => _http = http;

    public async Task<List<TenantAdminDto>> ObtenirTenantsAsync()
        => await _http.GetFromJsonAsync<List<TenantAdminDto>>($"{Base}/tenants") ?? new();

    public async Task<DashboardStatsDto?> ObtenirStatsAsync()
        => await _http.GetFromJsonAsync<DashboardStatsDto>($"{Base}/stats");

    public async Task<ResultatApi> ChangerStatutTenantAsync(Guid tenantId, bool actif)
        => await LireAsync(await _http.PutAsJsonAsync($"{Base}/tenants/{tenantId}/statut",
            new ChangerStatutTenantRequest { EstActif = actif }), "Statut mis à jour.");

    public async Task<ResultatApi> ActiverAbonnementAsync(Guid tenantId, ActiverAbonnementRequest request)
        => await LireAsync(await _http.PostAsJsonAsync($"{Base}/tenants/{tenantId}/abonnement", request),
            "Abonnement activé.");

    public async Task<ResultatApi> ModifierEcheanceAsync(Guid tenantId, ModifierEcheanceRequest request)
        => await LireAsync(await _http.PutAsJsonAsync($"{Base}/tenants/{tenantId}/echeance", request),
            "Formule et date de fin mises à jour.");

    public async Task<ResultatApi> ModifierAccesAbonnementAsync(Guid tenantId, ModifierAccesAbonnementRequest request)
        => await LireAsync(await _http.PutAsJsonAsync($"{Base}/tenants/{tenantId}/acces-abonnement", request),
            "Essai des fonctions payantes et délai de grâce mis à jour.");

    public async Task<ResultatApi> InitialiserComptabiliteAsync(Guid tenantId)
        => await LireAsync(await _http.PostAsync($"{Base}/tenants/{tenantId}/initialiser-comptabilite", null),
            "Comptabilité initialisée.");

    public async Task<List<UtilisateurAdminDto>> ObtenirUtilisateursAsync(Guid tenantId)
        => await _http.GetFromJsonAsync<List<UtilisateurAdminDto>>($"{Base}/tenants/{tenantId}/utilisateurs") ?? new();

    public async Task<ResultatApi> ChangerStatutUtilisateurAsync(Guid utilisateurId, bool actif)
        => await LireAsync(await _http.PutAsync($"{Base}/utilisateurs/{utilisateurId}/statut?actif={actif.ToString().ToLower()}", null),
            "Statut de l'utilisateur mis à jour.");

    public async Task<ResultatApi> ReinitialiserMotDePasseAsync(Guid utilisateurId)
        => await LireAsync(await _http.PostAsync($"{Base}/utilisateurs/{utilisateurId}/reinitialiser-mot-de-passe", null),
            "Mot de passe réinitialisé.");

    public async Task<ResultatApi> SupprimerUtilisateurAsync(Guid utilisateurId)
        => await LireAsync(await _http.DeleteAsync($"{Base}/utilisateurs/{utilisateurId}"), "Utilisateur supprimé.");

    public async Task<List<DemandeAccesResponseDto>> ObtenirDemandesAsync()
        => await _http.GetFromJsonAsync<List<DemandeAccesResponseDto>>($"{Base}/demandes-acces") ?? new();

    public async Task<ResultatApi> ApprouverDemandeAsync(Guid demandeId)
        => await LireAsync(await _http.PostAsync($"{Base}/demandes-acces/{demandeId}/approuver", null),
            "Demande approuvée.");

    public async Task<ResultatApi> RefuserDemandeAsync(Guid demandeId, string? motif = null, bool envoyerEmail = false)
        => await LireAsync(await _http.PostAsJsonAsync($"{Base}/demandes-acces/{demandeId}/refuser",
            new RefuserDemandeRequest(motif, envoyerEmail)), "Demande refusée.");

    public async Task<ResultatApi> SupprimerTenantAsync(Guid tenantId, string confirmationNom)
    {
        using var requete = new HttpRequestMessage(HttpMethod.Delete, $"{Base}/tenants/{tenantId}")
        {
            Content = JsonContent.Create(new SupprimerTenantRequest(confirmationNom))
        };
        return await LireAsync(await _http.SendAsync(requete), "Entreprise supprimée.");
    }

    public async Task<List<ProspectARelancerDto>> ObtenirProspectsARelancerAsync()
        => await _http.GetFromJsonAsync<List<ProspectARelancerDto>>($"{Base}/prospects-a-relancer") ?? new();

    public async Task<ResultatApi> RelancerProspectAsync(Guid tenantId)
        => await LireAsync(await _http.PostAsync($"{Base}/tenants/{tenantId}/relancer", null), "Relance envoyée.");

    public async Task<List<PaiementAbonnementDto>> ObtenirPaiementsAsync(DateTime? duUtc, DateTime? auUtc, Guid? tenantId = null)
    {
        var filtres = new List<string>();
        if (duUtc.HasValue) filtres.Add($"du={Uri.EscapeDataString(duUtc.Value.ToString("o"))}");
        if (auUtc.HasValue) filtres.Add($"au={Uri.EscapeDataString(auUtc.Value.ToString("o"))}");
        if (tenantId.HasValue) filtres.Add($"tenantId={tenantId.Value}");
        var url = $"{Base}/paiements" + (filtres.Count > 0 ? "?" + string.Join("&", filtres) : "");
        return await _http.GetFromJsonAsync<List<PaiementAbonnementDto>>(url) ?? new();
    }

    public async Task<ResumePaiementsDto?> ObtenirResumePaiementsAsync()
        => await _http.GetFromJsonAsync<ResumePaiementsDto>($"{Base}/paiements/resume");

    public async Task<ResultatApi> AnnulerPaiementAsync(Guid paiementId)
        => await LireAsync(await _http.DeleteAsync($"{Base}/paiements/{paiementId}"), "Paiement annulé.");

    public async Task<List<ActiviteClientDto>> ObtenirActiviteClientsAsync()
        => await _http.GetFromJsonAsync<List<ActiviteClientDto>>($"{Base}/activite-clients") ?? new();

    public async Task<ResultatApi> RelancerInactifAsync(Guid tenantId)
        => await LireAsync(await _http.PostAsync($"{Base}/tenants/{tenantId}/relancer-inactif", null), "Relance envoyée.");

    public async Task<TableauDeBordSaasDto?> ObtenirTableauDeBordAsync()
        => await _http.GetFromJsonAsync<TableauDeBordSaasDto>($"{Base}/tableau-de-bord");

    public async Task<DestinatairesMessageDto?> CompterDestinatairesAsync(string cible)
        => await _http.GetFromJsonAsync<DestinatairesMessageDto>($"{Base}/messages/destinataires?cible={Uri.EscapeDataString(cible)}");

    public async Task<(ResultatMessageDto? Resultat, string? Erreur)> EnvoyerMessageClientsAsync(MessageClientsRequest request)
    {
        var reponse = await _http.PostAsJsonAsync($"{Base}/messages", request);
        if (reponse.IsSuccessStatusCode)
            return (await reponse.Content.ReadFromJsonAsync<ResultatMessageDto>(), null);
        return (null, (await LireAsync(reponse, "")).Message);
    }

    public async Task<List<JournalAdminDto>> ObtenirJournalAsync(DateTime? duUtc, DateTime? auUtc, string? recherche)
    {
        var filtres = new List<string>();
        if (duUtc.HasValue) filtres.Add($"du={Uri.EscapeDataString(duUtc.Value.ToString("o"))}");
        if (auUtc.HasValue) filtres.Add($"au={Uri.EscapeDataString(auUtc.Value.ToString("o"))}");
        if (!string.IsNullOrWhiteSpace(recherche)) filtres.Add($"recherche={Uri.EscapeDataString(recherche.Trim())}");
        var url = $"{Base}/journal" + (filtres.Count > 0 ? "?" + string.Join("&", filtres) : "");
        return await _http.GetFromJsonAsync<List<JournalAdminDto>>(url) ?? new();
    }

    // Lit le message renvoyé par l'API ({ message } ou { Message }) en succès comme en erreur.
    public async Task<List<MembreEquipeDto>> ObtenirEquipeAsync()
        => await _http.GetFromJsonAsync<List<MembreEquipeDto>>($"{Base}/equipe") ?? new();

    public async Task<ResultatApi> AjouterMembreEquipeAsync(CreerMembreEquipeRequest request)
        => await LireAsync(await _http.PostAsJsonAsync($"{Base}/equipe", request), "Compte créé.");

    public async Task<ResultatApi> ChangerRoleMembreAsync(Guid id, int role)
        => await LireAsync(await _http.PutAsJsonAsync($"{Base}/equipe/{id}/role", new { Role = role }), "Rôle modifié.");

    public async Task<ResultatApi> ChangerStatutMembreAsync(Guid id, bool actif)
        => await LireAsync(await _http.PutAsync($"{Base}/equipe/{id}/statut?actif={actif.ToString().ToLower()}", null), "Statut modifié.");

    public async Task<ResultatApi> ReinitialiserMembreAsync(Guid id)
        => await LireAsync(await _http.PostAsync($"{Base}/equipe/{id}/reinitialiser-mot-de-passe", null), "Mot de passe réinitialisé.");

    private static async Task<ResultatApi> LireAsync(HttpResponseMessage reponse, string messageParDefaut)
    {
        string? message = null;
        try { message = (await reponse.Content.ReadFromJsonAsync<MessageDto>())?.Message; }
        catch { /* corps vide (204) ou non JSON */ }

        return reponse.IsSuccessStatusCode
            ? new ResultatApi(true, message ?? messageParDefaut)
            : new ResultatApi(false, message ?? $"L'opération a échoué (code {(int)reponse.StatusCode}).");
    }

    private record MessageDto(string? Message);
}
