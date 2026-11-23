namespace Finama.Web.Features.SuperAdmin.Models;

public class TenantAdminDto
{
    public Guid Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Pays { get; set; } = string.Empty;
    public string Plan { get; set; } = string.Empty;
    public DateTime? AbonnementExpireAt { get; set; }
    public bool EstActif { get; set; }
    public int NbUtilisateurs { get; set; }

    public int? JoursRestants => AbonnementExpireAt.HasValue
        ? (int)Math.Ceiling((AbonnementExpireAt.Value - DateTime.UtcNow).TotalDays)
        : null;
}

public class UtilisateurAdminDto
{
    public Guid Id { get; set; }
    public Guid? TenantId { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string Prenom { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool EstActif { get; set; }
    public DateTime? DerniereConnexionAt { get; set; }
}

// Le nom de la propriété doit être EstActif : c'est ce que l'API attend.
public class ChangerStatutTenantRequest
{
    public bool EstActif { get; set; }
}

public class ActiverAbonnementRequest
{
    public int Plan { get; set; }
    public int DureeJours { get; set; }

    // Paiement reçu (facultatif) : si Montant > 0, l'API l'enregistre et envoie un reçu au client.
    public decimal? Montant { get; set; }
    public int? Mode { get; set; }
    public string? Reference { get; set; }
    public string? Note { get; set; }
}

public record ModePaiementOption(int Valeur, string Libelle);

public static class ModesPaiement
{
    // Aligné sur l'enum ModePaiementAbonnement de l'API.
    public static readonly List<ModePaiementOption> Liste = new()
    {
        new(0, "Mobile Money"),
        new(1, "Espèces"),
        new(2, "Virement"),
        new(3, "Carte"),
        new(9, "Autre")
    };
}

public record PaiementAbonnementDto(
    Guid Id, Guid TenantId, string Entreprise, decimal Montant, string Devise, string Mode,
    string? Reference, string? Note, string Plan, int DureeJours, DateTime DatePaiement,
    DateTime PeriodeDebut, DateTime PeriodeFin, string? EnregistrePar);

public record MontantMensuelDto(int Annee, int Mois, decimal Montant, int NbPaiements);

public record ResumePaiementsDto(
    decimal CeMois, int NbPaiementsCeMois, decimal MoisPrecedent, decimal DouzeDerniersMois,
    int ClientsPayants, int EssaisEnCours, int ExpirentSous30Jours, int Expires,
    List<MontantMensuelDto> ParMois);

public record ResultatApi(bool Succes, string Message);

public record PlanOption(int Valeur, string Libelle);

public static class PlansAbonnement
{
    // À ALIGNER sur les valeurs réelles de l'enum PlanAbonnement côté API.
    public static readonly List<PlanOption> Liste = new()
    {
        new(1, "Starter"),
        new(2, "Pro"),
        new(3, "Business")
    };
}

public class DashboardStatsDto
{
    public int TotalTenants { get; set; }
    public int TenantsActifs { get; set; }
    public int TenantsSuspendus { get; set; }
    public int TotalUtilisateurs { get; set; }
}

public record DemandeAccesResponseDto(
    Guid Id,
    string NomEntreprise,
    string NomContact,
    string PrenomContact,
    string Email,
    string Telephone,
    Guid PaysId,
    string Message,
    int Statut, // 0 = EnAttente, 1 = Approuve, 2 = Rejete
    DateTime DateDemande,
    DateTime? DateTraitement = null,
    string? MotifRefus = null
);

/// <summary>Entreprise inscrite dont aucun utilisateur ne s'est jamais connecté.</summary>
public record ProspectARelancerDto(
    Guid TenantId, string Entreprise, string Contact, string Email, string? Telephone,
    DateTime DateInscription, DateTime? AbonnementExpireAt, int NbRelances, DateTime? DerniereRelance);

/// <summary>Activité d'une entreprise cliente. Statut : Actif, ASurveiller, Inactif, JamaisConnecte.</summary>
public record ActiviteClientDto(
    Guid TenantId, string Entreprise, string Contact, string Email, string? Telephone,
    string Plan, DateTime? AbonnementExpireAt, DateTime DateInscription,
    DateTime? DerniereConnexion, DateTime? DerniereActivite, int? JoursSansActivite,
    int Ventes30j, decimal ChiffreAffaires30j, int Ecritures30j,
    string Statut, int NbRelances, DateTime? DerniereRelance);

// ===== Tableau de bord SaaS =====

public record InscriptionsSemaineDto(DateTime DebutSemaine, int Demandes, int Entreprises);

public record EcheanceDto(Guid TenantId, string Entreprise, string Plan, DateTime AbonnementExpireAt, string Email, string? Telephone);

public record TableauDeBordSaasDto(
    int DemandesEnAttente,
    int Entreprises, int EnEssai, int Payants, int Expires, int Suspendues,
    int EssaisTermines, int EssaisConvertis,
    decimal EncaisseMois, decimal EncaisseMoisPrecedent, decimal RevenuMensuelEstime,
    int Actifs7Jours, int ASurveiller, int Inactifs, int JamaisConnectes,
    List<InscriptionsSemaineDto> InscriptionsParSemaine,
    List<EcheanceDto> Echeances30Jours);

// ===== Journal, suppression d'entreprise, refus motivé, message aux clients =====

public record JournalAdminDto(Guid Id, DateTime DateAction, string? Par, string Action, Guid? TenantId, string? Cible, string? Details);

public record SupprimerTenantRequest(string ConfirmationNom);

public record RefuserDemandeRequest(string? Motif, bool EnvoyerEmail);

/// <summary>Cible : « tous », « essai », « payants » ou « expires ».</summary>
public record MessageClientsRequest(string Sujet, string Message, string Cible, bool TestSeulement);

public record DestinatairesMessageDto(int Entreprises, int Destinataires);

public record ResultatMessageDto(int Envoyes, int Echecs, List<string> EchecsEmails);
