using Microsoft.AspNetCore.Components;

namespace Finama.Web.Features.Commerce.Pages;

// Commandes (abonnés payants) : le panier peut être enregistré comme commande au lieu d'être encaissé.
// Les articles sont alors réservés : le stock ne bouge pas, mais ils ne sont plus disponibles pour les autres ventes.
// La commande revient ensuite à la caisse (page Commandes → « Vendre à la caisse ») pour la vente finale et le reçu.
public partial class Caisse
{
    [Inject] private ICommandesService CommandesApi { get; set; } = default!;

    /// <summary>Commande à vendre, passée par la page Commandes (/commerce/caisse?commande=…).</summary>
    [SupplyParameterFromQuery(Name = "commande")] public Guid? CommandeAOuvrir { get; set; }

    /// <summary>Commande en cours de vente : ses articles lui sont déjà réservés.</summary>
    private CommandeDto? _commande;
    private bool _enregistrementCommande;

    /// <summary>Quantité qu'on peut mettre au ticket : stock − réservé, plus ce que la commande en cours s'était réservé.</summary>
    private decimal Disponible(ProduitCommerceDto art)
        => art.StockDisponible + (_commande?.Lignes.Where(l => l.ProduitId == art.Id).Sum(l => l.Quantite) ?? 0);

    /// <summary>
    /// Prise de commande : le ticket n'est pas limité par le stock (on commande aussi ce qui reste à produire),
    /// et il s'enregistre comme commande au lieu d'être encaissé. Une date « pour le » peut être choisie.
    /// </summary>
    private bool _modeCommande;
    private DateTime? _datePrevue;

    /// <summary>Plafond d'une ligne du ticket : aucun en prise de commande, sinon le disponible.</summary>
    private decimal PlafondLigne(ProduitCommerceDto art)
        => !art.GereStock || _horsLigne || _modeCommande ? 1_000_000m : Disponible(art);

    private void BasculerModeCommande(bool actif)
    {
        if (actif && !Modules.Actuels.AbonnementPayant)
        {
            Notif.Avertir("Les commandes sont disponibles avec un abonnement payant.", "Abonnement");
            return;
        }
        _modeCommande = actif;
        if (actif) { _datePrevue ??= DateTime.Today.AddDays(1); }
        else _datePrevue = null;

        // Retour à la vente : le ticket reprend les limites du stock
        foreach (var ligne in _panier.ToList())
        {
            var art = _articles.FirstOrDefault(a => a.Id == ligne.ProduitId);
            ligne.StockMax = art is null ? 1_000_000m : PlafondLigne(art);
            if (ligne.Quantite > ligne.StockMax)
            {
                if (ligne.StockMax <= 0) _panier.Remove(ligne);
                else ligne.Quantite = ligne.StockMax;
                Notif.Avertir(Langue.T("« {0} » ramené au stock disponible.", ligne.Designation), "Stock limité");
            }
        }
    }

