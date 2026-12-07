# Diagramme d'états — Transaction d'achat

Version du projet : 1.2 (version remise) — Exigences : §8.2, RM005, RM006, EF035, EF036, REC05, REC06. Fichier : `16_Etat_Transaction.drawio`. Chaque transition est notée « événement [garde] / résultat ».

Diagramme complémentaire : le §8.2 demande d'étudier les états d'une transaction (demandée, en traitement, réussie, échouée, état inconnu à vérifier).

| De | Vers | Événement | Garde | Résultat |
|---|---|---|---|---|
| (initial) | Demandée | choisir une offre | — | récapitulatif affiché |
| Demandée | En traitement | confirmer | contrôles locaux OK, offre relue | `POST /orders/buy` + `Idempotency-Key`, bouton neutralisé |
| En traitement | Réussie | réponse | statut final positif + identifiant de transaction | reçu, solde relu (RM005) |
| En traitement | Échouée | réponse 4xx ou statut négatif | refus définitif | message traduit ; nouvelle clé au prochain essai (EF036) |
| En traitement | État inconnu à vérifier | délai dépassé, réseau coupé, 5xx, statut absent ou en attente | pas de réponse exploitable | clé conservée |
| État inconnu à vérifier | Réussie | historique relu (`VerifierAchatAsync`) | achat retrouvé | reçu affiché, pas de nouvel essai (§7.3) |
| État inconnu à vérifier | En traitement | Réessayer | achat non retrouvé, même clé d'idempotence | une seule transaction logique (RM006) |

**§7.3** : le contrat ne fournit pas de route pour interroger le statut d'une transaction par sa clé ; l'application relit donc l'historique (`GET /transactions`) avant de proposer un nouvel essai.

Code : `AchatViewModel.ConfirmerAchatAsync` (champ `cleAchat`), `ServiceApi.AcheterAsync`, `ServiceApi.EnvoyerAsync`. Tests : `RM006_resultat_inconnu_le_nouvel_essai_garde_la_meme_cle`, `Section7_3_resultat_inconnu_mais_achat_retrouve_dans_l_historique`, `RM005_statut_absent_pas_de_recu`, `Refus_definitif_4xx_la_prochaine_tentative_a_une_nouvelle_cle`, `RM005_statut_negatif_ou_non_final_pas_de_recu`.
