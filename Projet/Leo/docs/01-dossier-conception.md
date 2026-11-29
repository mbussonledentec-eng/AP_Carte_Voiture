# Dossier de conception — Cartes Auto

**Version du projet : 1.0.0** · Les diagrammes sont en Mermaid (lisibles dans Visual Studio Code, GitHub et la plupart des visionneuses Markdown).
Chaque diagramme porte son titre, sa légende et les exigences concernées (cahier des charges, section 9).
Les noms utilisés correspondent au code réellement écrit (`APCommun/Models`, `Services`, `VueModeles`, `Vue`).

---

## 1. Diagramme de contexte

**Exigences : section 2 (périmètre), RM001, ENF006.** *Légende : le cadre en pointillés est la frontière du projet étudiant.*

```mermaid
flowchart LR
    U([Utilisateur<br/>collectionneur, vendeur,<br/>acheteur, donateur])
    subgraph ETU["Projet étudiant — application mobile .NET MAUI"]
        APP[Cartes Auto<br/>Pages · ViewModels · Services]
        SEC[(Stockage sécurisé<br/>Android Keystore)]
        CACHE[(Cache en mémoire<br/>isolé par compte)]
        NET[Connectivité de l'appareil]
    end
    subgraph SRV["Serveur fourni — hors périmètre étudiant"]
        API[API REST HTTPS<br/>/auth /cards /offers /orders…]
        HUB[Canal temps réel SignalR<br/>/hubs/market]
        ENG[Moteur serveur<br/>cours · ordres · transactions]
    end
    U -->|saisie, consultation| APP
    APP --- SEC
    APP --- CACHE
    APP --- NET
    APP -->|JSON + jeton + clé d'idempotence| API
    HUB -->|quote.updated · offer.updated ·<br/>reservation.updated · order.executed · gift.received| APP
    API --- ENG
    HUB --- ENG
    style ETU stroke-dasharray: 5 5
```

---

## 2. Diagramme de cas d'utilisation

**Exigences : section 5 (parcours), EF001–EF064.**
*Légende : « include » = étape obligatoire ; « extend » = variante optionnelle. Préconditions : « Connecté » = session valide ; « Possède » = exemplaire possédé et non engagé (RM003).*

```mermaid
flowchart LR
    V([Visiteur]) --> UC1((S'authentifier))
    C([Utilisateur connecté]) --> UC2((Consulter le catalogue))
    C --> UC5((Suivre le portefeuille))
    C --> UC12((Consulter l'activité))
    UC2 -. include .-> UC3((Rechercher / filtrer / trier))
    UC2 -. include .-> UC4((Consulter une fiche et son cours))
    UC4 -. extend .-> UC6((Acheter une offre))
    UC4 -. extend .-> UC7((Réserver une offre))
    UC4 -. extend .-> UC8((Vendre : créer / modifier / retirer une offre))
    UC4 -. extend .-> UC9((Créer un ordre automatique))
    UC4 -. extend .-> UC10((Offrir une carte))
    UC9 -. include .-> UC11((Gérer les ordres : lister, modifier, annuler))
    UC6 -. include .-> UC13((Confirmer le récapitulatif))
    UC8 -. include .-> UC13
    UC10 -. include .-> UC13
    UC5 -. extend .-> UC14((Voir l'historique d'une carte))
    SRV([Serveur / moteur d'ordres]) -. notifie .-> UC12
```

| Cas | Préconditions | Justification de l'inclusion / extension |
|---|---|---|
| S'authentifier | aucune | Inclus à l'ouverture si aucune session n'est restaurée (EF001, EF003) |
| Consulter une fiche | connecté | Les actions de marché ne sont proposées que depuis la fiche, qui montre le cours et les offres (EF021, EF024) |
| Acheter / réserver / vendre / offrir | connecté ; vendre et offrir : « Possède » | *extend* de la fiche : optionnelles ; **include** « Confirmer » car UX006 impose un récapitulatif |
| Ordre automatique | connecté ; vente : « Possède » | Création depuis la fiche, gestion dans l'onglet Ordres (EF040–EF043) |

---

## 3. Diagramme de classes du domaine

