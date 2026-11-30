# Diagramme de classes

## Objectif

Le diagramme de classes présente les entités principales du domaine métier ainsi que les relations entre elles.

Il a été construit à partir du modèle conceptuel minimal défini dans le cahier des charges.

## Classes principales

### Utilisateur
- Id
- Username
- DisplayName

### Portefeuille
- ValeurTotale
- Gain
- Perte

### CarteAutomobile
- Id
- Marque
- Modele
- Variante
- Annee
- Rarete
- Circulation

### Exemplaire
- Id
- Etat

### Offre
- Id
- Prix
- Statut
- DateCreation

### Réservation
- Id
- Expiration
- Statut

### OrdreConditionnel
- Id
- Type
- Seuil
- Quantite
- Expiration
- Statut

### Transaction
- Id
- Type
- Montant
- Date
- Statut

### Notification
- Id
- Type
- Message
- Date
- EtatLu

## Relations

- Un utilisateur possède un portefeuille.
- Un portefeuille contient plusieurs exemplaires.
- Un exemplaire référence une carte automobile.
- Un exemplaire peut être mis en vente.
- Une offre peut être réservée.
- Un utilisateur possède des transactions.
- Un utilisateur reçoit des notifications.
- Un utilisateur crée des ordres conditionnels.

## Résumé de Relation

- Utilisateur 1 ---- 1 Portefeuille

- Portefeuille 1 ---- * Exemplaire

- Exemplaire * ---- 1 CarteAutomobile

- Exemplaire 1 ---- 0..1 Offre

- Offre 1 ---- 0..1 Réservation

- Utilisateur 1 ---- * OrdreConditionnel

- Utilisateur 1 ---- * Notification

- Utilisateur 1 ---- * Transaction