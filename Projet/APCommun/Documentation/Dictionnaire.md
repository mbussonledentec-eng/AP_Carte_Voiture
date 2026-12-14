# Dictionnaire des données

Document de la section 9.3 du cahier des charges (dictionnaire des données) : type, nullabilité, unité, exemple et règle de validation des champs échangés avec l'API.

Version du projet : 1.3 (version commune unique) — Exigences concernées : §7.1, §8, RM011, RM012, annexe A.

## 1. Conventions générales

| Sujet | Règle | Exigence |
|---|---|---|
| Format d'échange | JSON sur HTTPS, lu avec Newtonsoft.Json | §7.1 |
| Montants | `decimal` (JSON lu avec `FloatParseHandling.Decimal`), jamais de flottant binaire | RM012 |
| Devise | Unité virtuelle fournie par l'API dans `currency`, affichée via `Affichage.Prix(montant, devise)` | RM012 |
| Dates | ISO 8601 en UTC reçues, affichées dans le fuseau de l'appareil | RM011 |
| Identifiants de carte | GUID (`Guid`) | — |
| Autres identifiants (offre, réservation, ordre, exemplaire, transaction) | Chaîne opaque (`string`) | — |
| Authentification | En-tête `Authorization: Bearer <jeton>` | EF001 |
| Idempotence | En-tête `Idempotency-Key: <valeur unique par intention>` sur toute création (POST) : achat, offre, réservation, ordre, cadeau ; conservée si le résultat est inconnu | RM006, EF035 |
| Nommage | Propriétés C# en français, champs JSON en anglais (mappés par `[JsonProperty]` ou lus par clé) | — |

Légende : **Null** = « Oui » si le champ peut être absent ou `null`. Les exemples sont fictifs.

## 2. Authentification et profil

### 2.1 Connexion (`POST /auth/login`) — requête

| Champ JSON | Champ C# | Type | Null | Exemple | Règle de validation |
|---|---|---|---|---|---|
| `username` | `NomUtilisateur` | string | Non | `"alice"` | Non vide (contrôle client, validation autoritaire serveur) |
| `password` | `MotDePasse` | string | Non | `"********"` | Non vide ; jamais journalisé ni stocké (EF002) |

### 2.2 Connexion — réponse (`AuthentificationReponse`)

| Champ JSON | Champ C# | Type | Null | Exemple | Règle |
|---|---|---|---|---|---|
| `accessToken` | `Jeton` | string | Non | `"eyJ…"` | Conservé dans le stockage sécurisé (clé `auth.access`), envoyé en Bearer |
| `refreshToken` | `JetonRenouvellement` | string | Non | `"d41d…"` | Stockage sécurisé (clé `auth.refresh`) ; renouvellement tenté une seule fois (REC15) |

### 2.3 Inscription (`POST /auth/register`) — requête

| Champ JSON | Type | Null | Exemple | Règle |
|---|---|---|---|---|
| `username` | string | Non | `"alice"` | Non vide ; unicité contrôlée par le serveur |
| `displayName` | string | Non | `"Alice M."` | Non vide |
| `password` | string | Non | `"********"` | Non vide ; jamais journalisé |

### 2.4 Profil du joueur (`GET /auth/me`) — classe `Moi`

| Champ JSON | Champ C# | Type | Null | Unité | Exemple | Règle |
|---|---|---|---|---|---|---|
| `id` | `Id` | string | Oui | — | `"u_01"` | Lecture seule |
| `username` | `Username` | string | Oui | — | `"alice"` | Identifiant utilisé pour offrir une carte |
| `displayName` (ou `name`) | `DisplayName` | string | Oui | — | `"Alice M."` | Affiché en en-tête |
| `balance` (ou `solde`, `credits`) | `Solde` | decimal | Oui | devise virtuelle | `1250.00` | Relu au plus une fois toutes les 5 s |

## 3. Carte et cours