**Exigences : section 8, RM001–RM012.** *Légende : les entités sont des enregistrements immuables (`record`) ; « DTO » = objets de transfert internes à `Services/Infrastructure/Dtos.cs`, jamais exposés à l'interface ; « Service » = interface dans `Abstractions`.*

```mermaid
classDiagram
    class Card { Guid Id; string Brand; string Model; string? Variant; int? Year; string? Rarity; int? Circulation; decimal? Price; string Currency; DateTimeOffset? UpdatedAt }
    class Quote { Guid CardId; decimal Price; decimal? Change; decimal? ChangePercent; string Currency; DateTimeOffset Timestamp; long? Version }
    class Offer { Guid Id; Guid CardId; Guid? CopyId; decimal Price; string Currency; OfferStatus Status; long? Version; DateTimeOffset? ReservationExpiresAt }
    class Reservation { Guid Id; Guid OfferId; string Status; DateTimeOffset? ExpiresAt }
    class PortfolioCopy { Guid Id; string? Number; string? State; bool IsEngaged }
    class PortfolioPosition { Guid CardId; int Quantity; decimal? AcquisitionCost; decimal? CurrentValue; decimal? Gain; decimal? GainPercent }
    class Portfolio { decimal? TotalValue; decimal? TotalCost; decimal? Gain; decimal? GainPercent; string Currency }
    class ConditionalOrder { Guid Id; OrderSide Side; decimal Threshold; int Quantity; DateTimeOffset? ExpiresAt; ConditionalOrderStatus Status; bool CanModify }
    class TransactionRecord { string Id; string Type; decimal? Amount; TransactionStatus Status; DateTimeOffset? Date }
    class TransactionReceipt { string? TransactionId; TransactionStatus Status; bool IsSuccess }
    class AppNotification { Guid Id; string Type; string Message; bool IsRead }
    class UserProfile { string Username; string DisplayName; decimal? Balance; string Currency }
    class ApiException { ApiErrorKind Kind; int? StatusCode; string? Code; string? CorrelationId; bool IsOutcomeUnknown }

    Card "1" --> "0..*" Quote : historique
    Card "1" --> "0..*" PortfolioCopy : exemplaires
    PortfolioCopy "1" --> "0..1" Offer : peut porter
    Offer "1" --> "0..1" Reservation : verrouillée par
    Portfolio "1" *-- "0..*" PortfolioPosition
    PortfolioPosition "1" *-- "0..*" PortfolioCopy
    ConditionalOrder "0..*" --> "1" Card : concerne
    TransactionRecord "0..*" --> "0..1" Card
    AppNotification "0..*" --> "0..1" TransactionRecord
    UserProfile "1" --> "0..*" ConditionalOrder : crée
```

**Invariants** : `TransactionReceipt.IsSuccess` ⇔ statut final positif **et** identifiant (RM005) ; `PortfolioCopy.IsEngaged` empêche toute seconde opération incompatible (RM003) ;
tous les montants sont `decimal` (RM012) ; toutes les dates sont `DateTimeOffset` UTC converties à l'affichage (RM011) ; aucune valorisation ni cours n'est calculé localement (RM001, RM010).

**Séparation entités / DTO / services** : entités → `Models/Models.cs` ; DTO de requête → `Services/Infrastructure/Dtos.cs` ; lecture tolérante des réponses → `ApiMapper` (`JsonReading.cs`) ; services → `Services/Abstractions` (interfaces) et `Services/` (implémentations).

---

## 4. Diagramme de composants

**Exigences : ENF006, section 13.** *Légende : une flèche indique « dépend de ». Aucune flèche ne va du noyau vers MAUI.*

