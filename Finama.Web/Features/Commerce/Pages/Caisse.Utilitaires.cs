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

/// <summary>Caisse — utilitaires d'affichage et types internes (panier, reçu).</summary>
public partial class Caisse
{
    // ── Utilitaires ──
    private (string Classe, string Libelle) EtatStock(ProduitCommerceDto a)
    {
        // Ce qui est réservé par des commandes n'est plus vendable : on affiche le disponible (la réserve s'affiche à part)
        var dispo = Disponible(a);
        var q = dispo.ToString("0.###");
        if (dispo <= 0) return ("stock-rupture", a.StockReserve > 0 && a.StockActuel > 0 ? Langue.T("Tout réservé") : Langue.T("Rupture"));
        if (a.StockAlerte > 0 && dispo <= a.StockAlerte) return ("stock-bas", Langue.T("Stock bas : {0}", q));
        return ("stock-ok", Langue.T("Stock : {0}", q));
    }

    private static string UniteSuffixe(ProduitCommerceDto a) => (a.Unite ?? 0) switch
    {
        1 => "/kg",
        2 => "/g",
        3 => "/L",
        4 => "/m",
        5 => "/h",
        _ => ""
    };

    private static string LibelleMode(ModePaiementPos m) => m switch
    {
        ModePaiementPos.Especes => Langue.T("Espèces"),
        ModePaiementPos.Carte => Langue.T("Carte"),
        ModePaiementPos.MobileMoney => Langue.T("Mobile Money"),
        ModePaiementPos.Credit => Langue.T("Crédit client"),
        ModePaiementPos.Points => Langue.T("Points"),
        _ => m.ToString()
    };

    public class PaiementSaisi
    {
        public ModePaiementPos Mode { get; set; }
        public decimal Montant { get; set; }
        public string? Reference { get; set; }
    }

    public class LignePanierItem
    {
        public Guid ProduitId { get; set; }
        public string Designation { get; set; } = "";
        public decimal PrixUnitaire { get; set; }
        public decimal Quantite { get; set; }
        public decimal StockMax { get; set; }
        public bool Vrac { get; set; }
        public string Unite { get; set; } = "";
        /// <summary>Remise en % accordée sur cet article (0 = aucune).</summary>
        public decimal RemisePourcent { get; set; }
        /// <summary>Remise en FCFA sur cette ligne (« on vous enlève 500 F »), à la place du pourcentage.</summary>
        public decimal RemiseFixe { get; set; }
        public decimal MontantBrut => Math.Round(PrixUnitaire * Quantite, 2, MidpointRounding.AwayFromZero);
        // Même calcul que le serveur : montant brut − remise fixe, ou prix remisé × quantité, arrondi à 2 décimales
        public decimal Total => RemiseFixe > 0
            ? Math.Max(0, MontantBrut - RemiseFixe)
            : Math.Round(PrixUnitaire * (1 - RemisePourcent / 100m) * Quantite, 2, MidpointRounding.AwayFromZero);
        public decimal MontantRemise => MontantBrut - Total;
        public bool ARemise => RemisePourcent > 0 || RemiseFixe > 0;
        /// <summary>Remise exprimée en % (seuil et maximum se comparent en %, comme sur le serveur).</summary>
        public decimal RemiseEquivalentePourcent => RemiseFixe > 0
            ? (MontantBrut == 0 ? 0 : Math.Round(RemiseFixe / MontantBrut * 100m, 2, MidpointRounding.AwayFromZero))
            : RemisePourcent;
        public string LibelleRemise(string devise) => RemiseFixe > 0 ? $"-{RemiseFixe:N0} {devise}" : $"-{RemisePourcent:0.##} %";
    }

}
