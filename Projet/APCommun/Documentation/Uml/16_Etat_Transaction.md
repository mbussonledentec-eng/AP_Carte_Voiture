# Diagramme d'états — Transaction d'achat

Version du projet : 1.3 (version commune unique) — Exigences : §8.2, RM005, RM006, EF035, EF036, REC05, REC06. Fichier : `16_Etat_Transaction.drawio`. Chaque transition est notée « événement [garde] / résultat ».

Diagramme complémentaire : le §8.2 demande d'étudier les états d'une transaction (demandée, en traitement, réussie, échouée, état inconnu à vérifier).

| De | Vers | Événement | Garde | Résultat |
|---|---|---|---|---|
| (initial) | Demandée | choisir une offre | — | récapitulatif affiché |
| Demandée | En traitement | confirmer | contrôles locaux OK, offre relue | `POST /orders/buy` + `Idempotency-Key`, bouton neutralisé |
| En traitement | Réussie | réponse | statut final positif + identifiant de transaction | reçu, solde relu (RM005) |
| En traitement | Échouée | réponse 4xx ou statut négatif | refus définitif | message traduit ; nouvelle clé au prochain essai (EF036) |
| En traitement | État inconnu à vérifier | délai dépassé, réseau coupé, 5xx, statut absent ou en attente | pas de réponse exploitable | clé conservée |
| État inconnu à vérifier | En traitement | rejeu automatique après 1 s, puis « Réessayer » | **même** clé d'idempotence | le serveur renvoie le résultat de la 1re demande : reçu exact de cette offre (RM006, DA-27) |
| État inconnu à vérifier | Échouée | refus reçu au rejeu (404, 409, 410) | une demande est restée sans réponse | message prudent « a peut-être abouti » : vérifier le garage ; nouvelle clé au prochain achat |

**§7.3 / DA-27** : le contrat ne fournit pas de route pour interroger le statut d'une transaction par sa clé. En version 1.3, l'application renvoie la **même** demande avec la **même** clé au lieu de chercher dans l'historique : un rapprochement par nom, prix et date pouvait confondre deux offres semblables. Hypothèse à confirmer avec l'encadrant : le serveur mémorise le résultat de chaque clé (RM006).

Code : `AchatViewModel.ConfirmerAchatAsync` et `AcheterAvecRejeuAsync` (champs `cleAchat`, `demandeSansReponse`), `ServiceApi.AcheterAsync`, `ServiceApi.ControlerStatutAchat`, `ServiceApi.EnvoyerAsync`. Tests : `DA27_reponse_perdue_rejouee_automatiquement_avec_la_meme_cle`, `DA27_toujours_sans_reponse_la_cle_est_gardee_pour_le_nouvel_essai`, `RM005_statut_absent_pas_de_recu`, `Refus_definitif_4xx_la_prochaine_tentative_a_une_nouvelle_cle`, `RM005_statut_negatif_ou_non_final_pas_de_recu`, `DA27_refus_apres_une_reponse_perdue_n_affirme_rien`, `DA27_deux_offres_semblables_achetees_coup_sur_coup_ne_sont_jamais_confondues`.
