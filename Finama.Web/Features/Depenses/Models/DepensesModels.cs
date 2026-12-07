namespace Finama.Web.Features.Depenses.Models;

/// <summary>Statuts du bon de dépense (mêmes valeurs que l'API).</summary>
public static class StatutDepense
{
    public const int AValider = 0, AModifier = 1, APayer = 2, PartiellementPayee = 3, Payee = 4, Refusee = 5, Reportee = 6, Annulee = 7;

    /// <summary>Pastille douce selon le statut.</summary>
    public static string Classe(int s) => s switch
    {
        AValider => "bg-warning-subtle text-warning-emphasis",
        AModifier => "bg-info-subtle text-info-emphasis",
        APayer => "bg-primary-subtle text-primary-emphasis",
        PartiellementPayee => "bg-primary-subtle text-primary-emphasis",
        Payee => "bg-success-subtle text-success-emphasis",
        Refusee => "bg-danger-subtle text-danger-emphasis",
        _ => "bg-secondary-subtle text-secondary-emphasis"
    };
}

public static class ModesPaiementDepense
{
    public static readonly (int Valeur, string Libelle)[] Tous =
        [(0, "Espèces"), (1, "Banque / virement"), (2, "Mobile Money"), (3, "Chèque"), (4, "Autre")];
}

public static class TypesPieceDepense
{
    public static readonly (int Valeur, string Libelle)[] Tous =
        [(0, "Devis"), (1, "Facture"), (2, "Reçu"), (3, "Preuve de paiement"), (4, "Bon de livraison"), (5, "Autre")];
}

public record DepenseResumeDto(
    Guid Id, string Numero, string Objet, string? Categorie, string? Beneficiaire,
    decimal MontantEstime, decimal? MontantAutorise, decimal MontantPaye, decimal Solde,
    DateTime? DateBesoin, int Statut, string StatutLibelle, string DemandeurNom, DateTime DateDemande,
    int NbPieces, bool JustificatifManquant, bool EnRetard, bool Recurrente = false);

public record PaiementDepenseDto(Guid Id, DateTime DatePaiement, decimal Montant, int Mode, string ModeLibelle, string? Reference, string? Note, string SaisiParNom,
    string? Caisse = null, string? Ecriture = null);

public record PieceDepenseDto(Guid Id, int Type, string TypeLibelle, string NomFichier, string TypeMime, int Taille, string AjouteParNom, DateTime Date);

public record EvenementDepenseDto(DateTime Date, string Action, string Par, string? Commentaire);

public record ActionsDepenseDto(bool Modifier, bool Decider, bool Payer, bool Annuler, bool AjouterPiece, bool SupprimerPaiement);

public record DepenseDetailDto(
    DepenseResumeDto Resume, string? Description, Guid DemandeurId,
    string? DecideurNom, DateTime? DateDecision, string? CommentaireDecision,
    List<PaiementDepenseDto> Paiements, List<PieceDepenseDto> Pieces, List<EvenementDepenseDto> Historique,
    ActionsDepenseDto Actions,
    string? AlerteBudget = null, bool Recurrente = false);

public record RegistreDepensesDto(
    List<DepenseResumeDto> Lignes,
    int NbAValider, decimal MontantAValider,
    int NbAPayer, decimal SoldeAPayer,
    decimal PayeCeMois, int NbJustificatifsManquants,
    bool VoitTout, List<string> Categories,
    decimal SeuilValidation, bool PeutRegler,
    List<BudgetCategorieDto>? Budgets = null, bool CaisseDisponible = false, bool LiaisonCompta = false);

public record ParametresDepensesDto(decimal SeuilValidation);

/// <summary>Formulaire de demande (création ou modification).</summary>
public class SaveDepenseRequest
{
    public string Objet { get; set; } = "";
    public string? Categorie { get; set; }
    public string? Beneficiaire { get; set; }
    public string? Description { get; set; }
    public decimal MontantEstime { get; set; }
    public DateTime? DateBesoin { get; set; }
}

public record DecisionDepenseRequest(string Decision, decimal? MontantAutorise, string? Commentaire);

public record PaiementDepenseRequest(DateTime DatePaiement, decimal Montant, int Mode, string? Reference, string? Note, Guid? SessionCaisseId = null);

public record AnnulerDepenseRequest(string? Motif);

/// <summary>Caisse ouverte d'où sortir des espèces pour payer une dépense.</summary>
public record CaisseOuverteDto(Guid SessionId, string Caisse, string Magasin, string Caissier, DateTime Ouverture, decimal EspecesDisponibles);

public record BudgetCategorieDto(string Categorie, decimal? BudgetMensuel, string? CompteCharge, string CompteParDefaut,
    decimal Engage, decimal Paye, decimal EnAttente, decimal? Reste, int? Pourcentage, bool Personnalisee = false);

public record BudgetsDepensesDto(int Annee, int Mois, List<BudgetCategorieDto> Categories, bool PeutRegler, bool LiaisonCompta);

public record SaveCategorieDepenseRequest(string Categorie, decimal? BudgetMensuel, string? CompteCharge, bool Supprimer = false);

public static class FrequencesDepense
{
    public static readonly (int Valeur, string Libelle)[] Toutes =
        [(0, "Chaque mois"), (3, "Chaque semaine"), (1, "Chaque trimestre"), (2, "Chaque année")];
}

public record DepenseRecurrenteDto(Guid Id, string Objet, string? Categorie, string? Beneficiaire, string? Description, decimal Montant,
    int Frequence, string FrequenceLibelle, int Jour, DateTime ProchaineEcheance, DateTime ProchaineCreation, int JoursAvance, bool Active,
    string DemandeurNom, DateTime? DerniereCreation, int NbCreees);

/// <summary>Formulaire d'une dépense récurrente.</summary>
public class SaveDepenseRecurrenteRequest
{
    public string Objet { get; set; } = "";
    public string? Categorie { get; set; }
    public string? Beneficiaire { get; set; }
    public string? Description { get; set; }
    public decimal Montant { get; set; }
    public int Frequence { get; set; }
    public DateTime ProchaineEcheance { get; set; } = DateTime.Today.AddMonths(1);
    public int JoursAvance { get; set; } = 5;
    public bool Active { get; set; } = true;
}
