# Diagramme de composants

## Objectif

Le diagramme de composants présente l'architecture logicielle de l'application mobile.

L'application repose sur une architecture MVVM afin de séparer l'interface utilisateur, la logique de présentation et l'accès aux données.

## Composants

### Vue

Responsable de l'affichage des écrans et des interactions utilisateur.

### VueModel

Responsable de la logique de présentation, des commandes et de la gestion des états de l'interface.

### Model

Représente les objets métier utilisés par l'application.

### Services

Responsables des échanges avec les systèmes externes et de l'accès aux données.

### API REST

Fournit les données métier de l'application.

### Client Temps Réel

Permet la réception des évènements de mise à jour du marché.

### SecureStorage

Permet le stockage sécurisé des jetons d'authentification.

## Relations

- Les Vues utilisent les ViewModels.
- Les ViewModels utilisent les Services.
- Les Services utilisent les Models.
- Les Services communiquent avec l'API REST.
- Les Services utilisent le client Temps Réel.
- Les Services utilisent SecureStorage.

## Conclusion

Cette architecture respecte le modèle MVVM imposé par le cahier des charges et facilite la séparation des responsabilités, la maintenance et les tests.