### 3.1 Carte (`GET /cards`, `GET /cards/{id}`) — classe `Carte`

| Champ JSON | Champ C# | Type | Null | Unité / format | Exemple | Règle |
|---|---|---|---|---|---|---|
| `id` | `Id` | Guid | Non | — | `3f2a…` | Clé du dictionnaire `CartesConnues` |
| `brand` | `Marque` | string | Oui | — | `"Ferrari"` | Filtre et recherche (EF011, EF012) |
| `model` | `Modele` | string | Oui | — | `"250 GTO"` | Filtre et recherche |
| `variant` | `Variant` | string | Oui | — | `"Series II"` | Absent : affiché « — » |
| `year` | `Annee` | int | Oui | année | `1962` | Lecture seule |
| `rarity` | `Rarete` | string | Oui | niveau fourni par le serveur | `"legendary"` | Jamais déduite localement (RM002) ; sert au tri et au libellé |
| `circulation` | `Circulation` | int | Oui | exemplaires | `36` | Affiché tel quel |
| `imageUrl` | `ImageUrl` | string | Oui | URL | `"/img/gto.jpg"` | Absolue ou relative à l'API ; champ absent masqué (EF020) |
| `price` | `Prix` | decimal | Oui | devise virtuelle | `48500.00` | Prix de référence de la liste |
| `currency` | `Devise` | string | Oui | code | `"CR"` | Accompagne tout montant |
| `quote` | `Cours` | CoursCarte | Oui | — | voir 3.2 | Source officielle du cours (RM001) |

### 3.2 Cours (objet `quote`) — classe `CoursCarte`

| Champ JSON | Champ C# | Type | Null | Unité / format | Exemple | Règle |
|---|---|---|---|---|---|---|
| `price` | `Prix` | decimal | Non | devise virtuelle | `48500.00` | Jamais recalculé par le client (RM001) |
| `change` | `Variation` | decimal | Non | variation fournie par le serveur | `-1.25` | Affichée avec signe et icône ▲ ▼ (UX003) |
| `currency` | `Devise` | string | Oui | code | `"CR"` | — |
| `timestamp` | `Horodatage` | DateTimeOffset | Oui | UTC → heure locale | `2026-09-08T10:15:00Z` | Au-delà de 60 s : « Cours périmé » (EF023) |
| `version` | `Version` | long | Non | séquence | `1042` | Un événement de version inférieure est ignoré |

### 3.3 Fiche détaillée — classes `DetailCarte` et `PointCours`

| Champ C# | Source JSON | Type | Null | Exemple | Règle |
|---|---|---|---|---|---|
| `DetailCarte.PrixActuel` | `quote.price` | decimal | Oui | `48500.00` | Dernier cours connu |
| `DetailCarte.Variation` | `quote.change` | decimal | Oui | `-1.25` | Exprimée en % |
| `DetailCarte.MiseAJour` | `quote.timestamp` | DateTime | Oui | `2026-09-08T10:15:00Z` | Heure de dernière mise à jour |
| `DetailCarte.Historique` | `GET /cards/{id}/quotes?limit=500` | List<PointCours> | Non | — | Liste vide si absente ; la fiche n'affiche que les points de la période choisie (1 heure, 24 heures, 7 jours, 30 jours, tout) — EF022 |
| `DetailCarte.Offres` | `GET /cards/{id}/offers` | List<Offre> | Non | — | Liste vide si aucune offre |
| `PointCours.Date` | `date` (ou `timestamp`) | DateTime | Non | `2026-09-01` | Point du graphique |
| `PointCours.Prix` | `price` (ou `value`) | decimal | Non | `47900.00` | Point du graphique |

### 3.4 Pagination du catalogue

| Champ JSON | Type | Null | Exemple | Règle |
|---|---|---|---|---|
| `items` | tableau de cartes | Non | `[…]` | Absent ou invalide : erreur de lecture |
| `totalPages` | int | Non | `5` | Entier obligatoire ; pas de doublon entre pages (EF014) |
| `page` / `pageSize` (requête) | int | Non | `1` / `20` | Taille de page par défaut : 20 |