    private async Task EnregistrerCommande()
    {
        if (!_panier.Any() || _magasinId is null) return;
        if (!Modules.Actuels.AbonnementPayant)
        {
            Notif.Avertir("Les commandes (réserver des articles avant la vente) sont disponibles avec un abonnement payant.", "Abonnement");
            return;
        }
        if (_horsLigne)
        {
            Notif.Avertir("Une commande ne peut pas être enregistrée hors connexion.", "Hors connexion");
            return;
        }
        if (_commande is not null)
        {
            Notif.Avertir(Langue.T("Ce ticket est déjà la commande {0} : encaissez-la ou videz le ticket.", _commande.Numero), "Commande");
            return;
        }
        if (_client is null && !await _confirm.DemanderAsync(
                "Aucun client n'est choisi : vous ne saurez pas pour qui sont ces articles. Enregistrer quand même ?",
                "Commande sans client", "Enregistrer")) return;

        var livreur = Livreur;
        _enregistrementCommande = true;
        try
        {
            var commande = await CommandesApi.CreerAsync(new CreerCommandeRequest
            {
                MagasinId = _magasinId.Value,
                ClientId = _client?.Id,
                Lignes = _panier.Select(l => new CommandeLigneRequest { ProduitId = l.ProduitId, Quantite = l.Quantite }).ToList(),
                Note = string.IsNullOrWhiteSpace(_noteVente) ? null : _noteVente.Trim(),
                LivreurId = livreur?.Id,
                LieuLivraison = livreur is null || string.IsNullOrWhiteSpace(_lieuLivraison) ? null : _lieuLivraison.Trim(),
                FraisLivraison = livreur is null ? 0 : Math.Max(0, _fraisLivraison ?? 0),
                DatePrevue = _modeCommande ? _datePrevue?.Date : null
            });
            if (commande is null)
            {
                Notif.Erreur(ErreurCommerce.Derniere ?? Langue.T("Une erreur est survenue."), "Commande non enregistrée");
                return;
            }
            Notif.Succes((commande.ClientNom is { } n ? Langue.T("Commande {0} enregistrée pour {1}", commande.Numero, n) : Langue.T("Commande {0} enregistrée", commande.Numero))
                + (commande.DatePrevue is { } dp ? Langue.T(" pour le {0:dd/MM}.", dp) : Langue.T(" : les articles sont réservés.")), "Commande");
            ViderPanier();
            _noteVente = null;
            _modeCommande = false;
            _datePrevue = null;
            await ChargerArticles();
        }
        finally { _enregistrementCommande = false; }
    }

    /// <summary>Remplit le ticket avec une commande en attente (client, articles, livraison).</summary>
    private async Task OuvrirCommandeAsync(Guid id)
    {
        CommandeAOuvrir = null;
        Nav.NavigateTo("/commerce/caisse", replace: true);   // un rafraîchissement ne recharge pas la commande
        if (_horsLigne) { Notif.Avertir("Une commande se vend en ligne uniquement.", "Hors connexion"); return; }

        var commande = await CommandesApi.ObtenirAsync(id);
        if (commande is null) { Notif.Erreur(ErreurCommerce.Derniere ?? Langue.T("Commande introuvable."), "Commande"); return; }
        if (commande.Statut != StatutCommande.EnAttente)
        {
            Notif.Avertir(commande.Statut == StatutCommande.Vendue ? Langue.T("La commande {0} est déjà vendue.", commande.Numero) : Langue.T("La commande {0} est annulée.", commande.Numero), "Commande");
            return;
        }
        if (commande.MagasinId != _magasinId)
        {
            Notif.Avertir(Langue.T("La commande {0} appartient à un autre point de vente.", commande.Numero), "Commande");
            return;
        }

        ViderPanier();
        _modeCommande = false;
        _datePrevue = null;
        _commande = commande;
        foreach (var l in commande.Lignes)
        {
            var art = _articles.FirstOrDefault(a => a.Id == l.ProduitId);
            if (art is null) { Notif.Avertir(Langue.T("« {0} » n'est plus en vente : retiré du ticket.", l.Libelle), "Commande"); continue; }
            _panier.Add(new LignePanierItem
            {
                ProduitId = art.Id,
                Designation = art.Designation,
                PrixUnitaire = art.PrixVenteTtc,
                Quantite = l.Quantite,
                StockMax = art.GereStock ? Disponible(art) : 1_000_000m,
                Vrac = art.EstVrac || (art.Unite ?? 0) != 0,
                Unite = UniteSuffixe(art)
            });
        }

        if (commande.ClientId is { } clientId && await ClientsApi.GetClientAsync(clientId) is { } fiche)
            _client = fiche.Client;
        _noteVente = commande.Note;
        if (commande.LivreurId is { } livreurId)
        {
            await BasculerLivraison(true);
            if (_livreurs?.Any(x => x.Id == livreurId) == true) ChoisirLivreur(livreurId);
            _lieuLivraison = commande.LieuLivraison;
            _fraisLivraison = commande.FraisLivraison > 0 ? commande.FraisLivraison : null;
        }
    }

    /// <summary>Le ticket redevient une vente normale ; la commande reste en attente (articles toujours réservés).</summary>
    private void LacherCommande() => _commande = null;
}
