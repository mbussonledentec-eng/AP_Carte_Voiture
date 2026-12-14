# Diagramme de séquence — Offrir une carte

Version du projet : 1.3 (version commune unique) — Exigences : EF060, EF061, EF035, RM003, RM006, RM009, UX006, REC12, REC13. Fichier : `09_Sequence_Offrir_Carte.drawio`.

## Participants
Utilisateur, CadeauPage, CadeauViewModel, ServiceApi (activité), API REST, Notification.

## Scénarios
1. **Confirmation** : carte et bénéficiaire choisis → `DemanderConfirmationCommand` → contrôles locaux (carte choisie, bénéficiaire saisi, pas soi-même) → récapitulatif nommant la carte et `@bénéficiaire` (EF060, UX006).
2. **Transfert** : `ConfirmerCommand` → `OffrirCarteAsync(position, destinataire, cleIdempotence)` → `POST /gifts` + `Idempotency-Key` → `201` → `ChargerAsync()` relit le portefeuille : la carte en sort (REC12).
3. **Carte non éligible** (EF061, REC13) : carte en vente, réservée ou dans un ordre → `409` → « Cette carte est engagée… retirez l'offre ou l'ordre concerné ».
4. **Bénéficiaire inconnu** : `404` → « Bénéficiaire introuvable : vérifiez l'identifiant ».
5. **Réponse inconnue** : même clé d'idempotence à la nouvelle tentative : un seul transfert (RM006) ; après un refus (4xx), nouvelle clé.

## Tests
`EF060_UX006_recapitulatif_nomme_la_carte_et_le_beneficiaire`, `REC12_transfert_reussi`, `EF061_REC13_carte_engagee_refus_explique`, `Beneficiaire_inconnu`, `RM006_reponse_inconnue_meme_cle_au_nouvel_essai`.