```mermaid
flowchart TB
    subgraph APP["APCommun – Vue / VueModeles (MAUI, Android)"]
        PAGES[Pages XAML + Controls]
        SHELL[AppShell · ShellNavigationService]
        PLAT[Services de plateforme<br/>MauiSecureStore · MauiDialogService ·<br/>MauiConnectivityMonitor · MauiUiDispatcher · MauiTicker]
        DI[MauiProgram — injection de dépendances]
        CFG[AppConfiguration — appsettings*.json]
    end
    subgraph CORE["APCommun – Services / Models (sans MAUI)"]
        VM[ViewModels<br/>Login · Catalog · CardDetail · Portfolio · Orders · OrderEditor · Gift · Activity · Profile]
        SVC[Services métier<br/>Auth · Catalog · Market · Portfolio · Order · Gift · Notification]
        ABS{{Abstractions<br/>IApiClient · ISecureStore · IRealtimeClient · ICacheStore · IClock · INavigationService…}}
        API[ApiClient<br/>jeton · corrélation · idempotence · erreurs]
        SES[SessionManager · SessionCoordinator]
        RT[SignalRRealtimeClient]
        CACHE[InMemoryCacheStore]
        ERR[ErrorCatalog · Strings]
    end
    PAGES --> VM
    SHELL --> VM
    VM --> SVC
    VM --> ABS
    SVC --> API
    API --> SES
    SES --> ABS
    RT --> SES
    SVC --> CACHE
    VM --> ERR
    PLAT -. implémente .-> ABS
    DI --> PLAT
    DI --> CORE
    CFG --> DI
    TESTS[APCommun.Tests<br/>doubles : FakeRealtime, StubHandler, FakeSecureStore…] -. substitue .-> ABS
```

---

## 5. Diagrammes de séquence (les cinq scénarios imposés)

*Légende : `ref` = résultat déterministe côté serveur ; les statuts métier des réponses sont indiqués entre parenthèses. Un écran ne touche jamais le cache ni `HttpClient` : il passe par le ViewModel et les services.*

### 5.1 Connexion et restauration de session — EF001–EF004, REC01, REC15

```mermaid
sequenceDiagram
    actor U as Utilisateur
    participant V as Vue (LoginPage)
    participant VM as LoginViewModel
    participant A as AuthService
    participant S as ISecureStore
    participant API as API
    Note over V,S: Démarrage
    V->>S: RestoreAsync (jetons)
    alt jetons présents
        V-->>U: écrans principaux
    else aucun jeton
        V-->>U: page de connexion
    end
    U->>V: identifiant + mot de passe
    V->>VM: SubmitCommand
    VM->>VM: valider les champs (sinon message, aucun appel)
    VM->>A: LoginAsync
    A->>API: POST /auth/login (sans jeton)
    alt succès (200 + jeton)
        API-->>A: accessToken, refreshToken
        A->>S: SetAsync (stockage sécurisé uniquement)
        A-->>VM: ok → SwitchToMainAsync
    else identifiants invalides (400/401/404)
        API-->>VM: erreur → message générique « Identifiant ou mot de passe incorrect »
    end
    Note over API,S: Plus tard, pendant une requête
    opt 401 sur une requête authentifiée
        API-->>A: 401
        A->>API: POST /auth/refresh (une seule fois, sérialisé)
        alt renouvellement accepté
            API-->>A: nouveaux jetons → S, requête rejouée une fois
        else refus
            A->>S: effacer jetons + vider le cache
            A-->>V: retour à la connexion + « session expirée »
        end
    end
    U->>V: Se déconnecter
    V->>VM: LogoutCommand → jetons supprimés, cache vidé, SwitchToLoginAsync
```

### 5.2 Catalogue et cours en temps réel — EF010–EF014, EF021, EF023, ENF004, REC03, REC04, REC14

```mermaid
sequenceDiagram
    actor U as Utilisateur
    participant V as CatalogPage
    participant VM as CatalogViewModel
    participant C as CatalogService
    participant K as ICacheStore
    participant API as API
    participant RT as IRealtimeClient
    V->>VM: OnAppearingAsync (abonnement QuoteUpdated)
    VM->>C: GetCardsAsync(page 1)
    C->>K: lecture du cache (isolé par compte)
    C->>API: GET /cards?search&brand&model&rarity&sort&page
    alt succès
        API-->>C: liste → VM.Cards, état Content (ou Empty)
    else réseau / 5xx
        VM-->>V: état Offline / Error + action « Réessayer »
    end
    U->>V: saisie de recherche
    VM->>VM: temporisation 400 ms (nouvelle frappe → annule l'attente)
    VM->>C: GetCardsAsync (requête précédente annulée par jeton)
    loop défilement
        V->>VM: LoadMoreCommand
        VM->>C: page n+1 (dédoublonnage, reprise possible après erreur)
    end
    RT-->>VM: quote.updated (cardId, price, timestamp)
    alt horodatage ≥ dernier connu
        VM->>VM: appliquer sur le fil d'interface, carte « en direct »
    else événement plus ancien
        VM->>VM: ignorer (désordre)
    end
    RT-->>VM: état Reconnecting → cartes marquées « dernière valeur »
    RT-->>VM: Reconnected
    VM->>C: GetCardsAsync (resynchronisation REST avant de reprendre)
    V->>VM: OnDisappearing → désabonnement
```

