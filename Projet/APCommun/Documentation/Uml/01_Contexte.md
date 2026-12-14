# Diagramme de contexte

Version du projet : 1.3 (version commune unique) — Exigences : §2, §2.3, RM001, ENF001. Fichier : `01_Contexte.drawio`.

## Objectif
Montrer la frontière du projet étudiant et les échanges avec le serveur fourni et avec les services de l'appareil.

## Éléments représentés
| Élément | Rôle | Périmètre |
|---|---|---|
| Utilisateur | Acteur principal | — |
| Application Cartes Automobiles (.NET MAUI) | Application à réaliser | Projet étudiant |
| SecureStorage | Stockage sécurisé des jetons (`auth.access`, `auth.refresh`) | Service de l'appareil |
| Appareil Android / iOS / Windows | Plateforme d'exécution (cibles du projet) | Appareil |
| API REST (`api-cartes-g4.fldsio.com`) | Comptes, catalogue, marché, transactions, cours | Serveur fourni, hors périmètre (§2.2) |
| Canal temps réel (SignalR) | Mises à jour de prix et de statut | Serveur fourni, hors périmètre |

Les échanges avec l'API passent en HTTPS (JSON) ; le canal temps réel diffuse les événements `quote.updated`, `offer.updated`, `reservation.updated`, `order.executed` et `gift.received`.

## Frontières
Cadre vert : périmètre du projet étudiant. Cadre rouge : serveur fourni, hors périmètre.