## 4. Offre de vente (`GET /cards/{id}/offers`, `POST /offers`) — classe `Offre`

| Champ JSON | Champ C# | Type | Null | Unité | Exemple | Règle |
|---|---|---|---|---|---|---|
| `id` | `Id` | string | Non | — | `"off_77"` | Identifie l'offre à acheter ou réserver |
| `price` (ou `amount`) | `Prix` | decimal | Non | devise virtuelle | `48000.00` | Relu juste avant l'achat |
| `quantity` | `Quantite` | int | Oui | exemplaires | `1` | Absent : « Offre disponible » |
| `currency` | `Devise` | string | Oui | code | `"CR"` | — |
| `expiresAt` | `ExpireLe` | DateTime | Oui | UTC → local | `2026-09-08T12:00:00Z` | Passée : `Expiree = true` |
| `seller` (objet ou nom) | `Vendeur`, `VendeurId`, `VendeurUsername` | string | Oui | — | `"Bob"` | Défaut « Vendeur anonyme » ; sert à masquer l'achat de sa propre offre |
| `card` | `CarteId`, `NomCarte` | Guid / string | Oui | — | — | Rattache l'offre à la carte |

### 4.1 Créer une offre (`POST /offers`) — requête

| Champ JSON | Type | Null | Exemple | Règle de validation |
|---|---|---|---|---|
| `copyId` | string | Non | `"cp_12"` | Exemplaire possédé et non engagé (RM003) |
| `price` | decimal | Non | `52000.00` | Saisie convertie par `Affichage.TryPrix` selon la culture de l'appareil ; refus si non numérique |

Modification : `PATCH /offers/{id}` avec `{ "price" }` ; retrait : `DELETE /offers/{id}`.

## 5. Achat immédiat

### 5.1 Requête (`POST /orders/buy`)

| Élément | Type | Null | Exemple | Règle |
|---|---|---|---|---|
| Corps `offerId` | string | Non | `"off_77"` | Offre relue juste avant l'envoi |
| En-tête `Idempotency-Key` | string | Non | `"b2c4…"` | Une clé par intention d'achat ; réutilisée en cas de relance (RM006, REC06) |

### 5.2 Reçu — classe `Recu`

| Champ C# | Source JSON | Type | Null | Exemple | Règle |
|---|---|---|---|---|---|
| `Reference` | `id` / `transactionId` | string | Non | `"tx_9001"` | Réussite seulement avec statut final positif et identifiant (RM005) |
| `NomCarte` | carte de l'offre | string | Non | `"Ferrari 250 GTO"` | — |
| `Vendeur` | vendeur de l'offre | string | Non | `"Bob"` | — |
| `Montant` | `price` / `amount` / `total` | decimal | Non | `48000.00` | Repli sur le prix de l'offre |
| `Devise` | `currency` | string | Oui | `"CR"` | — |
| `Date` | `createdAt` / `executedAt` | DateTime | Non | `2026-09-08T10:20:00Z` | Défaut : heure locale |
| `Statut` | `status` | string | Non | `"Confirmé"` | Statut final fourni par le serveur |

## 6. Réservation (`POST /offers/{id}/reservations`, `DELETE /reservations/{id}`)

Requête : `{ "durationMinutes": 5 }` (constante `DureeReservationMinutes`).

| Champ JSON | Champ C# | Type | Null | Exemple | Règle |
|---|---|---|---|---|---|
| `id` | `Id` | string | Non | `"res_5"` | — |
| `status` | `StatutBrut` | string | Non | `"active"` | Minuscules ; libellé et couleur dérivés |
| `expiresAt` | `ExpireLe` | DateTime | Oui | `2026-09-08T10:25:00Z` | Compte à rebours ; après expiration, relire l'état avant confirmation (RM004) |
| `price` | `Prix` | decimal | Non | `48000.00` | — |
| `currency` | `Devise` | string | Oui | `"CR"` | — |
| `card` / `cardName` | `NomCarte` | string | Non | `"Ferrari 250 GTO"` | Défaut « Carte » |
| (déduit) | `OffreId` | string | Non | `"off_77"` | Offre réservée |

