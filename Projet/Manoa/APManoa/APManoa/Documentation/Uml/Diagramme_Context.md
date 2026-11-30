# Diagramme de contexte

## Objectif

Le diagramme de contexte présente les acteurs et systèmes externes qui interagissent avec l'application mobile.

Il permet de définir clairement la frontière du projet et les différents échanges réalisés entre l'utilisateur, l'application, les services de l'appareil et les services distants.

## Éléments représentés

### Utilisateur

Acteur principal utilisant l'application.

### Application Mobile Cartes Automobiles

Application développée en .NET MAUI.

### API REST

Service distant fournissant les données relatives aux utilisateurs, cartes, offres, réservations, transactions, portefeuille et notifications.

### Canal Temps Réel

Service permettant de recevoir les mises à jour de prix et de statut sans rechargement manuel.

### SecureStorage

Service de stockage sécurisé utilisé pour conserver les jetons d'authentification.

### Réseau HTTPS

Canal de communication sécurisé entre l'application et l'API.

## Conclusion

Ce diagramme permet d'identifier clairement les frontières du projet ainsi que les systèmes externes avec lesquels l'application interagit.