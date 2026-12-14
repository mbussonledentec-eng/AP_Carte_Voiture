# APCommun — Cartes automobiles (.NET MAUI)

Application mobile de collection et d'échange de cartes numériques de voitures rares.
Elle consomme l'API fournie (REST + temps réel SignalR) : catalogue, cours en direct, achat,
vente, réservation, ordres automatiques, garage (portefeuille), cadeaux, historique et notifications.

Projet pédagogique BTS SIO — cahier des charges v1.0 du 8 septembre 2026.

---

## 1. Prérequis

| Élément | Version |
|---|---|
| Visual Studio | 2026, charge de travail **Développement .NET Multi-platform App UI** |
| SDK .NET | 10 |
| Cible Windows | Windows 10 (19041) ou plus récent |
| Cible Android | émulateur Android (API 21 minimum) ou téléphone en mode développeur |
| Réseau | accès HTTPS à l'API du groupe |

Paquets NuGet (restaurés automatiquement à la compilation) :

- `CommunityToolkit.Mvvm` : propriétés et commandes MVVM ;
- `Microsoft.AspNetCore.SignalR.Client` : canal temps réel ;
- `Newtonsoft.Json` : lecture du JSON de l'API.

## 2. Configuration de l'API

Toutes les adresses sont dans **un seul fichier** : `Services/ConfigurationApi.cs`.

| Réglage | Valeur actuelle |
|---|---|
| `UrlBase` | `https://api-cartes-g4.fldsio.com/` |
| `RouteHubMarche` (temps réel) | `hubs/market` |
| `DelaiRequete` | 15 s |
| `DelaiPeremption` (cours périmé) | 60 s |

Pour viser un autre environnement (développement, test, démonstration), on modifie seulement ce fichier.
Aucun secret (clé, mot de passe, jeton) n'est stocké dans le dépôt.

## 3. Lancement