Stockage local (limite connue : pas de route « mes réservations ») : clés `offreId`, `nomCarte`, `prix`, `devise`, `expireLe`, `statut`, dans l'entrée `reservations_locales_<compte>`, effacée à la déconnexion (EF004).

## 7. Ordre automatique (`/conditional-orders`) — classe `OrdreAuto`

### 7.1 Création (`POST /conditional-orders`) — requête

| Champ JSON | Type | Null | Exemple | Règle de validation |
|---|---|---|---|---|
| `type` | string | Non | achat ou vente (valeurs du contrat) | Achat : déclenché si cours ≤ seuil ; vente : cours ≥ seuil (EF040, EF041) |
| `cardId` | Guid | Non | `3f2a…` | Carte visée |
| `copyId` | string | Oui | `"cp_12"` | `null` pour un achat ; exemplaire possédé pour une vente |
| `threshold` | decimal | Non | `45000.00` | Saisie convertie par `Affichage.TryPrix` |
| `quantity` | int | Non | `3` | Achat : entier de 1 à 99 saisi par l'utilisateur ; vente : 1 |
| `expiresAt` | string ISO 8601 UTC | Non | `2026-09-30T21:59:59Z` | Fin du jour choisi (23:59:59 local) convertie en UTC |

Modification : `PATCH` avec `{ threshold, expiresAt }` uniquement ; annulation : `DELETE`.

### 7.2 Lecture

| Champ JSON | Champ C# | Type | Null | Exemple | Règle |
|---|---|---|---|---|---|
| `id` | `Id` | string | Non | `"ord_3"` | — |
| `type` (ou `side`) | `EstAchat` | bool (déduit) | Non | `true` | Libellé « Achat automatique » ou « Vente automatique » |
| `threshold` | `Seuil` | decimal | Non | `45000.00` | — |
| `currency` | `Devise` | string | Oui | `"CR"` | — |
| `expiresAt` | `ExpireLe` | DateTime | Oui | `2026-09-30T21:59:59Z` | — |
| `status` | `Statut` | string | Non | `"active"` | Actif, en cours, exécuté, annulé, expiré, rejeté ; modifiable seulement si actif (RM007) |
| `card` / `copyId` | `CarteId`, `CopieId`, `NomCarte` | Guid? / Guid? / string | Oui | — | — |

## 8. Portefeuille (`GET /portfolio`)

Classes `PositionPortefeuille` et `LigneGarage`.

| Champ JSON | Champ C# | Type | Null | Unité | Exemple | Règle |
|---|---|---|---|---|---|---|
| `id` (copyId) | `Id` | string | Non | — | `"cp_12"` | Identifiant d'exemplaire, requis pour vendre ou offrir |
| `card` | `Carte` | Carte | Non | — | voir 3.1 | — |
| `quantity` (ou `qty`, `count`) | `Quantite` | int | Non | exemplaires | `1` | Défaut 1 |
| `currentValue` (ou `value`, `marketValue`) | `ValeurActuelle` | decimal | Oui | devise virtuelle | `50100.00` | Montant serveur, sans recalcul (RM010) |
| `purchasePrice` (ou `acquisitionCost`) | `CoutAcquisition` | decimal | Oui | devise virtuelle | `48000.00` | Absent ou nul : « Coût inconnu » (EF052) |
| (calculé) | `Gain` | decimal | Oui | devise virtuelle | `2100.00` | ValeurActuelle − CoutAcquisition, `null` si coût absent |
| (calculé) | `GainPourcent` | decimal | Oui | % | `4.37` | `null` si coût nul ou absent ; affiché avec signe + ou − |

