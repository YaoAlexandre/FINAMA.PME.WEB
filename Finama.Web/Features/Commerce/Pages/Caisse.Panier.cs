using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Radzen;
using Finama.Web.Shared;
using Finama.Web.Features.Commerce.Components;

namespace Finama.Web.Features.Commerce.Pages;

/// <summary>Caisse — panier, client et encaissement.</summary>
public partial class Caisse
{
    // ── Panier ──
    private void AjouterAuPanier(ProduitCommerceDto art)
    {
        if (art.GereStock && Disponible(art) <= 0 && !_horsLigne && !_modeCommande)
        {
            Notif.Erreur(art.StockReserve > 0 && art.StockActuel > 0 ? Langue.T("« {0} » : tout le stock est réservé par des commandes.", art.Designation) : Langue.T("« {0} » est en rupture de stock.", art.Designation), "Rupture");
            return;
        }

        var existant = _panier.FirstOrDefault(p => p.ProduitId == art.Id);
        if (existant != null)
        {
            if (existant.Quantite + 1 > PlafondLigne(art))
            {
                Notif.Avertir("Impossible d'ajouter plus que le stock disponible.", "Stock limité");
                return;
            }
            existant.Quantite += 1;
        }
        else
        {
            _panier.Add(new LignePanierItem
            {
                ProduitId = art.Id,
                Designation = art.Designation,
                PrixUnitaire = art.PrixVenteTtc,
                Quantite = 1,
                StockMax = PlafondLigne(art),
                Vrac = art.EstVrac || (art.Unite ?? 0) != 0,   // quantité décimale : poids, litres, mètres, heures
                Unite = UniteSuffixe(art)
            });
        }
    }

    private void ModifierQuantite(LignePanierItem ligne, int delta)
    {
        var q = ligne.Quantite + delta;
        if (q > ligne.StockMax)
        {
            Notif.Avertir("Quantité supérieure au stock disponible.", "Stock limité");
            return;
        }
        ligne.Quantite = q;
        if (ligne.Quantite <= 0) _panier.Remove(ligne);
    }

    private void SaisirQuantite(LignePanierItem ligne, object? valeur)
    {
        if (!decimal.TryParse(valeur?.ToString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var q) || q <= 0)
        {
            _panier.Remove(ligne);
            return;
        }
        if (q > ligne.StockMax)
        {
            Notif.Avertir(Langue.T("Maximum disponible : {0:0.###}", ligne.StockMax), "Stock limité");
            q = ligne.StockMax;
        }
        ligne.Quantite = q;
    }

    private void SupprimerLigne(LignePanierItem ligne) => _panier.Remove(ligne);

    private async Task DemanderViderPanier()
    {
        if (!_panier.Any()) return;

        if (!await _confirm.DemanderAsync(
                Langue.T("Les {0} ligne(s) du ticket seront retirées. Le client sélectionné sera aussi retiré.", _panier.Count),
                "Vider le ticket en cours ?", "Vider le ticket", type: ConfirmationType.Danger)) return;

        ViderPanier();
    }

    private void ViderPanier()
    {
        _panier.Clear();
        _client = null;
        _livreurChoisiCommeClient = null;
        ReinitialiserLivraison();
        ReinitialiserRemise();
        _commande = null;
    }

