# Utilisateur

L'utilisateur est l'acteur principal de l'application. Il peut consulter les cartes, gérer sa collection, effectuer des transactions et interagir avec les différentes fonctionnalités proposées par le système.

---

## Se connecter

Permet à l'utilisateur d'accéder à son compte en saisissant son identifiant et son mot de passe.

```text
POST /auth/login
```

Le serveur vérifie les informations fournies et retourne les jetons nécessaires à l'authentification.

---

## Se déconnecter

Permet à l'utilisateur de quitter sa session et de supprimer les informations d'authentification stockées localement.

```text
POST /auth/refresh
```

La déconnexion est également accompagnée de la suppression des jetons enregistrés dans l'application.

---

## Consulter le catalogue

Permet à l'utilisateur d'afficher la liste des cartes automobiles disponibles.

```text
GET /cards
```

---

## Rechercher une carte

Permet à l'utilisateur de rechercher une carte spécifique à partir de critères comme la marque ou le modèle.

```text
GET /cards
```

La recherche est appliquée sur le catalogue retourné par l'API.

---

## Filtrer les cartes

Permet à l'utilisateur d'affiner les résultats du catalogue selon différents critères comme la marque, le modèle ou la rareté.

```text
GET /cards
```

---

## Consulter le détail d'une carte

Permet d'afficher les informations détaillées d'une carte automobile.

```text
GET /cards/{id}
```

L'utilisateur peut également consulter les cours et les offres associées à cette carte.

```text
GET /cards/{id}/quotes
GET /cards/{id}/offers
```

---

## Acheter une carte

Permet à l'utilisateur d'acquérir une carte proposée sur le marché.

```text
POST /orders/buy
```

L'achat n'est validé qu'après confirmation du serveur.

---

## Mettre une carte en vente

Permet à l'utilisateur de proposer une carte de sa collection sur le marché.

```text
POST /offers
PATCH /offers/{id}
DELETE /offers/{id}
```

L'utilisateur peut créer, modifier ou supprimer une offre.

---

## Réserver une offre

Permet à l'utilisateur de réserver temporairement une offre avant son achat.

```text
POST /offers/{id}/reservations
```

---

## Annuler une réservation

Permet à l'utilisateur de supprimer une réservation existante.

```text
DELETE /reservations/{id}
```

---

## Consulter son portefeuille

Permet d'afficher l'ensemble des cartes possédées par l'utilisateur ainsi que leur valeur.

```text
GET /portfolio
```

---

## Consulter ses transactions

Permet de consulter l'historique des achats, ventes et transferts réalisés.

```text
GET /transactions
```

---

## Créer un ordre automatique

Permet de créer un ordre d'achat ou de vente déclenché automatiquement selon un seuil défini.

```text
POST /conditional-orders
```

---

## Modifier un ordre automatique

Permet de modifier un ordre automatique existant.

```text
PATCH /conditional-orders/{id}
```

---

## Supprimer un ordre automatique

Permet de supprimer un ordre automatique.

```text
DELETE /conditional-orders/{id}
```

---

## Offrir une carte

Permet de transférer une carte à un autre utilisateur.

```text
POST /gifts
```

Le destinataire reçoit alors la propriété de la carte offerte.

---

## Consulter ses notifications

Permet d'afficher les notifications reçues par l'utilisateur.

```text
GET /notifications
```

---

## Marquer une notification comme lue

Permet d'indiquer qu'une notification a été consultée.

```text
PATCH /notifications/{id}/read
```