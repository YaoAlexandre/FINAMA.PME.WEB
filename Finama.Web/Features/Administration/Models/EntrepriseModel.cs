namespace Finama.Web.Features.Administration.Models;

public class EntrepriseModel
{
    public Guid Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string SlugUnique { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PaysNom { get; set; } = string.Empty;
    public string DeviseBase { get; set; } = string.Empty;
    public decimal TauxTVA { get; set; }
    public string PlanComptableCode { get; set; } = "OHADA";
    public string? Adresse { get; set; }
    public string? Telephone { get; set; }
    public string? NumeroFiscal { get; set; }
    public string? BanqueNom { get; set; }
    public string? BanqueBIC { get; set; }              // RIB / numéro de compte
    public string? BanqueTitulaire { get; set; }
    public string? BanqueSwift { get; set; }
    public string? MobileMoney { get; set; }            // un numéro par ligne
    public string? DocumentEntete { get; set; }         // factures et devis (abonnés payants)
    public string? DocumentPied { get; set; }
    public string? DocumentCouleur { get; set; }        // #RRGGBB, vide : couleur Finama
    public string DevisPrefixe { get; set; } = "DEV";
    public bool DevisAvecAnnee { get; set; } = true;
    public int DevisChiffres { get; set; } = 4;
    public int DevisProchainNumero { get; set; } = 1;
    public string? DevisExemple { get; set; }

}