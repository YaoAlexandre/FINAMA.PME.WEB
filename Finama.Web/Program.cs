using Finama.Web;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Radzen;
using Finama.Web.Ressources;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");

// ─── Langue et culture : français par défaut (montants "1 250 000", dates "15/10/2026"),
//     la langue choisie par l'utilisateur est appliquée plus bas, avant le démarrage ───
Langue.Appliquer(Langue.Francais);
builder.Services.AddLocalization();

var baseUrl = builder.Configuration["FinamaApi:BaseUrl"] ?? "https://localhost:4432/";

// ─── État applicatif ──────────────────────────────────────────────────────────
builder.Services.AddScoped<AppState>();
builder.Services.AddScoped<Finama.Web.Core.DeviseEntreprise>();

// ─── HttpClient unique, authentifié par AuthHeaderHandler (Bearer + X-Device-Id + refresh auto) ───
builder.Services.AddTransient<AuthHeaderHandler>();
builder.Services.AddScoped(sp =>
{
    var handler = sp.GetRequiredService<AuthHeaderHandler>();
    handler.InnerHandler = new HttpClientHandler();
    return new HttpClient(handler) { BaseAddress = new Uri(baseUrl) };
});

// ─── Core : stockage navigateur et client API (erreurs et réseau gérés au même endroit) ───
builder.Services.AddScoped<ILocalStorage, LocalStorage>();
builder.Services.AddScoped<ApiClient>();
builder.Services.AddScoped<IdentifiantAppareil>();

// ─── Services API par module ──────────────────────────────────────────────────
// Authentification & tableau de bord
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ITableauBordService, TableauBordService>();
// Comptabilité
builder.Services.AddScoped<IExercicesService, ExercicesService>();
builder.Services.AddScoped<IEtatsFinanciersService, EtatsFinanciersService>();
builder.Services.AddScoped<IPlanComptableService, PlanComptableService>();
builder.Services.AddScoped<IEcrituresService, EcrituresService>();
builder.Services.AddScoped<IFacturesService, FacturesService>();
builder.Services.AddScoped<ITiersService, TiersService>();
// Administration
builder.Services.AddScoped<IUtilisateursService, UtilisateursService>();
builder.Services.AddScoped<IEntrepriseService, EntrepriseService>();
// Commerce, ventes, support…
builder.Services.AddScoped<DevisApiService>();
// Commerce : une seule « dernière erreur » partagée par les services du module
builder.Services.AddScoped<ErreursCommerce>();
builder.Services.AddScoped<ICatalogueService, CatalogueService>();
builder.Services.AddScoped<IStocksService, StocksService>();
builder.Services.AddScoped<IParametresCommerceService, ParametresCommerceService>();
builder.Services.AddScoped<IMagasinsService, MagasinsService>();
builder.Services.AddScoped<ICaisseService, CaisseService>();
builder.Services.AddScoped<ICommandesService, CommandesService>();
builder.Services.AddScoped<IClientsCommerceService, ClientsCommerceService>();
builder.Services.AddScoped<ExportService>();
builder.Services.AddScoped<ModulesService>();
builder.Services.AddScoped<SupportService>();
builder.Services.AddScoped<VentesApiService>();
builder.Services.AddScoped<Finama.Web.Features.Depenses.Services.DepensesService>();
builder.Services.AddScoped<ITenantAdminService, TenantAdminService>();

// ─── Authentification & autorisations (mêmes noms de policies que l'API) ─────
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<CustomAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<CustomAuthStateProvider>());
builder.Services.AjouterPermissionsFinama();
builder.Services.AddScoped<ImagesArticlesService>();


// ─── Radzen (enregistre déjà NotificationService, DialogService, TooltipService…) ───
builder.Services.AddRadzenComponents();

var host = builder.Build();

// ─── Langue choisie par l'utilisateur (gardée dans le navigateur) : avant RunAsync,
//     pour que Blazor charge les traductions de cette culture ───
var js = host.Services.GetRequiredService<IJSRuntime>();
try { Langue.Appliquer(await js.InvokeAsync<string?>("localStorage.getItem", ClesStockage.Langue)); } catch { /* français */ }
Langue.Initialiser(host.Services.GetRequiredService<IStringLocalizer<Textes>>());

await host.RunAsync();
