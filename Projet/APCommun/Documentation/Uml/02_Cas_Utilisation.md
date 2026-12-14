# Diagramme de cas d'utilisation

Version du projet : 1.3 (version commune unique) — Exigences : EF001 à EF064 (voir le tableau). Fichier : `02_Cas_Utilisation.drawio`.

## Acteurs
| Acteur | Rôle (§3) |
|---|---|
| Visiteur | Découvrir le concept, s'inscrire, se connecter |
| Collectionneur | Consulter le catalogue et sa collection, suivre les cours |
| Vendeur | Mettre une carte sur le marché, modifier ou retirer une offre |
| Acheteur | Acheter, réserver, créer des ordres conditionnels |
| Donateur | Offrir une carte éligible |
| Moteur serveur (secondaire, hors périmètre) | Surveille le seuil et déclenche les ordres (RM008) |

Un même compte peut cumuler les profils Collectionneur, Vendeur, Acheteur et Donateur.

## Précondition commune
Tous les cas, sauf « S'inscrire », « Se connecter » et « Restaurer la session », exigent un utilisateur authentifié (EF001 à EF003).

## Cas d'utilisation et routes de l'API
| Cas d'utilisation | Route indicative (annexe A) | Exigences |
|---|---|---|
| S'inscrire | `POST /auth/register` (à confirmer avec le contrat) | EF001 |
| Se connecter | `POST /auth/login` | EF001, EF002 |
| Restaurer la session (extension de « Se connecter ») | `POST /auth/refresh` | EF003 |
| Se déconnecter | Aucun appel : les jetons et le cache privé sont supprimés sur l'appareil | EF004 |
| Consulter le catalogue | `GET /cards` | EF010, EF014 |
| Rechercher, filtrer et trier (extension de « Consulter le catalogue ») | filtrage local sur le catalogue chargé | EF011 à EF013 |
| Consulter la fiche d'une carte | `GET /cards/{id}` | EF020 |
| Suivre le cours en temps réel (inclus par la fiche) | `GET /cards/{id}/quotes`, `GET /cards/{id}/offers`, événement `quote.updated` | EF021 à EF024 |
| Consulter le portefeuille | `GET /portfolio` | EF050 à EF053 |
| Afficher la performance (inclus) | `GET /portfolio` | EF052, EF053 |
| Consulter l'historique | `GET /transactions` | EF062 |
| Consulter l'historique d'une carte (extension de « Consulter l'historique », depuis le Garage) | `GET /transactions` filtré par carte | EF054 |
| Consulter les notifications | `GET /notifications`, `PATCH /notifications/{id}/read` | EF063, EF064 |
| Mettre une carte en vente | `POST /offers` | EF031 |
| Modifier ou retirer une offre | `PATCH /offers/{id}`, `DELETE /offers/{id}` | EF032 |
| Acheter une carte | `POST /orders/buy` (+ `Idempotency-Key`) | EF030, EF035, EF036 |
| Réserver une offre | `POST /offers/{id}/reservations` | EF033 |
| Annuler une réservation | `DELETE /reservations/{id}` | EF034 |
| Créer un ordre automatique | `POST /conditional-orders` | EF040, EF041 |
| Valider seuil et expiration (inclus) | contrôle local avant l'envoi | EF040, EF041 |
| Modifier ou annuler un ordre | `PATCH` / `DELETE /conditional-orders/{id}` | EF042, EF043 |
| Offrir une carte | `POST /gifts` (+ `Idempotency-Key`) | EF060, EF061 |
| Vérifier l'éligibilité (inclus) | contrôle avant le transfert (carte non engagée) | EF061, RM003 |

## Relations
- « Restaurer la session » **étend** « Se connecter ».
- « Rechercher, filtrer et trier » **étend** « Consulter le catalogue ».
- « Consulter l'historique d'une carte » **étend** « Consulter l'historique » (ouvert depuis le Garage).
- « Consulter la fiche d'une carte » **inclut** « Suivre le cours en temps réel ».
- « Consulter le portefeuille » **inclut** « Afficher la performance ».
- « Créer un ordre automatique » **inclut** « Valider seuil et expiration ».
- « Offrir une carte » **inclut** « Vérifier l'éligibilité ».

Achat, vente (publication et modification d'une offre), annulation d'ordre, retrait d'une offre, cadeau et déconnexion passent par un récapitulatif de confirmation (UX006).
