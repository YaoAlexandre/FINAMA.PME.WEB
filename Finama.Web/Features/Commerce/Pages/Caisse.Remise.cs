namespace Finama.Web.Features.Commerce.Pages;

/// <summary>
/// Caisse — remises en pourcentage, sur un article ou sur tout le ticket.
/// Jusqu'au seuil « sans validation » (Mon activité &amp; options), la caissière applique la remise seule.
/// Au-delà, même règle que l'annulation : le gérant valide avec son e-mail et son mot de passe,
/// sauf si l'utilisateur a lui-même le droit « Annuler un ticket et accorder des remises ».
/// Le serveur recalcule et contrôle tout (seuil, maximum, validation).
/// </summary>
public partial class Caisse
{
    private decimal _seuilRemise = 5;
    private decimal _remiseMax = 30;
    private bool _reglesRemiseChargees;

    // Validation du gérant pour CE ticket (jeton lié à l'identifiant du ticket, valable 15 min)
    private string? _jetonRemise;
    private string? _gerantRemise;

    // Fenêtre de remise
    private bool _afficherRemise;
    private LignePanierItem? _remiseLigne;          // null = remise sur tout le ticket
    private decimal? _remiseSaisie;
    private bool _remiseEnMontant;                   // false = %, true = FCFA (« on vous enlève 500 F »)
    private string? _remiseEmail;
    private string? _remiseMotDePasse;
    private bool _remiseParGerant;                   // l'utilisateur peut valider lui-même
    private bool _enCoursRemise;

    private static readonly decimal[] RemisesRapides = [5, 10, 15, 20];

    private decimal TotalRemisePanier => _panier.Sum(l => l.MontantRemise);

    /// <summary>La remise saisie demande la validation du gérant (et elle n'a pas encore été donnée).</summary>
    private bool RemiseDemandeGerant => RemiseSaisieEnPourcent > _seuilRemise && !_remiseParGerant && _jetonRemise is null;

    /// <summary>Lignes concernées par la fenêtre de remise.</summary>
    private List<LignePanierItem> LignesRemise => _remiseLigne is null ? _panier : [_remiseLigne];
    private decimal BrutRemise => LignesRemise.Sum(l => l.MontantBrut);

    /// <summary>La remise saisie, ramenée en % (le seuil et le maximum se comparent en %).</summary>
    private decimal RemiseSaisieEnPourcent => _remiseEnMontant
        ? (BrutRemise == 0 ? 0 : Math.Round((_remiseSaisie ?? 0) / BrutRemise * 100m, 2, MidpointRounding.AwayFromZero))
        : (_remiseSaisie ?? 0);

    private void ChoisirModeRemise(bool enMontant)
    {
        if (_remiseEnMontant == enMontant) return;
        _remiseEnMontant = enMontant;
        _remiseSaisie = null;
    }

    private async Task OuvrirRemise(LignePanierItem? ligne)
    {
        if (!_panier.Any()) return;
        await ChargerReglesRemiseAsync();

        var etat = await AuthState.GetAuthenticationStateAsync();
        await Permissions.ChargerAsync();
        _remiseParGerant = etat.User.IsInRole("SuperAdmin") || Permissions.A("caisse.annuler");

        _remiseLigne = ligne;
        var lignes = ligne is null ? _panier : [ligne];
        if (lignes.Any(l => l.RemiseFixe > 0))
        {
            _remiseEnMontant = true;
            _remiseSaisie = lignes.Sum(l => l.RemiseFixe);
        }
        else
        {
            _remiseEnMontant = false;
            var actuelles = lignes.Select(l => l.RemisePourcent).Distinct().ToList();
            _remiseSaisie = actuelles.Count == 1 && actuelles[0] > 0 ? actuelles[0] : null;
        }
        _remiseEmail = null;
        _remiseMotDePasse = null;
        _afficherRemise = true;
    }

    private void FermerRemise()
    {
        _afficherRemise = false;
        _remiseMotDePasse = null;
    }

