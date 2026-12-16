namespace Finama.Web.Features.Commerce.Models;

// Retour d'articles sur un ticket (alignés sur les DTO de l'API).

public sealed record RetourPossible(
    Guid VenteId, string NumeroTicket, DateTime DateVente, bool Annule,
    string? ClientNom, string? LivreurNom, decimal TotalTTC,
    decimal CreditDeductible, bool CaisseOuverte, string? Blocage,
    List<LigneRetourPossible> Lignes, List<RetourVente> Retours);

public sealed record LigneRetourPossible(Guid VenteLigneId, string Libelle, decimal QuantiteVendue, decimal QuantiteRendue, decimal PrixUnitaireNet)
{
    public decimal Reste => QuantiteVendue - QuantiteRendue;
}

public sealed record LigneRetourRequest(Guid VenteLigneId, decimal Quantite);

public sealed record CreerRetourRequest(List<LigneRetourRequest> Lignes, ModePaiementPos Mode, string Motif, string? GerantEmail, string? GerantMotDePasse);

public sealed record RetourVente(Guid Id, string Numero, DateTime DateRetour, string Motif, ModePaiementPos Mode, decimal TotalTTC,
    string SaisiParNom, bool DepuisCaisse, List<RetourVenteLigne> Lignes);

public sealed record RetourVenteLigne(string Libelle, decimal Quantite, decimal MontantTTC);

public sealed record ResultatRetour(RetourVente Retour, string Message);
