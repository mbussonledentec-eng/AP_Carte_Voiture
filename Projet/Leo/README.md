# Cartes Auto — application mobile .NET MAUI

Application mobile de collection et d'échange de cartes automobiles numériques (projet pédagogique BTS SIO).
Le serveur (API REST + SignalR) est fourni ; ce dépôt contient **uniquement le client mobile**, sa conception, ses tests et sa recette.

| | |
|---|---|
| Version | 1.0.0 (voir `docs/`) |
| Cible | Android (émulateur ou appareil), .NET 10, .NET MAUI |
| IDE | Visual Studio 2026 avec la charge de travail « Développement mobile avec .NET » |
| Architecture | MVVM + injection de dépendances, noyau testable sans MAUI |

> **État de livraison à lire avant tout** : le code a été écrit sans pouvoir être compilé dans l'environnement de rédaction
> (pas de SDK .NET disponible). **La première compilation doit donc être faite dans Visual Studio** ; voir
> [§ Première compilation](#première-compilation) et [Limitations connues](#limitations-connues).

## Sommaire

1. [Prérequis](#prérequis) · 2. [Structure du dépôt](#structure-du-dépôt) · 3. [Configuration de l'API](#configuration-de-lapi)
4. [Lancer l'application](#lancer-lapplication) · 5. [Comptes de démonstration](#comptes-de-démonstration) · 6. [Tests](#tests)
7. [Architecture](#architecture) · 8. [Sécurité et données conservées](#sécurité-et-données-conservées) · 9. [Limitations connues](#limitations-connues)
10. [Procédure de démonstration](#procédure-de-démonstration) · 11. [Documentation](#documentation)

## Prérequis

- Windows 11 avec **Visual Studio 2026**, charge de travail *Développement mobile avec .NET* (inclut le SDK .NET 10, les workloads MAUI et Android).
- Un **émulateur Android** (API 24 ou supérieure) créé depuis *Outils › Android › Gestionnaire d'appareils*, ou un téléphone en mode développeur.
- Un accès Internet (restauration des paquets NuGet, accès à l'API en HTTPS).

## Structure du dépôt

```
APCommun.slnx
APCommun/                   Projet MAUI unique (Android), organisé en MVVM
  Models/                   Entités, énumérations d'états, enregistrements immuables
  Services/                 Auth, catalogue, marché, portefeuille, ordres, cadeaux, notifications
    Abstractions/           Contrats (IApiClient, ISecureStore, IRealtimeClient…) → doubles de test
    Infrastructure/         ApiClient, SessionManager, cache privé, SignalR, mappage JSON tolérant, idempotence
    Plateforme/             Implémentations MAUI (SecureStorage, connectivité, navigation Shell) et lecture de la configuration
  Vue/                      Pages XAML (Login, Catalog, CardDetail, Portfolio, Orders, OrderEditor, Gift, Activity, Profile)
    Controles/              Composants réutilisables (en-tête, états d'écran, graphique, extension de texte {loc:T})
    Convertisseurs/         Convertisseurs de valeurs XAML
  VueModeles/               ViewModels (états Loading/Content/Empty/Error/Offline) et formateurs
  Resources/                Textes centralisés (Strings), catalogue des erreurs, styles, icône, fichiers appsettings*.json
  Platforms/Android/        Manifeste et activité Android
  App.xaml, AppShell.xaml, MauiProgram.cs
APCommun.Tests/             xUnit : ApiClient, session, mappage, ViewModels, temps réel simulé
                            (compile par lien les dossiers Models, Services, VueModeles : exécution sans émulateur)
docs/                       Dossier de conception, dictionnaire, erreurs, décisions, traçabilité, menaces, recette, guide
```

## Première compilation

1. Ouvrir `APCommun.slnx` dans Visual Studio 2026 ; laisser la restauration NuGet se terminer.
2. **Générer › Régénérer la solution.** Si des erreurs apparaissent (le code n'a pas pu être compilé à la rédaction), les corriger en
   priorité dans l'ordre : dossiers `Models`, `Services`, `VueModeles`, puis `APCommun.Tests`, puis `Vue`. Les erreurs attendues sont de petits écarts de
   noms ou de types (générateurs de CommunityToolkit.Mvvm, nullabilité, liaisons XAML compilées). Chaque classe est commentée avec les exigences qu'elle couvre.
3. Lancer **Test › Exécuter tous les tests** : la logique est testable sans émulateur.
4. Sélectionner la cible *Android Emulator* et lancer `APCommun` (F5).

## Configuration de l'API

Les adresses ne sont **jamais** dans le code métier. Elles sont lues dans `APCommun/Resources/Raw/` :

| Fichier | Rôle |
|---|---|
| `appsettings.json` | Valeurs par défaut (HTTPS, délais, taille de page, durée de réservation) |
| `appsettings.Development.json` | Surcharge en débogage (compilation *Debug*) |
| `appsettings.Test.json`, `appsettings.Demonstration.json` | Autres environnements (la compilation *Release* utilise *Demonstration*) |

Clés disponibles dans la section `Api` : `BaseUrl`, `HubPath`, `TimeoutSeconds`, `MaxGetRetries`, `RetryDelayMs`, `SearchDebounceMs`,
`ValuationRefreshMs`, `PageSize`, `ReservationMinutes`, `AllowInsecureLocalhost`, `IdempotencyHeader`, `CorrelationHeader`.

- Adresse par défaut : `https://api-cartes-g4.fldsio.com/` (documentation : `/swagger`, contrat : `/openapi/v1.json`, flux temps réel : `/hubs/market`).
- **HTTP est refusé** au démarrage (`ApiOptions.Validate`). Seule exception documentée : un serveur local (`localhost`, `10.0.2.2`) avec
  `"AllowInsecureLocalhost": true` dans le fichier d'environnement, et uniquement pour développer. Aucun clair-texte n'est autorisé par le manifeste Android.
- Aucun secret : l'API n'exige pas de clé applicative, et rien de sensible ne doit être ajouté à ces fichiers.

## Lancer l'application

1. Démarrer l'émulateur, choisir `APCommun` › *Android Emulator*, F5.
2. Écran de connexion : saisir un compte (voir ci-dessous) ou *Créer un compte*.
3. Cinq onglets : Catalogue, Portefeuille, Ordres, Activité, Profil. Un appui sur une carte ouvre sa fiche.

## Comptes de démonstration

Le serveur fournit les comptes et les données de démonstration. **Aucun identifiant n'est écrit dans ce dépôt** : demandez-les à l'encadrant, ou
utilisez *Créer un compte* (le serveur attribue un portefeuille virtuel). Pour tester achat, cadeau et notifications, créer **deux comptes**.

## Tests

```
dotnet test APCommun.Tests
```

Ou *Test › Exécuter tous les tests* dans Visual Studio. Les tests couvrent le client HTTP (renouvellement unique du jeton, réessais, 400/401/403/404/409/422/429/5xx,
réseau, délai), la session, la configuration HTTPS, le mappage JSON, les ViewModels (états, idempotence, double soumission, validations) et le
temps réel simulé (cours, désordre, perte de flux, reconnexion, ordre exécuté). Le détail par exigence est dans `docs/05-matrice-tracabilite.md`, la
recette manuelle REC01–REC15 dans `docs/07-plan-tests-et-recette.md`.

## Architecture

- **Vues** (`Pages/*.xaml`) : aucune logique métier, uniquement liaisons de données ; le code-behind ne fait que relier le cycle de vie page ↔ ViewModel.
- **ViewModels** (`VueModeles/`) : états explicites, commandes asynchrones protégées contre la double soumission, abonnements temps réel posés à
  l'affichage et retirés à la disparition de l'écran.
- **Services** (`Services/`) : un service par domaine, derrière une interface ; seuls les services parlent à `IApiClient`.
- **Infrastructure** : `ApiClient` unique (jeton, corrélation, idempotence, délais, erreurs typées), `SessionManager` (stockage sécurisé), `SignalRRealtimeClient`
  (reconnexion 1/2/5/10/20/30 s avec gigue, resynchronisation REST), cache en mémoire isolé par compte.
- Le serveur reste **autoritaire** : l'application n'invente aucun cours, ne calcule aucune valorisation et n'annonce un succès d'achat que si le statut est final positif **et** accompagné d'un identifiant de transaction (RM005).

## Sécurité et données conservées

| Donnée | Où | Finalité | Durée |
|---|---|---|---|
| Jetons d'accès et de renouvellement | Stockage sécurisé de la plateforme (Android Keystore) | Session | Jusqu'à déconnexion ou expiration |
| Profil minimal (identifiant, nom affiché, solde) | Stockage sécurisé | Reprise de session | Idem |
| Catalogue, portefeuille consultés | **Mémoire** uniquement, isolée par compte | Affichage hors ligne limité | Durée du processus ; vidée à la déconnexion |

Rien n'est écrit en clair sur le disque, aucun jeton ni mot de passe n'est journalisé (testé), `allowBackup` est désactivé. Voir `docs/06-analyse-menaces.md`.

## Limitations connues

Ces points sont des **hypothèses à confirmer** avec l'encadrant (le cahier des charges demande cette validation avant l'implémentation) :

1. Le code **n'a pas été compilé** à la rédaction : prévoir une passe de correction à la première génération.
2. Les **formes exactes des réponses JSON** ne sont pas toutes décrites par le contrat ; le mappage est volontairement tolérant (plusieurs noms de champs) et les noms
   de champs doivent être vérifiés avec de vraies réponses (`/swagger`).
3. Les **noms d'événements SignalR** (`quote.updated`, `offer.updated`, `reservation.updated`, `order.executed`, `gift.received`, avec variantes PascalCase) et
   l'**en-tête d'idempotence** (`Idempotency-Key`) suivent l'annexe A du cahier des charges, à confirmer sur le serveur.
4. Aucun point d'accès « statut d'une transaction » n'est connu : après un résultat inconnu, l'application **relit l'état serveur** (offres, portefeuille) et rejoue la
   demande avec la **même clé d'idempotence**, ce qui évite tout doublon côté serveur si celui-ci applique l'idempotence.
5. La péremption d'un cours repose sur l'état du flux temps réel (pas de durée de fraîcheur fournie par le serveur).
6. Cible Android uniquement ; iOS/Windows demandent d'ajouter le framework cible et le dossier `Platforms/` correspondant.
7. Pas de test d'interface automatisé sur appareil : les parcours d'interface sont couverts par la recette manuelle (REC01–REC15) et le contrôle d'accessibilité TalkBack.
8. Thème sombre pris en charge par les couleurs `AppThemeBinding` (exigence Could UX008) ; contrastes à vérifier à l'œil lors de la recette.

## Procédure de démonstration

1. Connexion (REC01), relance de l'application : session restaurée.
2. Catalogue : filtrer par marque, modèle, rareté ; ouvrir une carte (REC02).
3. Fiche : observer le cours en direct (REC03) ; couper le réseau de l'émulateur : le cours est marqué « dernière valeur » (REC04).
4. Acheter, réserver, vendre, créer un ordre d'achat/de vente, offrir une carte à un second compte (REC05–REC13).
5. Portefeuille : valeur totale, gain/perte avec signe et symbole (REC11) ; Activité : historique et notifications.
6. Mode avion pendant un chargement puis rétablissement (REC14) ; expiration de jeton (REC15).

## Documentation

| Fichier | Contenu |
|---|---|
| `docs/01-dossier-conception.md` | Contexte, cas d'utilisation, classes, composants, 5 séquences, 3 diagrammes d'états, activité, déploiement |
| `docs/02-dictionnaire-donnees.md` | Champs échangés : type, nullabilité, unité, exemple, validation |
| `docs/03-catalogue-erreurs.md` | Codes d'erreur → message, action de reprise, journalisation |
| `docs/04-journal-decisions.md` | Décisions d'architecture (ADR) |
| `docs/05-matrice-tracabilite.md` | Exigence → conception → code → test → preuve |
| `docs/06-analyse-menaces.md` | Analyse des menaces |
| `docs/07-plan-tests-et-recette.md` | Plan de tests, données de test, fiche de recette REC01–REC15 |
| `docs/08-guide-utilisateur.md` | Guide utilisateur court |
