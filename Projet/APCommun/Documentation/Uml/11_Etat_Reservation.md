# Diagramme d'états — Réservation

Version du projet : 1.3 (version commune unique) — Exigences : RM004, EF033, EF034, REC08. Fichier : `11_Etat_Reservation.drawio`. Chaque transition est notée « événement [garde] / résultat ».

| De | Vers | Événement | Garde | Résultat |
|---|---|---|---|---|
| (initial) | Demandée | réserver | offre affichée | `POST /offers/{id}/reservations` |
| Demandée | Active | réponse du serveur | offre réservable | expiration fixée (5 min) |
| Demandée | Rejetée | refus du serveur (409) | offre déjà réservée ou vendue | « Offre indisponible » |
| Active | Active (transition interne) | chaque seconde | — | compte à rebours (`ReservationsViewModel.Tick`) |
| Active | Confirmée | confirmer | avant l'expiration, achat validé | achat réalisé |
| Active | Annulée | annuler | annulation utilisateur | `DELETE /reservations/{id}`, état resynchronisé |
| Active | Expirée | expiration (horloge ou `reservation.updated`) | durée dépassée | confirmation retirée, état relu (RM004) |

Tests : `Une_reservation_en_cours_affiche_le_temps_restant`, `Une_reservation_depassee_est_expiree`, `Une_reservation_annulee_n_est_plus_active`, `EF033_reservation_confirmee`, `Reservation_updated`.
