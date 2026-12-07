namespace Finama.Web.Features.Commerce.Models;

// ─── Commandes clients (abonnés payants) ─────────────────────────────────
// Une commande réserve des articles : le stock physique ne bouge pas, mais ce qui est réservé
// n'est plus disponible pour les autres ventes. La vente finale se fait à la caisse.

public enum StatutCommande { EnAttente = 0, Vendue = 1, Annulee = 2 }

public class CommandeLigneDto
{
    public Guid ProduitId { get; set; }
    public string Libelle { get; set; } = "";
    public decimal Quantite { get; set; }
    public decimal PrixUnitaireTTC { get; set; }
}

public class CommandeDto
{
    public Guid Id { get; set; }
    public string Numero { get; set; } = "";
    public Guid MagasinId { get; set; }
    public DateTime DateCommande { get; set; }
    public StatutCommande Statut { get; set; }
    public Guid? ClientId { get; set; }
    public string? ClientNom { get; set; }
    public string? ClientTelephone { get; set; }
    public string? Note { get; set; }
    public Guid? LivreurId { get; set; }
    public string? LivreurNom { get; set; }
    public string? LieuLivraison { get; set; }
    public decimal FraisLivraison { get; set; }
    public decimal TotalEstime { get; set; }
    public Guid? VenteId { get; set; }
    public string? NumeroTicket { get; set; }
    public DateTime? DateCloture { get; set; }
    public string? MotifAnnulation { get; set; }
    public List<CommandeLigneDto> Lignes { get; set; } = new();
    /// <summary>Date de retrait ou de livraison prévue (null = tout de suite).</summary>
    public DateTime? DatePrevue { get; set; }
}

public class CreerCommandeRequest
{
    public Guid MagasinId { get; set; }
    public Guid? ClientId { get; set; }
    public List<CommandeLigneRequest> Lignes { get; set; } = new();
    public string? Note { get; set; }
    public Guid? LivreurId { get; set; }
    public string? LieuLivraison { get; set; }
    public decimal FraisLivraison { get; set; }
    public DateTime? DatePrevue { get; set; }
}

public class CommandeLigneRequest
{
    public Guid ProduitId { get; set; }
    public decimal Quantite { get; set; }
}

/// <summary>Par article : quantité commandée (aujourd'hui ou en retard / plus tard), stock actuel et ce qu'il reste à produire.</summary>
public class BesoinCommandeDto
{
    public Guid ProduitId { get; set; }
    public string Libelle { get; set; } = "";
    public decimal PourAujourdhui { get; set; }
    public decimal PlusTard { get; set; }
    public decimal EnStock { get; set; }
    public decimal AProduire { get; set; }
    public DateTime? ProchaineDate { get; set; }
    public int NbCommandes { get; set; }
}
