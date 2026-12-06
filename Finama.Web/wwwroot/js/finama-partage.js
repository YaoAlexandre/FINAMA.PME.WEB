// Partage d'un PDF par le menu natif du téléphone (WhatsApp, e-mail, Bluetooth…).
// Renvoie "partage", "annule" ou "non-supporte" (ordinateur ou navigateur sans partage de fichiers).
export async function partagerPdf(base64, nomFichier, texte) {
    try {
        const octets = Uint8Array.from(atob(base64), c => c.charCodeAt(0));
        const fichier = new File([octets], nomFichier, { type: 'application/pdf' });
        if (!navigator.canShare || !navigator.canShare({ files: [fichier] })) return 'non-supporte';
        await navigator.share({ files: [fichier], text: texte, title: nomFichier });
        return 'partage';
    } catch (e) {
        return e && e.name === 'AbortError' ? 'annule' : 'non-supporte';
    }
}

export function ouvrir(url) {
    window.open(url, '_blank', 'noopener');
}

function blobPdf(base64) {
    const octets = Uint8Array.from(atob(base64), c => c.charCodeAt(0));
    return URL.createObjectURL(new Blob([octets], { type: 'application/pdf' }));
}

// Enregistre le PDF sur l'appareil (dossier Téléchargements).
export function telechargerPdf(base64, nomFichier) {
    const url = blobPdf(base64);
    const a = document.createElement('a');
    a.href = url;
    a.download = nomFichier;
    document.body.appendChild(a);
    a.click();
    a.remove();
    setTimeout(() => URL.revokeObjectURL(url), 60000);
}

// Imprime le PDF sans quitter la page : il est chargé dans un cadre invisible, puis la boîte d'impression s'ouvre.
// Si le navigateur refuse d'imprimer le cadre, le PDF est ouvert dans un nouvel onglet.
export function imprimerPdf(base64) {
    const url = blobPdf(base64);
    const cadre = document.createElement('iframe');
    cadre.style.cssText = 'position:fixed;right:0;bottom:0;width:0;height:0;border:0;visibility:hidden';
    cadre.src = url;
    cadre.onload = () => {
        try { cadre.contentWindow.focus(); cadre.contentWindow.print(); }
        catch { window.open(url, '_blank', 'noopener'); }
        setTimeout(() => { cadre.remove(); URL.revokeObjectURL(url); }, 60000);
    };
    document.body.appendChild(cadre);
    return true;
}