    // ── Client ──
    private async Task RechercherClients(KeyboardEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_rechercheClient) || _rechercheClient.Trim().Length < 2)
        {
            _afficherResultatsClient = false;
            return;
        }
        _resultatsClients = (await ClientsApi.RechercherClientsAsync(_rechercheClient.Trim())).Where(c => c.EstActif).ToList();
        _afficherResultatsClient = true;
    }

    private void ChoisirClient(ClientCommerceDto c)
    {
        _afficherResultatsClient = false;
        _rechercheClient = "";
        // Un livreur choisi comme client : on demande d'abord s'il livre ou s'il achète pour lui
        if (c.EstLivreur && !_horsLigne) { _livreurChoisiCommeClient = c; return; }
        _livreurChoisiCommeClient = null;
        _client = c;
    }

    private void RetirerClient()
    {
        _client = null;
        _paiements.RemoveAll(p => (p.Mode == ModePaiementPos.Credit && Livreur is null) || p.Mode == ModePaiementPos.Points);
    }

    // ── Paiement ──
    private void OuvrirPaiement()
    {
        if (!_panier.Any()) return;
        // Une nouvelle vente = une nouvelle clé d'idempotence ; une remise validée par le gérant garde la sienne (jeton lié au ticket)
        if (_jetonRemise is null) _clientRequestId = Guid.NewGuid();
        _paiements.Clear();
        _noteOuverte = false;
        _afficherPaiement = true;
    }

    private void FermerPaiement() => _afficherPaiement = false;

    private bool _noteOuverte;
    private bool AModePaiement(ModePaiementPos mode) => _paiements.Any(p => p.Mode == mode);

    private void AjouterPaiement(ModePaiementPos mode)
    {
        _paiements.Add(new PaiementSaisi { Mode = mode, Montant = Reste > 0 ? Reste : 0 });
    }

    private async Task ValiderVente()
    {
        if (_session == null || !PaiementValide) return;

        var livreur = Livreur;
        if (_livraison && livreur is null)
        {
            Notif.Avertir("Choisissez le livreur, ou décochez « Livraison ».", "Livraison");
            return;
        }
        var auLivreur = _paiements.Where(p => p.Mode == ModePaiementPos.Credit).Sum(p => p.Montant);
        if (livreur is not null && auLivreur > DisponibleLivreur(livreur))
        {
            Notif.Avertir(Langue.T("{0} peut encore prendre {1:N0} {2} (plafond). Encaissez d'abord ce qu'il doit, ou augmentez son plafond.", livreur.Nom, DisponibleLivreur(livreur), Devise.Symbole), "Plafond du livreur");
            return;
        }

        _enCoursEncaissement = true;
        try
        {
            var paiementsRetenus = _paiements.Where(p => p.Montant > 0).ToList();

            var requete = new CreerVentePosRequest
            {
                ClientRequestId = _clientRequestId,   // identique en cas de renvoi : jamais de doublon
                SessionCaisseId = _session.Id,
                ClientId = _client?.Id,
                Lignes = _panier.Select(l => new LigneVentePosDto
                {
                    ProduitId = l.ProduitId,
                    Quantite = l.Quantite,
                    RemisePourcent = l.RemiseFixe == 0 && l.RemisePourcent > 0 ? l.RemisePourcent : null,
                    RemiseMontant = l.RemiseFixe > 0 ? l.RemiseFixe : null
                }).ToList(),
                JetonRemise = _jetonRemise,
                CommandeId = _commande?.Id,
                Paiements = paiementsRetenus.Select(p => new PaiementPosDto
                {
                    Mode = p.Mode,
                    Montant = p.Montant,
                    Reference = string.IsNullOrWhiteSpace(p.Reference) ? null : p.Reference
                }).ToList(),
                Note = Modules.Actuels.AbonnementPayant && !string.IsNullOrWhiteSpace(_noteVente) ? _noteVente.Trim() : null,
                LivreurId = livreur?.Id,
                LieuLivraison = livreur is null || string.IsNullOrWhiteSpace(_lieuLivraison) ? null : _lieuLivraison.Trim(),
                FraisLivraison = livreur is null ? 0 : Math.Max(0, _fraisLivraison ?? 0)
            };

            TicketPosDto? ticket = null;
            var horsLigne = _horsLigne;
            if (!horsLigne)
            {
                ticket = await CaisseApi.EncaisserVenteAsync(requete);
                if (ticket == null && EstErreurReseau())
                    horsLigne = _horsLigne = true;   // réseau perdu pendant l'encaissement : on garde la vente sur l'appareil
                else if (ticket == null)
                {
                    Notif.Erreur(ErreurCommerce.Derniere ?? Langue.T("Une erreur est survenue."), "Échec de l'encaissement");
                    return;
                }
            }

            if (horsLigne)
            {
                if (_commande is not null)
                {
                    Notif.Avertir(Langue.T("Hors connexion, la commande {0} ne peut pas être vendue (ses articles restent réservés). Réessayez une fois la connexion revenue.", _commande.Numero), "Hors connexion");
                    return;
                }
                if (livreur is not null)
                {
                    Notif.Avertir("Hors connexion, une vente ne peut pas être confiée à un livreur. Réessayez une fois la connexion revenue.", "Hors connexion");
                    return;
                }
                if (_panier.Any(l => l.RemiseEquivalentePourcent > _seuilRemise))
                {
                    Notif.Avertir(Langue.T("Hors connexion, la remise est limitée à {0:0.##} % (validation du gérant impossible). Réduisez la remise ou attendez le retour du réseau.", _seuilRemise), "Hors connexion");
                    return;
                }
                if (paiementsRetenus.Any(p => p.Mode is ModePaiementPos.Credit or ModePaiementPos.Points))
                {
                    Notif.Avertir("Hors connexion, le crédit client et les points ne sont pas utilisables. Choisissez un autre paiement.", "Hors connexion");
                    return;
                }
                ticket = await MettreEnFileAsync(requete, paiementsRetenus);
                if (ticket is null) return;
            }

            // Photo de la vente AVANT de vider le panier : sert au ticket et à la réimpression
            _dernierRecu = new RecuCaisse
            {
                Ticket = ticket!,
                EstHorsLigne = horsLigne,
                Entreprise = _entrepriseNom,
                Logo = _logo,
                Magasin = _magasinNom,
                MagasinAdresse = _magasinAdresse,
                MagasinTelephone = _magasinTelephone,
                Caisse = _caisseLibelle,
                ClientNom = _client?.Nom,
                ClientTelephone = _client?.Telephone,
                Lignes = _panier.Select(l => new LigneRecu(l.Designation, l.Quantite, l.PrixUnitaire, l.Total, l.Unite, l.RemiseFixe > 0 ? 0 : l.RemisePourcent, l.RemiseFixe)).ToList(),
                Paiements = paiementsRetenus.Select(p => new PaiementRecu(LibellePaiement(p.Mode), p.Montant, p.Reference)).ToList(),
                ClientDetails = DetailsClient(_client),
                Note = requete.Note,
                Livreur = livreur?.Nom,
                LieuLivraison = requete.LieuLivraison,
                FraisLivraison = requete.FraisLivraison,
                Reglages = _reglagesRecu
            };

            _panier.Clear();
            ReinitialiserRemise();
            _paiements.Clear();
            _commande = null;
            _client = null;
            _noteVente = null;
            ReinitialiserLivraison();
            _afficherPaiement = false;
            if (!horsLigne)
                _ = PrechargerRecuPdfAsync(ticket!.Id);   // prêt avant le clic : le partage reste instantané sur mobile

            if (_impressionAuto)
                await ImprimerAsync(_dernierRecu, reimpression: false);

            await ChargerArticles();
            await FocusScannerAsync();
        }
        finally
        {
            _enCoursEncaissement = false;
        }
    }

}