### 5.3 Achat ou réservation — EF030–EF036, RM004–RM006, REC05–REC08

```mermaid
sequenceDiagram
    actor U as Utilisateur
    participant V as CardDetailPage
    participant VM as CardDetailViewModel
    participant M as MarketService
    participant API as API
    participant P as PortfolioService
    U->>V: Acheter
    V->>VM: BuyCommand(offre)
    VM->>VM: offre achetable ? (sinon recharger les offres)
    VM->>U: récapitulatif (carte, prix) — Confirmer ?
    alt refus
        VM-->>V: rien n'est envoyé
    else confirmation
        VM->>VM: clé d'idempotence = GetOrCreate("buy:{offre}") · commande neutralisée (EF035)
        VM->>M: BuyAsync(offre, clé)
        M->>API: POST /orders/buy + Idempotency-Key
        alt 200 + statut final positif + identifiant (RM005)
            API-->>VM: reçu → alerte « Achat confirmé », clé libérée
            VM->>P: relire portefeuille et offres
        else statut non final / sans identifiant
            API-->>VM: reçu → « résultat non confirmé », jamais présenté comme réussi
        else 409 offre indisponible / prix modifié
            API-->>VM: erreur métier → message + action « Actualiser », offres relues
        else 422/400 solde insuffisant
            API-->>VM: erreur métier → « Solde insuffisant — choisir une offre moins chère »
        else réseau / délai / 5xx (résultat inconnu)
            VM->>VM: clé CONSERVÉE, état serveur relu
            opt l'utilisateur relance
                VM->>M: BuyAsync(même clé) → pas de seconde transaction (RM006)
            end
        end
    end
    Note over VM,API: Réservation : même schéma (POST /offers/{id}/reservations, clé « reserve:{offre} »), compte à rebours à la seconde ;<br/>à l'échéance l'action disparaît et l'offre est relue avant toute confirmation (RM004).
```

### 5.4 Ordre automatique — EF040–EF044, RM007, RM008, REC09, REC10

```mermaid
sequenceDiagram
    actor U as Utilisateur
    participant V as OrderEditorPage / OrdersPage
    participant VM as OrderEditorViewModel / OrdersViewModel
    participant O as OrderService
    participant API as API
    participant ENG as Moteur serveur
    participant RT as Temps réel
    U->>V: seuil, quantité, expiration
    V->>VM: SubmitCommand
    VM->>VM: valider (seuil décimal > 0, quantité entière ≥ 1, expiration ≥ 1 j, exemplaire libre pour une vente)
    alt saisie invalide
        VM-->>V: message de validation, aucun envoi
    else valide
        VM->>O: CreateAsync(ordre, clé d'idempotence)
        O->>API: POST /conditional-orders
        API-->>VM: 201 → « Ordre créé », retour à la fiche
    end
    Note over ENG: Attente côté serveur — l'application peut être fermée (RM008)
    ENG->>ENG: seuil franchi → exécution
    ENG-->>RT: order.executed (orderId, transactionId, status)
    RT-->>VM: OrderExecuted → liste relue, bandeau d'information, portefeuille/activité rafraîchis
    alt expiration
        ENG-->>VM: ordre « expiré » à la prochaine lecture
    end
    U->>V: Annuler un ordre
    VM->>U: confirmation (UX006)
    VM->>O: CancelAsync
    alt exécuté entre-temps (conflit)
        API-->>VM: 409
        VM->>O: GetOrdersAsync (état final)
        VM-->>U: « L'ordre a déjà été exécuté » — jamais « annulé »
    else annulé
        API-->>VM: 204 → « Ordre annulé »
    end
```

