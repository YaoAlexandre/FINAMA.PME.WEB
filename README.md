# Finama – Interface web

Interface de Finama, le logiciel de gestion en ligne pour les PME d'Afrique de l'Ouest : comptabilité SYSCOHADA, facturation, caisse et stock, dépenses.

C'est une application **Blazor WebAssembly** installable sur téléphone et ordinateur (PWA). Elle ne contient aucune logique d'accès aux données : tout passe par l'API, qui est dans un dépôt séparé, **FINAMA.PME.API**. Les deux projets se développent et se déploient ensemble.

| | |
|---|---|
| Langage | C# / .NET 9, Razor |
| Interface | Blazor WebAssembly, Bootstrap, Radzen.Blazor |
| Langues | Français (par défaut) et anglais |
| Hors ligne | Service worker et cache (PWA), ventes en caisse hors ligne |
| Production | `https://finamaweb.com` |

---

## 1. Organisation du code

```
Finama.Web/
├── Program.cs           Démarrage : services, HttpClient vers l'API, langue
├── Core/                Services communs : ApiClient, état de l'application, stockage local, sécurité, exports
├── Features/            Un dossier par module, chacun avec Pages/, Components/, Models/, Services/
│   ├── Authentification    Connexion, mot de passe oublié, choix de la structure
│   ├── TableauBord         Écran des modules et vue d'ensemble
│   ├── Comptabilite        Écritures, factures, tiers, balance, grand livre, états financiers, TVA…
│   ├── Commerce            Caisse (POS), articles, stock, magasins
│   ├── Depenses            Dépenses et budgets
│   ├── Administration      Utilisateurs, droits, abonnement, structures
│   └── SuperAdmin          Outils de l'équipe Finama
├── Layout/              Menu latéral, en-tête, choix de la langue, thème clair/sombre
├── Shared/              Composants réutilisables (pagination, champs montant/téléphone, confirmations…)
├── Ressources/          Traductions anglaises (Textes.en.resx)
└── wwwroot/             index.html, CSS, scripts JS (finama-*.js), service worker, manifeste PWA
```

Points à connaître avant de toucher au code :

- **Appels à l'API** : passez par les services du module (`Features/<Module>/Services`), qui utilisent le `HttpClient` configuré dans `Program.cs` ou `Core/Http/ApiClient.cs`. Évitez les appels directs depuis une page.
- **Traductions** : chaque texte visible s'écrit `@T["Texte en français"]`. Le français sert de clé, et la traduction anglaise s'ajoute dans `Ressources/Textes.en.resx`. Une clé absente s'affiche en français.
- **Droits** : le menu et les boutons s'adaptent aux permissions de l'utilisateur, mais c'est l'API qui contrôle vraiment. Ne comptez jamais sur le seul masquage d'un bouton.
- **Mobile d'abord** : la plupart des clients utilisent Finama sur téléphone. Vérifiez chaque écran en largeur mobile **et** sur ordinateur.
- **Style** : interface sobre et douce (vert Finama, coins arrondis, peu d'icônes). Inspirez-vous des écrans existants plutôt que d'ajouter un nouveau style.
- **Mises à jour PWA** : une nouvelle version s'installe automatiquement à l'ouverture (`wwwroot/js/finama-pwa.js`). Si vous changez ce mécanisme, testez la mise à jour d'une application déjà installée.

## 2. Installer le projet en local

### Prérequis

- .NET SDK 9
- L'API Finama qui tourne en local (voir le README du dépôt API), par exemple sur `http://localhost:5046`

### Pointer le web vers votre API locale

`wwwroot/appsettings.json` pointe vers la production et **ne doit pas être modifié**. Pour travailler en local, créez à côté un fichier `wwwroot/appsettings.Development.json` :

```json
{ "FinamaApi": { "BaseUrl": "http://localhost:5046/" } }
```

Ce fichier ne doit **jamais** être commité ni publié : le script de déploiement refuse de publier s'il existe.

### Lancer le web

```powershell
cd Finama.Web
dotnet run
```

Ouvrez `http://localhost:5258`. Créez votre compte de test sur votre API locale, avec des données fictives.

## 3. Façon de travailler

- **Branches** : partez de la branche de travail en cours (demandez laquelle), créez une branche `feature/...` ou `fix/...`, puis ouvrez une Pull Request. On ne pousse pas directement sur `main`.
- **Le web et l'API vont ensemble** : si un écran a besoin d'une nouvelle donnée, la modification de l'API se fait sur une branche du même nom dans le dépôt API.
- **Commits** : messages en français, qui disent ce qui change pour l'utilisateur.
- **Avant de pousser** :
  - `dotnet build -c Release` sans erreur ;
  - l'écran vérifié en mobile et sur ordinateur, en français et en anglais ;
  - aucun fichier de configuration local ajouté au commit.
- **Données** : n'utilisez jamais les noms, téléphones ou e-mails d'un client, ni dans le code ni dans les captures d'écran.

## 4. Sécurité : à ne jamais faire

- Commiter `appsettings.Development.json`, un mot de passe ou une clé d'API. Tout ce qui est dans `wwwroot` est téléchargé par le navigateur et donc **public**.
- Modifier `wwwroot/appsettings.json` pour pointer vers autre chose que `https://api.finamaweb.com/`.
- Se connecter à la production avec des identifiants de test, ou à la base de production depuis un poste de développement.

## 5. Mise en production

Le web et l'API se déploient ensemble avec le script `deploy/deploiement/deployer.ps1` du dépôt API. Il est réservé au responsable du projet. Le script vérifie que `appsettings.json` pointe bien vers la production avant de publier.

## Contact

Pour toute question (accès, clés de test, branche de travail) : le propriétaire du dépôt sur GitHub.
