# Dictionnaire des données

**Version 1.0.0.** Les champs ci-dessous sont ceux échangés avec l'API (contrat `openapi/v1.json`, annexe A du cahier des charges) et leur représentation dans le domaine.
*Légende : « Null » = nullable côté client ; **Validation locale** = confort utilisateur ; la validation autoritaire reste celle du serveur (section 12).
« À confirmer » = nom de champ de réponse non garanti par le contrat : le mappage (`ApiMapper`) accepte plusieurs noms.*

## Règles transversales

| Règle | Détail | Exigence |
|---|---|---|
| Montants | `decimal` (jamais `float`/`double`) ; devise = champ `currency` renvoyé par l'API (défaut d'affichage `CRD` si absent) | RM012 |
| Dates | Lues en UTC (`DateTimeOffset`), affichées dans le fuseau de l'appareil (`Formatters.LocalDateTime`) | RM011 |
| Identifiants | `Guid` (chaîne) ; les identifiants de transaction restent des `string` | — |
| Énumérations | Valeurs inconnues → `Unknown` avec le texte brut conservé (`RawStatus`) : jamais d'exception | ENF005 |
| Valorisation, cours, rareté | Fournis par le serveur, jamais recalculés | RM001, RM002, RM010 |

## Authentification

| Champ | Sens | Type | Null | Unité | Exemple | Validation locale |
|---|---|---|---|---|---|---|
| `username` | Identifiant de connexion | string | non | — | `alice` | Non vide ; espaces de bord ignorés |
| `password` | Mot de passe | string | non | — | *(jamais journalisé)* | Non vide ; effacé de l'écran après succès |
| `displayName` | Nom affiché (inscription) | string | non | — | `Alice` | Non vide en mode « Créer un compte » |
| `accessToken` (alias `token`, `jwt`, `access_token`) | Jeton d'accès | string | non | — | *(secret)* | Stocké **uniquement** dans le stockage sécurisé |
| `refreshToken` (alias `refresh_token`) | Jeton de renouvellement | string | oui | — | *(secret)* | Idem ; un seul renouvellement par 401 |
| `expiresAt` / `expiresIn` | Échéance du jeton | date UTC / secondes | oui | s | `3600` | — |

## Carte et cours

| Champ | Sens | Type | Null | Unité | Exemple | Validation |
|---|---|---|---|---|---|---|
| `id` (`cardId`) | Identifiant de carte | Guid | non | — | `00000000-…-0a` | Carte ignorée si absent |
| `brand` (`make`) | Marque | string | non | — | `Alpha` | Chaîne vide tolérée |
| `model` | Modèle | string | non | — | `A1` | — |
| `variant` (`version`) | Variante | string | oui | — | `GT` | Champ masqué si absent (EF020) |
| `year` | Année | int | oui | année | `2020` | Masqué si absent |
| `rarity` | Niveau de rareté fourni par le serveur | string | oui | — | `legendary` | Affiché en texte (`Formatters.Rarity`), jamais déduit (RM002) |
| `circulation` (`inCirculation`, `copiesInCirculation`) | Exemplaires en circulation | int | oui | exemplaires | `500` | Formaté avec la culture |
| `imageUrl` (`image`, `imageUri`) | Image | string (URL) | oui | — | `https://…` | Chargée telle quelle ; image absente = emplacement vide |
| `price` (`currentPrice`, `value`) | Cours courant | decimal | oui | devise | `1234.56` | « — » si absent |
| `change`, `changePercent` | Variation absolue / relative | decimal | oui | devise / % | `+2.00` / `+1.67` | Signe + symbole ▲▼■ + libellé (UX003) |
| `currency` | Devise ou unité virtuelle | string | oui | — | `CRD` | — |
| `updatedAt` / `timestamp` | Horodatage du cours | date UTC | oui | — | `2026-01-15T10:00:00Z` | Affiché avec le cours (RM001) |
| `version` / `sequence` | Version de l'événement de cours | long | oui | — | `42` | Sert à ignorer un événement plus ancien |

## Offre, réservation