### 5.5 Offrir une carte — EF060–EF062, RM003, RM009, REC12, REC13

```mermaid
sequenceDiagram
    actor U as Utilisateur
    participant V as CardDetailPage / GiftPage
    participant VM as CardDetailViewModel / GiftViewModel
    participant P as PortfolioService
    participant G as GiftService
    participant API as API
    participant N as Notification (bénéficiaire)
    U->>V: Offrir
    VM->>P: GetPortfolioAsync (exemplaires de la carte)
    alt aucun exemplaire libre (tous engagés)
        VM-->>U: « déjà engagé dans une vente, une réservation ou un ordre » — action impossible
    else au moins un exemplaire libre
        VM->>V: ouvrir GiftPage(copyId, nom de la carte)
        U->>V: pseudonyme du bénéficiaire
        VM->>VM: bénéficiaire requis, différent de soi-même
        VM->>U: confirmation nommant la carte et le bénéficiaire
        VM->>G: GiftAsync(exemplaire, bénéficiaire, clé)
        G->>API: POST /gifts
        alt succès
            API-->>VM: reçu → « offert à … », retour, portefeuille relu
            API-->>N: gift.received (côté bénéficiaire)
        else bénéficiaire inconnu (404)
            API-->>VM: « Bénéficiaire introuvable » + « Vérifier l'identifiant »
        else exemplaire engagé (409)
            API-->>VM: « Conflit de propriété » + « Actualiser le portefeuille »
        end
    end
```

---

## 6. Diagrammes d'états

*Légende : `[garde]` conditionne la transition ; l'action suit « / ». Les états de l'offre, de l'ordre et de la connexion correspondent respectivement à `OfferStatus`, `ConditionalOrderStatus` et `RealtimeState` (`Models/Models.cs`).*

### 6.1 Offre et réservation — EF024, EF032, EF033, RM004

```mermaid
stateDiagram-v2
    [*] --> Brouillon
    Brouillon --> Active : publication acceptée [prix valide, exemplaire libre]
    Active --> Reservee : reservation.updated(active) / compte à rebours
    Reservee --> Active : réservation annulée ou expirée / relire l'offre (RM004)
    Reservee --> Vendue : achat par le réservataire [statut final + id transaction]
    Active --> Vendue : achat immédiat [statut final + id transaction]
    Active --> Retiree : retrait par le vendeur [état le permet]
    Reservee --> Retiree : retrait [serveur l'autorise]
    Active --> Expiree : échéance de l'offre
    Vendue --> [*]
    Retiree --> [*]
    Expiree --> [*]
```

États de la réservation : *demandée → active → confirmée | annulée | expirée | rejetée* ; côté client, `reservation.updated` avec un statut inactif (annulée/expirée/rejetée) déclenche la relecture de l'offre (`StatusParser.IsInactiveReservation`).

### 6.2 Ordre conditionnel — EF042, EF043, RM007

```mermaid
stateDiagram-v2
    [*] --> Actif : création acceptée [seuil, quantité, expiration valides]
    Actif --> EnCoursExecution : seuil franchi (serveur)
    EnCoursExecution --> Execute : exécution réussie / order.executed
    EnCoursExecution --> Rejete : refus serveur (solde, propriété)
    Actif --> Annule : annulation [CanModify = vrai, confirmation]
    Actif --> Expire : échéance atteinte
    Actif --> Actif : modification du seuil [CanModify = vrai]
    EnCoursExecution --> Execute : annulation concurrente refusée → état final relu (REC10)
    Execute --> [*]
    Annule --> [*]
    Expire --> [*]
    Rejete --> [*]
```

### 6.3 Connexion temps réel — EF023, ENF010, section 7.2

