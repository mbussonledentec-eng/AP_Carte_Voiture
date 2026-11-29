# Journal des décisions d'architecture (ADR)

**Version 1.0.0.** Format : contexte · options · décision · conséquences. Les décisions marquées ⚠ reposent sur une **hypothèse à valider** avec l'encadrant.

## ADR-01 — MVVM avec noyau indépendant de MAUI
- **Contexte** : ENF006/ENF007 exigent des ViewModels testables sans émulateur ; la logique de marché ne doit pas être dans le code-behind (13.1).
- **Options** : (a) tout dans le projet MAUI ; (b) un projet `Core` en `net10.0` + un projet `App` MAUI.
- **Décision** : (b). `Core` contient domaine, abstractions, infrastructure, services et ViewModels ; `App` ne contient que pages, navigation et services de plateforme.
- **Conséquences** : tests exécutables par `dotnet test` ; toute dépendance MAUI (SecureStorage, Connectivity, MainThread, Shell) passe par une interface.

## ADR-02 — CommunityToolkit.Mvvm (générateurs de source)
- **Options** : implémenter `INotifyPropertyChanged` à la main ; ReactiveUI ; CommunityToolkit.Mvvm.
- **Décision** : CommunityToolkit.Mvvm 8.4 (`[ObservableProperty]`, `[RelayCommand]`).
- **Conséquences** : peu de code répétitif ; les commandes asynchrones refusent l'exécution concurrente (EF035) ; les noms générés (`FooCommand`) doivent correspondre au XAML (les liaisons compilées le vérifient à la génération).

## ADR-03 — Client HTTP unique `ApiClient`
- **Contexte** : 7.1 impose centralisation, jeton, corrélation, annulation, relances limitées.
- **Décision** : une classe `ApiClient` (interface `IApiClient`) : jeton `Bearer`, `X-Correlation-Id`, `Idempotency-Key`, délai, erreurs typées (`ApiException`), **un seul** renouvellement de jeton sérialisé par `SemaphoreSlim`, relance **uniquement** des GET sur erreurs transitoires (1 fois).
- **Conséquences** : aucun service ne crée de `HttpClient` ; les écritures ne sont jamais rejouées automatiquement ; plusieurs 401 simultanés partagent un renouvellement (test dédié).

## ADR-04 — Modèle de domaine séparé des objets d'échange, mappage tolérant ⚠
- **Contexte** : le contrat ne détaille pas toutes les formes de réponse ; elles peuvent évoluer.
- **Décision** : requêtes = `record` internes (`Dtos.cs`) calqués sur l'OpenAPI ; réponses = lecture **tolérante** de `JsonElement` (`ApiMapper`, plusieurs noms de champs, enveloppes `data`/`items`) vers des entités immuables.
- **Conséquences** : un changement de nom de champ ne casse pas l'application mais peut donner une valeur absente (affichée « — ») ; **à vérifier sur de vraies réponses** ; couvert par des tests de mappage.

## ADR-05 — Idempotence par intention ⚠
- **Contexte** : RM006 ; réponse de transaction inconnue (7.3).
- **Options** : clé aléatoire à chaque envoi ; clé par intention conservée tant que le résultat est inconnu.
- **Décision** : `IdempotencyKeys.GetOrCreate("buy:{offre}")`, libérée après résultat connu (succès ou refus définitif). En-tête `Idempotency-Key` ⚠ (nom à confirmer).
- **Conséquences** : une relance après délai réutilise la même clé ; faute de point d'accès « statut de transaction » ⚠, l'application relit l'état serveur (offres, portefeuille) au lieu d'interroger un statut.

## ADR-06 — Temps réel SignalR, resynchronisation REST ⚠
- **Décision** : `SignalRRealtimeClient` : connexion après authentification, reconnexion manuelle 1/2/5/10/20/30 s + gigue, événement `Reconnected` ⇒ les écrans relisent l'état de référence par REST avant de reprendre ; abonnements posés à `OnAppearing` et retirés à `OnDisappearing` (ENF010) ; flux coupé en arrière-plan ; événements ramenés sur le fil d'interface via `IUiDispatcher`.
- **Désordre** : un événement dont l'horodatage/la version est antérieur(e) à la valeur affichée est ignoré.
- **Conséquences** : noms d'événements (`quote.updated`… et variantes PascalCase) ⚠ ; péremption d'un cours = flux non connecté (pas de durée de fraîcheur serveur).

## ADR-07 — États d'écran explicites
- **Décision** : `ScreenState { Loading, Content, Empty, Error, Offline }` dans `ViewModelBase` ; une erreur de rechargement **avec** données conserve le contenu et affiche un bandeau (dernière valeur connue, jamais « en direct ») ; composants `ScreenChrome` et `StateOverlay` partagés.

## ADR-08 — Stockage et cache
- **Décision** : jetons et profil minimal dans `SecureStorage` (Keystore) ; cache **en mémoire uniquement**, isolé par compte, vidé à la déconnexion (aucun fichier). `allowBackup=false`.
- **Conséquences** : pas de persistance hors ligne entre deux lancements (limitation assumée, faible risque) ; surface d'attaque minimale.

## ADR-09 — Configuration par fichiers d'environnement
- **Décision** : `appsettings.json` + `appsettings.{Development|Demonstration|Test}.json` embarqués (MauiAsset), fusionnés champ par champ ; validation HTTPS au démarrage.
- **Conséquences** : adresses changeables sans toucher au code métier ; aucun secret dans le dépôt.

## ADR-10 — Textes centralisés
- **Décision** : dictionnaire `Strings` (français) + extension XAML `{loc:T Clé}` ; formats de date et nombre selon la culture de l'appareil (ENF009).
- **Conséquences** : ajouter une langue = fournir un second dictionnaire.

## ADR-11 — Accessibilité et information non colorée
- **Décision** : chaque variation/état = symbole + libellé (▲▼■, ●◐✔✖⌛⚠) ; `SemanticProperties.Description` sur cartes et contrôles ; pas de hauteur fixe sur les textes ; cibles ≥ 48 dp ; thèmes clair/sombre par `AppThemeBinding`.

## ADR-12 — Navigation Shell
- **Décision** : `TabBar` à cinq onglets ; routes de détail (`card`, `orderEditor`, `gift`, `activity`) ; passage de paramètres par `ShellNavigationQueryParameters` reçus via `IQueryAttributable` → `IParameterReceiver` ; connexion/déconnexion = remplacement de la racine (le retour arrière ne rouvre pas un écran authentifié, EF004).
