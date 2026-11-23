namespace Finama.Web.Features.Authentification.Models;

public class LoginModel
{
    public string Email { get; set; } = string.Empty;
    public string MotDePasse { get; set; } = string.Empty;
}

/// <summary>
/// Demande d'accès publique (POST api/demandesacces/soumettre). Le compte est créé à l'approbation
/// par l'équipe Finama, qui envoie alors les identifiants par e-mail.
/// </summary>
public class DemandeAccesModel
{
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Le nom de l'entreprise est obligatoire.")]
    public string NomEntreprise { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Le prénom est obligatoire.")]
    public string PrenomContact { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Le nom est obligatoire.")]
    public string NomContact { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "L'e-mail est obligatoire.")]
    [System.ComponentModel.DataAnnotations.EmailAddress(ErrorMessage = "Adresse e-mail invalide.")]
    public string Email { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Le téléphone est obligatoire.")]
    public string Telephone { get; set; } = string.Empty;

    public Guid PaysId { get; set; } = Guid.Empty;

    public string? Message { get; set; }
}

public class PaysDto
{
    public Guid Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string CodeISO { get; set; } = string.Empty;
}