1. Ouvrir la solution dans Visual Studio 2026.
2. Choisir la cible dans la barre d'outils :
   - **Windows Machine** pour lancer sur le PC ;
   - un **émulateur Android** (Gestionnaire d'appareils Android) pour lancer sur mobile.
3. Lancer avec **F5**. Au premier lancement, les paquets NuGet sont téléchargés.

## 4. Comptes de démonstration

> À compléter par l'équipe avec les comptes fournis par l'encadrant.

| Identifiant | Rôle dans la démonstration |
|---|---|
| `…` | joueur principal (achat, vente, ordres) |
| `…` | second joueur (destinataire du cadeau, acheteur des offres) |

On peut aussi créer un compte depuis l'écran **Inscription**.

## 5. Architecture

Architecture **MVVM** avec **injection de dépendances** (section 13 du cahier des charges).

```
APCommun/
├── Models/        Entités et objets d'échange (Carte, CoursCarte, Offre, Reservation, OrdreAuto…)
├── Services/      Interfaces par domaine + ServiceApi (REST), ITempsReel / ServiceTempsReel (SignalR),
│                  ISession / Session (joueur connecté), ConfigurationApi, Journal, Textes, ServiceTheme
├── VueModels/     Un ViewModel par écran (logique, états, commandes)
├── Vues/          Pages XAML (affichage seulement) et composants (BarreTitre, BarreNavigation)
├── docs/          Guide utilisateur, procédure de démonstration, analyse de sécurité
└── MauiProgram.cs Enregistrement des services, ViewModels et pages
```

- **Injection de dépendances** : `MauiProgram.cs` enregistre les services (singleton), les ViewModels,
  les pages et `AppShell` (transient). Aucun code ne va chercher un service tout seul
  (plus de `ServiceApi.Instance`) : tout arrive par les constructeurs.
- **Interfaces par domaine** : `IAuthentificationService`, `ICatalogueService`, `ITransactionService`,
  `IOrdreService`, `IActiviteService` (toutes dans `Services/IServiceApi.cs`, implémentées par `ServiceApi`).
  Chaque ViewModel ne reçoit que celles qu'il utilise : par exemple `HistoriqueViewModel` ne reçoit que
  `IActiviteService`. Pour un test, on remplace cette petite interface par un double.
- **Aucune instance statique** : la session du joueur (`Session` / `ISession`), le client REST, le `HttpClient`
  et le canal temps réel sont créés une seule fois par le conteneur. Les composants XAML créés hors injection
  (barre de titre, bandeaux d'état et d'alerte) récupèrent la session avec `Vues/LiaisonSession.cs`.
- **Dépendances substituables** (section 13.1) : horloge (`IHorloge`), navigation (`INavigationService`),
  confirmations (`IDialogueService`), cache du catalogue (`ICacheCatalogue`) et services de la plateforme MAUI
  (`IConnectivity`, `IPreferences`, `ISecureStorage`, `IFileSystem`) sont injectés. Les ViewModels n'appellent plus
  `Shell.Current`, `DateTime.Now` ni `Connectivity.Current` : un test peut figer l'heure, simuler le réseau
  ou enregistrer les navigations. Les modèles d'affichage lisent l'heure par `Horloge.Maintenant`
  (même instance, remplaçable en une ligne dans un test).
- **Code-behind minimal** : les pages ne contiennent pas de logique métier ni d'appel réseau.
- **Montants en `decimal`** (RM012) : le JSON est lu avec `FloatParseHandling.Decimal`.
- **Dates** : reçues en UTC, affichées dans le fuseau de l'appareil (RM011).
- **Textes et formats** (ENF009) : les textes communs (navigation, titres, erreurs, bandeaux, alertes,
  paramètres) sont dans `Resources/Textes/Textes.resx`, lus par `Services/Textes.cs`
  (`Textes.Nav_Marche` en C#, `{x:Static services:Textes.Nav_Marche}` en XAML). Pour traduire l'appli,
  on ajoute `Textes.en.resx` avec les mêmes clés. Dates et nombres suivent la langue et la région de l'appareil.
- **Thème clair / sombre** (UX008) : les fonds, textes et bordures utilisent des ressources dynamiques
  (`{DynamicResource FondPage}`…) définies dans `Services/ServiceTheme.cs` ; le bouton des Paramètres
  change toutes les couleurs d'un coup et le choix est mémorisé.
- **États d'écran** : chargement, contenu, vide, erreur et hors ligne sont affichés sur chaque écran de données.

### Client HTTP (section 7.1)

- **Un seul `HttpClient`**, avec le délai défini dans `ConfigurationApi` ; adresse et délais centralisés.
- **Identifiant de corrélation** : chaque requête porte un en-tête `X-Correlation-Id`, repris dans le journal
  et cité dans les messages d'erreur serveur (« référence xxxxxxxx ») pour faciliter le diagnostic.
- **Lectures rejouées** : un GET est tenté jusqu'à 3 fois (attente 0,5 s puis 1 s) après une coupure réseau, un
  délai dépassé, un 429 (l'en-tête `Retry-After` est respecté) ou un 502/503/504. **Le client HTTP ne rejoue
  jamais une écriture** : seul l'écran d'achat renvoie une fois la même demande, avec la même clé d'idempotence.
- **Annulation** : le chargement du Marché et de la fiche carte sont annulés dès que l'écran est quitté.
- **Erreurs structurées** : le format `{ code, message, correlationId, errors[] }` est lu ; un code connu donne un
  titre, un message et une action de reprise (`Documentation/CatalogueErreurs.md`). Le détail technique d'une erreur
  serveur (5xx) n'est jamais affiché tel quel.
- **Réponse de transaction inconnue** (7.3, DA-27) : après un délai, une coupure ou une erreur serveur pendant un
  achat, l'application attend 1 s et renvoie **une fois** la même demande avec la **même** clé d'idempotence ; le
  serveur renvoie le résultat de la première demande, donc le reçu exact de cette offre. Toujours sans réponse :
  « Achat non confirmé », la clé est gardée pour « Réessayer ». L'historique n'est jamais lu pour deviner un achat
  (deux offres semblables ne peuvent pas être confondues).
- **Changement de compte** (DA-29) : à la déconnexion, les onglets restés en mémoire (Marché, Garage, Vendre,
  Réservations, Ordres) effacent les données du compte ; une réponse réseau ou un message temps réel arrivé
  après la déconnexion est ignoré et ne touche jamais la session du compte suivant.
- **Hors ligne** : la dernière liste du catalogue est gardée sur l'appareil (par compte, effacée à la
  déconnexion) et relue si le réseau est coupé, avec un message clair. Un chargement interrompu reprend à la
  page où il s'est arrêté, sans doublon (EF014).

### Temps réel (section 7.2)

`ServiceTempsReel` se connecte au hub `/hubs/market` après l'authentification, avec le jeton d'accès.

- Événements écoutés : `quote.updated`, `offer.updated`, `reservation.updated`, `order.executed`, `gift.received`.
- Reconnexion avec temporisation progressive : 0 s, 2 s, 5 s, 10 s, puis toutes les 30 s.
- Après chaque reconnexion, les écrans relisent leur état par REST avant de reprendre les événements.
- La connexion est coupée quand l'application passe en arrière-plan, puis relancée au retour ; pendant
  l'arrière-plan, la fiche ne relit plus le cours (DA-30).
- Au retour du réseau, la connexion est relancée tout de suite, sans attendre le palier de 30 s (DA-30).
- Un événement plus ancien que la valeur affichée (numéro de version) est ignoré.
- **Secours** : si le temps réel est coupé, la fiche relit le cours toutes les 10 s par REST et
  affiche « ⚠ Cours périmé » au-delà de 60 s sans valeur récente (délai réglé dans `ConfigurationApi`).
- **Périmé partout (EF023)** : le Marché affiche un badge « ⚠ Périmé » sur une carte dont le cours a plus
  de 60 s (réévalué toutes les 10 s) ; l'écran d'achat prévient aussi, et relit l'offre juste avant de payer
  (toujours disponible ? même prix ?) pour ne jamais acheter sur une information périmée.

## 6. Fonctionnalités et exigences couvertes

| Écran | Exigences principales |
|---|---|
| Connexion / Inscription | EF001 à EF004, REC01 |
| Marché | EF010 à EF015, cours en direct, reprise après erreur, lecture hors ligne |
| Fiche carte | EF020 à EF024, historique du cours sur une période au choix (EF022), indicateur périmé |
| Fin de session | EF003, REC15 : renouvellement refusé → retour à la connexion avec un message |
| Achat / Réservation | EF030, EF033 à EF036, RM005, RM006 |
| Vente | EF031, EF032, récapitulatif avant publication (UX006) |
| Ordres automatiques | EF040 à EF044 (seuil, quantité, expiration), RM007, RM008 |
| Garage (portefeuille) | EF050 à EF053, RM010 |
| Historique (global, ou d'une seule carte depuis le garage) | EF054, EF062 |
| Notifications | EF063, EF064 |
| Cadeau | EF060, EF061, RM009 |
| Paramètres | UX008 (changer le thème), EF004 (déconnexion) |

## 7. Limitations connues

- **Noms des événements temps réel** : ceux de l'annexe A sont utilisés (avec les variantes
  `QuoteUpdated` / `quoteUpdated`). Si le serveur en utilise d'autres, il faut les ajuster dans
  `ServiceTempsReel.cs`. Le secours REST garde le cours à jour en attendant.
- **Abonnements ciblés** : le contrat ne décrit pas de méthode d'abonnement par carte ; l'application
  reçoit tous les cours et ne garde que ceux des écrans affichés.
- **Réservations** : l'API n'a pas de route « mes réservations » ; celles créées sur l'appareil sont
  conservées localement, propres au compte, et effacées à la déconnexion.
- **Clé d'idempotence** : envoyée dans l'en-tête `Idempotency-Key`. Le contrat OpenAPI ne décrit ni l'en-tête
  ni le comportement d'un rejeu : il faut confirmer avec l'encadrant que le serveur mémorise le résultat d'une clé
  (hypothèse de DA-27). Sinon, après une réponse perdue, l'appli affiche un message prudent, jamais un faux reçu.
- **Codes d'erreur** : le catalogue (`Services/CatalogueErreurs.cs`) suppose des codes comme `OFFER_NOT_AVAILABLE` ;
  les codes réels du serveur sont à confirmer. Sans code connu, l'application se fonde sur le statut HTTP.
- **Objets d'échange** : les modèles servent à la fois à lire l'API et à l'affichage (pas de couche DTO séparée).
- **Jeton du canal temps réel** : SignalR en WebSocket le place dans l'adresse de connexion (HTTPS uniquement),
  voir `docs/SECURITE.md`.
- **Statut d'une transaction (§7.3)** : l'API n'a pas de route pour interroger un achat par sa clé
  d'idempotence ; après une réponse inconnue, l'application renvoie la même demande avec la même clé (DA-27).
- **Historique de cours (EF022)** : l'API ne filtre pas par date ; l'application reçoit les 500 derniers
  points et garde ceux de la période choisie (DA-24).
- **Compilation et recette** : la version 1.3 a été préparée sans compilateur MAUI. Il reste à la compiler,
  relever les avertissements, lancer les tests et remplir le procès-verbal sur un appareil réel avec deux comptes
  (`Documentation/Recette/Proces_verbal_recette.md`, contrôles PV-00 à PV-08).

## 8. Tests automatisés

Le projet `APCommun.Tests` (à côté du dossier `APCommun`) contient 209 cas de test xUnit :
modèles, `ServiceApi` (faux serveur HTTP, faux stockage sécurisé, fausses préférences, faux cache),
lecture des messages temps réel et ViewModels de tous les écrans de données (fausse navigation,
faux dialogues), et des tests d'intégration (`Integration/`) où le vrai `ServiceApi`, la vraie session et les
vrais écrans travaillent ensemble face au faux serveur (changement de compte, achat à réponse perdue).
Ils ne contactent jamais la vraie API.

1. Dans Visual Studio : clic droit sur la solution → *Ajouter* → *Projet existant…* →
   `APCommun.Tests/APCommun.Tests.csproj`.
2. Menu *Test* → *Explorateur de tests* → *Exécuter tout*.

En ligne de commande : `dotnet test APCommun.Tests`. Pour le rapport d'exécution : double-cliquer sur
`APCommun.Tests/lancer-tests.cmd` (rapport rangé dans `Documentation/Recette/rapport-tests.html`).

## 9. Documentation

- `docs/GUIDE_UTILISATEUR.md` : utilisation de l'application.
- `docs/DEMONSTRATION.md` : déroulé de la démonstration de soutenance.
- `docs/SECURITE.md` : analyse des menaces et données conservées sur l'appareil.
- `docs/PLAN_DE_TESTS.md` : stratégie de tests, données de test, fiche de recette REC01 à REC15.
- Dossier de conception (dossier `Documentation`, à côté du code) : diagrammes UML (`Uml/`, à ouvrir
  dans draw.io), dictionnaire des données, catalogue des erreurs (codes métier et statuts HTTP),
  contrats d'interfaces, journal des décisions, matrice de traçabilité et fiche de recette.
