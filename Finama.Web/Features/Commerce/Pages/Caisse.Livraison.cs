namespace Finama.Web.Features.Commerce.Pages;

// Livraison : la vente reste au nom du client, un livreur l'emporte. Ce qui est « payé au livreur »
// (mode Crédit côté serveur) s'ajoute à la dette du livreur, qu'il régularise ensuite (fiche Clients → Encaisser).
public partial class Caisse
{
    private bool _livraison;
    private List<ClientCommerceDto>? _livreurs;
    private Guid _livreurId;
    private string? _lieuLivraison;
    private decimal? _fraisLivraison;

    private ClientCommerceDto? Livreur => _livraison ? _livreurs?.FirstOrDefault(l => l.Id == _livreurId) : null;
    /// <summary>Plafond facultatif : 0 = pas de limite.</summary>
    private static bool APlafond(ClientCommerceDto l) => l.PlafondLivreur > 0;
    private decimal DisponibleLivreur(ClientCommerceDto l) => APlafond(l) ? Math.Max(0, l.PlafondLivreur - l.SoldeLivreur) : decimal.MaxValue;

    private async Task BasculerLivraison(bool active)
    {
        _livraison = active;
        if (active && _livreurs is null)
            _livreurs = (await ClientsApi.RechercherClientsAsync(null, livreurs: true)).Where(l => l.EstActif).OrderBy(l => l.Nom).ToList();
        if (active && _livreurId == Guid.Empty && _livreurs is { Count: 1 })
            _livreurId = _livreurs[0].Id;
        if (!active)
            ChoisirLivreur(Guid.Empty);
    }

    private void ChoisirLivreur(Guid id)
    {
        _livreurId = id;
        // Sans livreur ni client, le paiement « au livreur » n'a plus de sens
        if (Livreur is null && _client is null)
            _paiements.RemoveAll(p => p.Mode == ModePaiementPos.Credit);
    }

    /// <summary>Le livreur encaisse tout ce qui reste à payer.</summary>
    private void PayerAuLivreur()
    {
        _paiements.RemoveAll(p => p.Mode == ModePaiementPos.Credit);
        AjouterPaiement(ModePaiementPos.Credit);
    }

    private string LibellePaiement(ModePaiementPos mode)
        => mode == ModePaiementPos.Credit && Livreur is not null ? Langue.T("Payé au livreur") : LibelleMode(mode);

    private void ReinitialiserLivraison()
    {
        _livraison = false;
        _livreurId = Guid.Empty;
        _lieuLivraison = null;
        _fraisLivraison = null;
        _livreurs = null;   // rechargé à la prochaine livraison : soldes à jour
    }
}

// Livraison visible dans le panneau du ticket, et garde-fou « ce client est un livreur ».
public partial class Caisse
{
    /// <summary>Fiche livreur choisie dans la recherche client : on demande s'il livre ou s'il achète pour lui.</summary>
    private ClientCommerceDto? _livreurChoisiCommeClient;

    /// <summary>Active la livraison depuis le panneau du ticket et ouvre le paiement pour choisir le livreur.</summary>
    private async Task LivrerDepuisTicket()
    {
        await BasculerLivraison(true);
        if (_panier.Any()) OuvrirPaiement();
    }

    /// <summary>« Oui, il livre » : il devient le livreur de la vente, pas le client.</summary>
    private async Task UtiliserCommeLivreur()
    {
        if (_livreurChoisiCommeClient is not { } l) return;
        _livreurChoisiCommeClient = null;
        await BasculerLivraison(true);
        if (_livreurs?.Any(x => x.Id == l.Id) == true) ChoisirLivreur(l.Id);
    }

    /// <summary>« Non, il achète pour lui » : vente normale à son nom.</summary>
    private void GarderCommeClient()
    {
        if (_livreurChoisiCommeClient is not { } l) return;
        _livreurChoisiCommeClient = null;
        _client = l;
    }
}
