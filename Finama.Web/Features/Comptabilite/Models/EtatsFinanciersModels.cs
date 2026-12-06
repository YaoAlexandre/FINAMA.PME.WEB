namespace Finama.Web.Features.Comptabilite.Models;

// ===== États financiers SYSCOHADA (miroir de l'API : api/reporting/etats-financiers) =====

public record ExerciceResumeDto(Guid Id, int Annee, DateTime DateDebut, DateTime DateFin, bool EstCloture);

public record LigneActifDto(string Ref, string Libelle, decimal Brut, decimal AmortDeprec, decimal Net, decimal? NetN1);

public record SectionActifDto(string Titre, List<LigneActifDto> Lignes,
    decimal TotalBrut, decimal TotalAmortDeprec, decimal TotalNet, decimal? TotalNetN1);

public record LignePassifDto(string Ref, string Libelle, decimal Montant, decimal? MontantN1);

public record SectionPassifDto(string Titre, List<LignePassifDto> Lignes, decimal Total, decimal? TotalN1);

/// <summary>Type : « ligne », « solde » ou « titre ».</summary>
public record LigneEtatDto(string Ref, string Libelle, decimal? Montant, decimal? MontantN1, string Type);

/// <summary>Niveau : « ok », « info », « attention » ou « erreur ».</summary>
public record ControleEtatDto(string Niveau, string Libelle, string? Detail);

public record EtatsFinanciersDto(
    ExerciceResumeDto Exercice,
    string? LibelleN1,
    List<SectionActifDto> Actif, decimal TotalActif, decimal? TotalActifN1,
    List<SectionPassifDto> Passif, decimal TotalPassif, decimal? TotalPassifN1,
    List<LigneEtatDto> CompteResultat,
    List<LigneEtatDto> FluxTresorerie,
    List<ControleEtatDto> Controles,
    FicheIdentificationDto? Identification = null,
    List<NoteAnnexeDto>? Notes = null,
    EtatsSmtDto? Smt = null);

public record NoteAnnexeDto(string Numero, string Titre, List<string> Colonnes, List<LigneNoteDto> Lignes, string? Commentaire);

public record LigneNoteDto(string Libelle, List<decimal?> Valeurs, bool EstTotal = false);

public record EtatsSmtDto(List<LigneEtatDto> Bilan, List<LigneEtatDto> Resultat);
