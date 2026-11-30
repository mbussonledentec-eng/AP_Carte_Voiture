# Diagramme de séquence - Catalogue et cours en temps réel

## Objectif

Ce diagramme décrit le chargement du catalogue ainsi que la mise à jour des cours reçus en temps réel.

## Participants

- Utilisateur
- CataloguePage
- CatalogueViewModel
- CardService
- API REST
- Client Temps Réel

## Scénario nominal

1. Ouverture du catalogue.
2. Chargement des cartes depuis l'API.
3. Affichage des résultats.
4. Réception d'un événement quote.updated.
5. Mise à jour automatique du prix affiché.

## Cas alternatifs

- Erreur réseau.
- Recherche annulée.
- Reconnexion du flux temps réel.