## 9. Historique, notifications et cadeau

### 9.1 Historique (`GET /transactions?page=1&pageSize=50`) — classe `LigneHistorique`

| Champ JSON | Champ C# | Type | Null | Exemple | Règle |
|---|---|---|---|---|---|
| `id` | `Id` | string | Non | `"tx_9001"` | — |
| `type` (ou `kind`, `side`) | `TypeBrut` | string | Non | `"buy"` | Libellé et icône dérivés (achat, vente, réservation, cadeau) |
| `card` / `cardName` | `NomCarte`, `CarteId` | string / Guid? | Oui | — | Défaut « Carte » |
| `createdAt` (ou `date`, `executedAt`) | `Date` | DateTime | Oui | `2026-09-08T10:20:00Z` | UTC → local |
| `status` (ou `state`) | `StatutBrut` | string | Non | `"completed"` | Libellé + couleur (UX003) |
| `price` (ou `amount`, `total`) | `Montant` | decimal | Oui | `48000.00` | Absent : « — » |
| `currency` | `Devise` | string | Oui | `"CR"` | — |

### 9.2 Notification (`GET /notifications`) — classe `NotificationApi`

| Champ JSON | Champ C# | Type | Null | Exemple | Règle |
|---|---|---|---|---|---|
| `id` | `Id` | string | Non | `"n_8"` | Marquage : `PATCH /notifications/{id}/read` (EF064) |
| `type` (ou `kind`) | `TypeBrut` | string | Non | `"order.executed"` | — |
| `message` (ou `title`, `text`) | `Message` | string | Non | `"Ordre exécuté"` | Défaut « Notification » ; contenu non fiable, jamais interprété |
| `createdAt` | `Date` | DateTime | Oui | `2026-09-08T10:30:00Z` | — |
| `read` (ou `isRead`, `readAt`) | `Lue` | bool | Non | `false` | `NonLue` = négation |

### 9.3 Cadeau (`POST /gifts`) — requête

| Élément | Type | Null | Exemple | Règle de validation |
|---|---|---|---|---|
| Corps `copyId` | string | Non | `"cp_12"` | Absent : erreur 400 locale ; carte non engagée (EF061, REC13) |
| Corps `recipientUsername` | string | Non | `"bob"` | Non vide (RM009) ; existence vérifiée par le serveur |
| En-tête `Idempotency-Key` | string | Non | `"7e19…"` | Obligatoire, une clé par intention |

## 10. Événements temps réel (hub `hubs/market`)

| Événement | Classe | Champ C# | Type | Null | Règle |
|---|---|---|---|---|---|
| `quote.updated` | `CoursRecu` | `CarteId` | Guid | Non | Écran concerné seulement |
| | | `Prix`, `Variation` | decimal | Non | Appliqués si `Version` supérieure |
| | | `Devise` | string | Oui | — |
| | | `Horodatage` | DateTimeOffset | Oui | Remet à zéro le délai de péremption |
| | | `Version` | long | Non | Ancien événement ignoré |
| `offer.updated` | `OffreModifiee` | `OffreId`, `Statut` | string | Non | Retire ou marque l'offre |
| | | `CarteId` | Guid | Non | — |
| | | `Prix` | decimal | Oui | — |
| | | `Version` | long | Non | — |
| `reservation.updated` | `ReservationModifiee` | `ReservationId`, `Statut` | string | Non | Met à jour le compte à rebours |
| | | `ExpireLe` | DateTimeOffset | Oui | — |
| `order.executed` | `OrdreExecute` | `OrdreId`, `Statut` | string | Non | Rafraîchit ordres, garage et alertes |
| | | `TransactionId` | string | Oui | — |
| | | `ExecuteLe` | DateTimeOffset | Oui | — |
| `gift.received` | `CadeauRecu` | `CadeauId` | string | Non | Alerte et rafraîchissement du garage |
| | | `CarteId` | Guid | Non | — |
| | | `Expediteur` | string | Oui | — |
| | | `RecuLe` | DateTimeOffset | Oui | — |

