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
- **Session** : `ISession` (solde, nom, bandeaux) est injectée dans le code ; les vues XAML lisent la même
  instance avec `{x:Static services:Session.Instance}`, car une vue XAML n'a pas de constructeur injecté.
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

### Temps réel (section 7.2)

`ServiceTempsReel` se connecte au hub `/hubs/market` après l'authentification, avec le jeton d'accès.

- Événements écoutés : `quote.updated`, `offer.updated`, `reservation.updated`, `order.executed`, `gift.received`.
- Reconnexion avec temporisation progressive : 0 s, 2 s, 5 s, 10 s, puis toutes les 30 s.
- Après chaque reconnexion, les écrans relisent leur état par REST avant de reprendre les événements.
- La connexion est coupée quand l'application passe en arrière-plan, puis relancée au retour.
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
| Marché | EF010 à EF015, cours en direct |
| Fiche carte | EF020 à EF024, historique du cours, indicateur périmé |
| Achat / Réservation | EF030, EF033 à EF036, RM005, RM006 |
| Vente | EF031, EF032 |
| Ordres automatiques | EF040 à EF044, RM007, RM008 |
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
- **Clé d'idempotence** : envoyée dans l'en-tête `Idempotency-Key` ; le nom exact est à confirmer
  avec le contrat de l'encadrant.

## 8. Documentation

- `docs/GUIDE_UTILISATEUR.md` : utilisation de l'application.
- `docs/DEMONSTRATION.md` : déroulé de la démonstration de soutenance.
- `docs/SECURITE.md` : analyse des menaces et données conservées sur l'appareil.
