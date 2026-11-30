# Diagramme de séquence - Offrir une carte

## Objectif

Décrire le transfert d'une carte à un autre utilisateur.

## Participants

- Utilisateur
- GiftPage
- GiftViewModel
- PortfolioService
- API REST
- Notification

## Scénario nominal

1. Sélection de la carte.
2. Sélection du bénéficiaire.
3. Confirmation.
4. Transfert via l'API.
5. Création d'une notification.
6. Validation du transfert.

## Cas alternatifs

- Carte non éligible.
- Bénéficiaire inconnu.
- Erreur serveur.