```mermaid
stateDiagram-v2
    [*] --> Deconnecte
    Deconnecte --> Connexion : StartAsync [session valide, écran de données affiché]
    Connexion --> Connecte : connexion établie / lever Reconnected → resynchronisation REST
    Connexion --> Reconnexion : échec [tentative < ∞]
    Connecte --> Reconnexion : perte du flux / cours marqués « dernière valeur »
    Reconnexion --> Connecte : succès / resynchronisation REST puis reprise des événements
    Reconnexion --> Reconnexion : échec / attente 1-2-5-10-20-30 s + gigue
    Connecte --> Arrete : application en arrière-plan, déconnexion ou expiration (ENF010)
    Reconnexion --> Arrete : idem
    Arrete --> Connexion : retour au premier plan [session valide]
    Arrete --> Deconnecte : fin de session
```

---

## 7. Diagramme d'activité — parcours transactionnel complet (achat)

**Exigences : EF030, EF035, EF036, RM004–RM006.** *Légende : losange = décision ; chemins d'échec en dernière colonne.*

```mermaid
flowchart TD
    A([Sélection d'une offre]) --> B{Offre achetable ?<br/>non mienne · non expirée · active ou réservée par moi}
    B -- non --> B1[Recharger les offres] --> Z
    B -- oui --> C[Afficher le récapitulatif]
    C --> D{Confirmé ?}
    D -- non --> Z
    D -- oui --> E[Neutraliser la commande · obtenir la clé d'idempotence]
    E --> F[POST /orders/buy]
    F --> G{Réponse}
    G -- "200 · statut final positif · identifiant" --> H[Afficher le reçu · libérer la clé]
    G -- "200 · statut non final ou sans identifiant" --> I[« Non confirmé » · relire l'état]
    G -- "409 / 422 / 400 (erreur métier)" --> J[Message + action de reprise · libérer la clé · relire les offres]
    G -- "réseau · délai · 5xx" --> K[Conserver la clé · relire l'état serveur]
    K --> L{Relance par l'utilisateur ?}
    L -- oui --> F
    L -- non --> Z
    H --> M[Resynchroniser offres et portefeuille]
    I --> M
    J --> Z
    M --> Z([Écran cohérent])
```

---

## 8. Diagramme de déploiement

**Exigences : section 12, ENF005.** *Légende : les cadres rouges (pointillés) sont des frontières de confiance ; tout ce qui vient du réseau est considéré non fiable.*

```mermaid
flowchart LR
    subgraph DEV["Appareil Android (frontière de confiance 1)"]
        direction TB
        APK[Application APCommun<br/>.NET MAUI]
        KS[(Android Keystore<br/>jetons + profil minimal)]
        MEM[(Mémoire du processus<br/>cache par compte)]
        APK --- KS
        APK --- MEM
    end
    subgraph NETW["Réseau public — non fiable"]
        TLS{{TLS 1.2+}}
    end
    subgraph SERV["Serveur fourni (frontière 2)"]
        REST[API REST HTTPS<br/>api-cartes-g4.fldsio.com]
        SIG[Hub SignalR<br/>/hubs/market]
        DB[(Base serveur)]
    end
    APK -- "HTTPS · JSON · Bearer · Idempotency-Key · X-Correlation-Id" --> TLS --> REST
    SIG -- "WebSockets / SSE sur TLS" --> TLS --> APK
    REST --- DB
    SIG --- DB
    style DEV stroke:#b00,stroke-dasharray: 5 5
    style SERV stroke:#b00,stroke-dasharray: 5 5
```

Dépendances externes : aucune bibliothèque tierce côté serveur ; côté client : `CommunityToolkit.Mvvm`, `Microsoft.AspNetCore.SignalR.Client`, `Microsoft.Extensions.Logging`.

---

## 9. Contrats d'interfaces principales (substitution du serveur réel)

Définis dans `APCommun/Services/Abstractions/Abstractions.cs` : `IApiClient`, `ISessionManager`, `ISecureStore`, `ICacheStore`, `IRealtimeClient`, `IClock`,
`IUiDispatcher`, `ITicker`, `IConnectivityMonitor`, `INavigationService`, `IDialogService`, ainsi que `IAuthService`, `ICatalogService`, `IMarketService`,
`IPortfolioService`, `IOrderService`, `IGiftService`, `INotificationService`. Les tests remplacent chacun par un double (`APCommun.Tests/Support`).
