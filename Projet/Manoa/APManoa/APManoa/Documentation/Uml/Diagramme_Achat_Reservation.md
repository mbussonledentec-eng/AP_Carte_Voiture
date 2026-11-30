# Diagramme de séquence - Achat ou réservation

## Objectif

Décrire le processus d'achat ou de réservation d'une carte puis la mise à jour du portefeuille.

## Participants

- Utilisateur
- DetailCardPage
- MarketViewModel
- MarketService
- API REST
- PortfolioService

## Scénario nominal

1. Sélection d'une offre.
2. Confirmation de l'achat.
3. Envoi de la demande à l'API.
4. Création de la transaction.
5. Rafraîchissement du portefeuille.
6. Affichage du résultat.

## Cas alternatifs

- Solde insuffisant.
- Offre expirée.
- Offre indisponible.
- Erreur réseau.