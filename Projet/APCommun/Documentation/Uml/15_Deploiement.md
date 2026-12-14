# Diagramme de déploiement

Version du projet : 1.3 (version commune unique) — Exigences : §12, EF002, ENF011. Fichier : `15_Deploiement.drawio`.

## Éléments
| Nœud | Contenu |
|---|---|
| Appareil Android / iOS / Windows | Application MAUI ; SecureStorage (Keychain iOS, Keystore Android) |
| Serveur d'API | API REST Cartes Automobiles |
| Canal temps réel | Hub SignalR / WebSocket |
| Serveur de base de données | Base de données |

## Communications
- HTTPS (REST / JSON) entre l'application et l'API.
- WSS (SignalR) pour les mises à jour du marché.
- TCP / SQL entre l'API et la base de données (accès uniquement depuis l'API).

## Frontières de confiance
1. Appareil ↔ services distants (HTTPS / WSS) : tout ce qui vient du réseau est traité comme non fiable.
2. API ↔ base de données : accès interne, jamais depuis l'application.
