// Application installable + mise à jour + état du réseau.
let invite = null;
let dotnet = null;

window.addEventListener('beforeinstallprompt', e => {
    e.preventDefault();
    invite = e;
    if (dotnet) dotnet.invokeMethodAsync('MettreAJour');
});
window.addEventListener('appinstalled', () => {
    invite = null;
    if (dotnet) dotnet.invokeMethodAsync('MettreAJour');
});

export function enregistrer(ref) {
    dotnet = ref;
    window.addEventListener('online', () => dotnet.invokeMethodAsync('ReseauChange', true));
    window.addEventListener('offline', () => dotnet.invokeMethodAsync('ReseauChange', false));

    if (!('serviceWorker' in navigator)) return;

    // Rechargement automatique quand la nouvelle version prend la main (jamais à la toute première visite)
    const avaitVersion = !!navigator.serviceWorker.controller;
    let recharge = false;
    navigator.serviceWorker.addEventListener('controllerchange', () => {
        if (!avaitVersion || recharge) return;
        recharge = true;
        location.reload();
    });

    const ouvertLe = Date.now();
    // Nouvelle version prête : à l'ouverture de l'application (premières 30 s) ou sur la page de connexion,
    // rien n'est en cours → on l'installe tout de suite (rechargement automatique, sans clic).
    // Plus tard (vente en cours en caisse, saisie…) → bandeau « Nouvelle version disponible », l'utilisateur choisit le moment.
    const surPageLibre = () => /^\/(connexion|inscription|mot-de-passe)/i.test(location.pathname);

    navigator.serviceWorker.register('service-worker.js', { updateViaCache: 'none' }).then(reg => {
        const signaler = () => {
            if (!reg.waiting || !navigator.serviceWorker.controller) return;
            if (Date.now() - ouvertLe < 30000 || surPageLibre()) reg.waiting.postMessage('FINAMA_MAJ');
            else dotnet.invokeMethodAsync('MiseAJourDisponible');
        };
        signaler();
        reg.addEventListener('updatefound', () => {
            const nouveau = reg.installing;
            if (nouveau) nouveau.addEventListener('statechange', () => { if (nouveau.state === 'installed') signaler(); });
        });
        // Cherche une nouvelle version dès l'ouverture, au retour sur l'onglet, puis régulièrement
        // (application laissée ouverte toute la journée en caisse)
        reg.update().catch(() => { });
        document.addEventListener('visibilitychange', () => { if (document.visibilityState === 'visible') reg.update().catch(() => { }); });
        setInterval(() => reg.update().catch(() => { }), 15 * 60 * 1000);
    }).catch(() => { });
}

export async function appliquerMiseAJour() {
    const reg = await navigator.serviceWorker?.getRegistration();
    if (reg?.waiting) reg.waiting.postMessage('FINAMA_MAJ');
    else location.reload();
}

export function etat() {
    const installee = window.matchMedia('(display-mode: standalone)').matches || window.navigator.standalone === true;
    const ios = /iphone|ipad|ipod/i.test(navigator.userAgent);
    return { installee, ios, installable: invite !== null, enLigne: navigator.onLine };
}

export async function installer() {
    if (!invite) return false;
    invite.prompt();
    const choix = await invite.userChoice;
    invite = null;
    return choix && choix.outcome === 'accepted';
}