États du canal (`EtatTempsReel`) : déconnecté, connexion, connecté, reconnexion, arrêté. Les noms exacts des événements restent à confirmer avec le contrat de l'encadrant (variantes `QuoteUpdated` et `quoteUpdated` acceptées).

## 11. Erreurs

Format reçu (annexe A) : `{ "code": "OFFER_NOT_AVAILABLE", "message": "…", "correlationId": "…", "errors": [] }`, lu par `ServiceApi.CreerErreur`.

| Champ JSON | Champ C# (`ApiException`) | Type | Null | Exemple | Règle |
|---|---|---|---|---|---|
| (statut HTTP) | `Statut` | int | Non | `409` | 0 = pas de réponse |
| `code` (ou `errorCode`) | `Code` | string | Oui | `"OFFER_NOT_AVAILABLE"` | Code connu → titre, message et reprise de `CatalogueErreurs` |
| `message` (ou `error`, `detail`, `title`) | (message) | string | Oui | `"…"` | Jamais affiché pour un code connu ni pour une erreur 5xx |
| `correlationId` | `CorrelationId` | string | Oui | `"abc123"` | Sinon en-tête de la réponse, sinon `X-Correlation-Id` envoyé ; cité pour une erreur 5xx |
| `errors` | `Erreurs` | liste de textes | Oui | `{"price":["…"]}` | Liste ou objet « champ → messages », aplati |

Le message technique n'est jamais affiché tel quel : `ApiException.Traduire(statut, message)` le remplace par un texte de `Textes.resx` quand il n'y a pas de code connu.

| Statut / contenu | Message utilisateur | Action de reprise |
|---|---|---|
| 0 (pas de réseau) | Connexion impossible | Réessayer ; bandeau « Hors ligne » |
| 401 | Session expirée | Renouvellement une fois, sinon retour à la connexion |
| 402 ou « solde » / « insufficient » | Solde insuffisant | Choisir une offre moins chère |
| 403 | Action non autorisée | Aucune |
| 404 | Introuvable | Revenir à la liste |
| 400 ou 422 | Demande invalide | Corriger la saisie |
| 409 ou « reserved » / « sold » | Offre indisponible | Offres relues automatiquement |
| 410 ou « expire » | Offre expirée | Relire l'offre |
| 5xx | Erreur serveur | Réessayer plus tard |

## 11 bis. Données conservées sur l'appareil

| Donnée | Emplacement | Clé / fichier | Format | Effacement |
|---|---|---|---|---|
| Jetons | `ISecureStorage` | `auth.access`, `auth.refresh` | texte | Déconnexion |
| Réservations créées sur l'appareil | `IPreferences` | `reservations_locales_<compte>` | JSON | Déconnexion ; plus d'un jour après expiration |
| Dernière liste du catalogue | fichier du dossier cache (`IFileSystem.CacheDirectory`) | `catalogue_<compte>.json` | JSON (liste de `Carte`) | Remplacée à chaque chargement complet ; supprimée à la déconnexion |
| Thème choisi | préférences | thème | texte | Jamais (préférence d'affichage) |

## 12. Points à confirmer avec le contrat de l'encadrant

- Noms exacts des événements SignalR et de l'en-tête `Idempotency-Key`.
- Valeurs exactes de `rarity`, `type` et `status` (offre, réservation, ordre, transaction).
- Devise ou unité virtuelle, durée réelle des réservations, règles précises des ordres.
- Plusieurs champs sont lus avec des noms de secours (par exemple `price` ou `amount`) : à figer quand le Swagger sera définitif.
## 13. Conclusion

Ce dictionnaire constitue la référence des données manipulées par l'application APCommun.

Toute évolution du contrat API devra entraîner une mise à jour de ce document afin de maintenir la cohérence entre le modèle métier, les DTO, les services et les interfaces utilisateur.