| Champ | Sens | Type | Null | Exemple | Validation |
|---|---|---|---|---|---|
| `offer.id` | Identifiant d'offre | Guid | non | — | — |
| `offer.price` | Prix demandé | decimal | non | `120.00` | À la création/modification : nombre décimal > 0 (culture appareil puis invariante) |
| `offer.status` | État de l'offre | enum → `OfferStatus` (draft, active, reserved, sold, withdrawn, expired, unknown) | non | `active` | Inconnu → `Unknown` + texte brut |
| `offer.seller` / `sellerId` | Vendeur | string | oui | `vendeur` | Détermine `IsMine` (aucune action d'achat sur son offre) |
| `offer.copyId` | Exemplaire porté | Guid | oui | — | — |
| `offer.version` | Version | long | oui | `3` | Un événement plus ancien est ignoré |
| `reservation.id`, `expiresAt`, `status` | Réservation | Guid, date UTC, string | oui | — | Compte à rebours = `expiresAt − horloge` ; échéance atteinte ⇒ relecture avant confirmation (RM004) |
| `durationMinutes` (requête) | Durée de réservation demandée | int | non | `5` | Valeur de configuration `ReservationMinutes` (à confirmer avec l'encadrant) |

## Transaction

| Champ | Sens | Type | Null | Exemple | Validation |
|---|---|---|---|---|---|
| `transactionId` (`id`) | Identifiant | string | oui | `tx-1` | Condition de succès (RM005) |
| `status` | État | enum → `TransactionStatus` (requested, processing, succeeded, failed, unknown) | oui | `succeeded` | Réussite ⇔ statut final positif **et** identifiant |
| `amount`, `currency` | Montant | decimal, string | oui | `120.00 CRD` | Affiché tel que renvoyé |
| `type`, `date`, `counterparty`, `cardId/cardName` | Historique | string, date UTC, string, Guid/string | oui | `purchase` | Libellé de type traduit (Achat, Vente, Cadeau, Réservation) |
| En-tête `Idempotency-Key` | Clé d'idempotence | string (GUID sans tirets) | oui (écritures) | `3f2a…` | Une clé par intention, conservée tant que le résultat est inconnu (RM006) |
| En-tête `X-Correlation-Id` | Corrélation | string | non | `a1b2…` | Générée par le client, renvoyée par le serveur si disponible (ENF008) |

## Portefeuille

| Champ | Sens | Type | Null | Unité | Validation / règle |
|---|---|---|---|---|---|
| `totalValue`, `totalCost`, `gain`, `gainPercent` | Totaux fournis par le serveur | decimal | oui | devise / % | **Aucun recalcul** (RM010) ; coût nul ou absent ⇒ « Coût d'acquisition inconnu » et pourcentage « — » (EF052) |
| `positions[].quantity`, `acquisitionCost`, `currentValue`, `gain`, `gainPercent` | Position | int, decimal… | oui | — | idem |
| `positions[].copies[]` (`id`, `number`, `state`) | Exemplaires | Guid, string, string | oui | — | `IsEngaged` si l'état contient vente/réservation/ordre/verrou (RM003) |

## Ordre conditionnel

| Champ | Sens | Type | Null | Exemple | Validation locale |
|---|---|---|---|---|---|
| `type` | `buy` ou `sell` | string → `OrderSide` | non | `buy` | Achat : cours ≤ seuil ; vente : cours ≥ seuil |
| `threshold` | Seuil | decimal | non | `90.00` | Nombre > 0 |
| `quantity` | Quantité | int | non | `2` | Entier ≥ 1 (achat) ; 1 pour une vente (exemplaire précis) |
| `expiresAt` | Expiration | date UTC | oui | `2026-01-22T10:00:00Z` | Jours entiers ≥ 1, ou vide |
| `copyId` | Exemplaire (vente) | Guid | oui (achat) | — | Parmi les exemplaires possédés et libres uniquement (EF041) |
| `status` | État | enum → `ConditionalOrderStatus` | non | `active` | Libellé **et** symbole propres à chaque état (UX003) |
| `canModify` | Modifiable/annulable | bool | oui | `true` | Les boutons suivent cette valeur (RM007) |
| `executedAt`, `transactionId` | Résultat | date UTC, string | oui | — | Affichés pour un ordre exécuté |

## Cadeau et notification

| Champ | Sens | Type | Null | Validation |
|---|---|---|---|---|
| `copyId` | Exemplaire offert | Guid | non | Exemplaire libre uniquement (EF061) |
| `recipientUsername` | Pseudonyme du bénéficiaire | string | non | Non vide ; ≠ son propre identifiant ; existence vérifiée par le serveur |
| `notification.id`, `type`, `message`, `createdAt`, `isRead`, `transactionId` | Notification | Guid, string, string, date UTC, bool, string | oui | `isRead` mis à jour après appel de lecture réussi |

## Événements temps réel (annexe A)

| Événement | Données | Effet côté client |
|---|---|---|
| `quote.updated` | `cardId`, `price`, `change`, `currency`, `timestamp`, `version` | Mise à jour des écrans ; événement antérieur ignoré |
| `offer.updated` | `offerId`, `cardId`, `status`, `price`, `version` | Relecture des offres (état de référence) |
| `reservation.updated` | `reservationId`, `status`, `expiresAt` | Compte à rebours ou relecture si inactive |
| `order.executed` | `orderId`, `transactionId`, `status`, `executedAt` | Ordres, activité et portefeuille rafraîchis |
| `gift.received` | `giftId`, `cardId`, `sender`, `receivedAt` | Activité + portefeuille rafraîchis |

## Données conservées sur l'appareil

| Donnée | Emplacement | Finalité | Durée |
|---|---|---|---|
| Jetons, profil minimal | Stockage sécurisé (Keystore) | Session | Jusqu'à déconnexion/expiration |
| Catalogue, fiches, portefeuille lus | Mémoire du processus, clé de cache par compte | Affichage rapide, hors ligne limité | Durée du processus ; vidé à la déconnexion et au changement de compte |
| Clés d'idempotence en cours | Mémoire | Éviter le doublon d'une intention | Jusqu'au résultat connu |
