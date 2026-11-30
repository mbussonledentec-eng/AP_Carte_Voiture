# Diagramme de séquence - Ordre automatique

## Objectif

Décrire la création et l'exécution d'un ordre conditionnel.

## Participants

- Utilisateur
- OrdersPage
- OrdersViewModel
- OrderService
- API REST
- Moteur serveur
- Client Temps Réel

## Scénario nominal

1. Création de l'ordre.
2. Validation et enregistrement.
3. Attente du seuil défini.
4. Déclenchement côté serveur.
5. Notification temps réel.
6. Mise à jour de l'application.

## Cas alternatifs

- Ordre expiré.
- Ordre annulé.
- Ordre rejeté.