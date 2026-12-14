# Diagramme d'états — Ordre conditionnel

Version du projet : 1.3 (version commune unique) — Exigences : RM007, RM008, EF042, EF043, UX006, REC09, REC10. Fichier : `12_Etat_Ordre_Conditionnel.drawio`. Chaque transition est notée « événement [garde] / résultat ».

| De | Vers | Événement | Garde | Résultat |
|---|---|---|---|---|
| (initial) | Actif | création | seuil > 0, expiration valide | `POST /conditional-orders` |
| Actif | Actif (transition interne) | modifier | ordre actif (RM007) | `PATCH` seuil et expiration |
| Actif | En cours d'exécution | seuil franchi | conditions atteintes | exécution lancée côté serveur (RM008) |
| En cours d'exécution | Exécuté | exécution terminée | transaction validée | `order.executed`, portefeuille relu |
| Actif | Annulé | annuler (confirmation UX006) | ordre actif (RM007) | `DELETE`, ordre annulé |
| Actif | Expiré | expiration | date limite atteinte | ordre expiré |
| Actif | Rejeté | rejet | ordre invalide | ordre rejeté |

**Annulation concurrente** (note sur le diagramme, REC10, EF043) : une annulation qui arrive après l'exécution reçoit un `409` ; l'écran relit l'état, affiche « Exécuté » et n'annonce pas d'annulation.

Tests : `EF042_les_six_etats_d_un_ordre_sont_distingues`, `REC10_annuler_un_ordre_deja_execute_pas_de_faux_succes`, `EF043_annulation_acceptee`.