    private async Task AppliquerRemise()
    {
        var saisie = Math.Round(_remiseSaisie ?? 0, _remiseEnMontant ? 0 : 2);
        if (saisie < 0 || (_remiseEnMontant && saisie > BrutRemise))
        {
            Notif.Avertir(Langue.T("La remise doit être comprise entre 0 et {0:N0} {1}.", BrutRemise, Devise.Court), "Remise");
            return;
        }
        var pct = RemiseSaisieEnPourcent;
        if (pct > _remiseMax)
        {
            Notif.Avertir(_remiseEnMontant
                ? Langue.T("{0:N0} {1} représente {2:0.##} % : le maximum autorisé est {3:0.##} % ({4:N0} {1}).", saisie, Devise.Court, pct, _remiseMax, Math.Floor(BrutRemise * _remiseMax / 100m))
                : Langue.T("La remise doit être comprise entre 0 et {0:0.##} %.", _remiseMax), "Remise");
            return;
        }

        if (pct > _seuilRemise && !_remiseParGerant && _jetonRemise is null)
        {
            if (_horsLigne)
            {
                Notif.Avertir(Langue.T("Hors connexion, la remise est limitée à {0:0.##} % (validation du gérant impossible).", _seuilRemise), "Hors connexion");
                return;
            }
            if (string.IsNullOrWhiteSpace(_remiseEmail) || string.IsNullOrWhiteSpace(_remiseMotDePasse))
            {
                Notif.Avertir(Langue.T("Au-delà de {0:0.##} %, le gérant doit valider : saisissez son e-mail et son mot de passe.", _seuilRemise), "Remise");
                return;
            }

            _enCoursRemise = true;
            try
            {
                // Nouvelle clé de ticket : le jeton du gérant ne vaut que pour ce ticket
                _clientRequestId = Guid.NewGuid();
                var r = await Api.PostAsync<JetonRemiseDto>("api/commerce/pos/remises/autoriser",
                    new { ClientRequestId = _clientRequestId, GerantEmail = _remiseEmail.Trim(), GerantMotDePasse = _remiseMotDePasse },
                    "Remise refusée.");
                if (!r.Succes || string.IsNullOrEmpty(r.Donnees?.Jeton))
                {
                    Notif.Erreur(r.Message, "Remise refusée");
                    _remiseMotDePasse = null;
                    return;
                }
                _jetonRemise = r.Donnees.Jeton;
                _gerantRemise = r.Donnees.Gerant;
            }
            catch
            {
                Notif.Erreur("Serveur injoignable. Réessayez.", "Remise");
                return;
            }
            finally
            {
                _enCoursRemise = false;
            }
        }

        var lignes = LignesRemise;
        if (_remiseEnMontant)
        {
            // Montant réparti sur les articles au prorata de leur montant ; le dernier prend l'arrondi
            var brut = BrutRemise;
            decimal reparti = 0;
            for (var i = 0; i < lignes.Count; i++)
            {
                var part = i == lignes.Count - 1
                    ? saisie - reparti
                    : (brut == 0 ? 0 : Math.Floor(saisie * lignes[i].MontantBrut / brut));
                part = Math.Min(part, lignes[i].MontantBrut);
                lignes[i].RemiseFixe = part;
                lignes[i].RemisePourcent = 0;
                reparti += part;
            }
        }
        else
        {
            foreach (var l in lignes) { l.RemisePourcent = saisie; l.RemiseFixe = 0; }
        }

        _afficherRemise = false;
        _remiseMotDePasse = null;
        if (saisie > 0)
        {
            var valeur = _remiseEnMontant ? $"{saisie:N0} {Devise.Court}" : $"{saisie:0.##} %";
            Notif.Succes(_remiseLigne is null
                ? Langue.T("Remise de {0} appliquée sur le ticket.", valeur)
                : Langue.T("Remise de {0} appliquée sur « {1} ».", valeur, _remiseLigne.Designation), "Remise");
        }
    }

    private void RetirerRemises()
    {
        foreach (var l in _panier) { l.RemisePourcent = 0; l.RemiseFixe = 0; }
        _afficherRemise = false;
    }

    /// <summary>Après une vente ou un panier vidé : plus de remise ni de validation en cours.</summary>
    private void ReinitialiserRemise()
    {
        _jetonRemise = null;
        _gerantRemise = null;
        _afficherRemise = false;
        _remiseMotDePasse = null;
    }

    private async Task ChargerReglesRemiseAsync()
    {
        if (_reglesRemiseChargees || _horsLigne) return;
        try
        {
            if (await ParametresApi.GetParametresAsync() is { } p)
            {
                _seuilRemise = p.SeuilRemiseSansPinPourcent;
                _remiseMax = p.RemiseMaxPourcent;
                _reglesRemiseChargees = true;
            }
        }
        catch { /* valeurs par défaut : le serveur contrôle de toute façon */ }
    }

    private sealed record JetonRemiseDto(string? Jeton, string? Gerant);
}
