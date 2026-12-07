# Diagramme de séquence — Achat ou réservation

Version du projet : 1.2 (version remise) — Exigences : EF030, EF033, EF035, EF036, RM004 à RM006, UX006, REC05 à REC08. Fichier : `07_Sequence_Achat_Reservation.drawio`.

## Participants
Utilisateur, AchatPage (ouverte depuis CarteDetailPage par `AcheterCommand`), AchatViewModel, ServiceApi (achat), API REST, ServiceApi (solde, portefeuille).

## Scénarios
1. **Confirmation** : `Choisir(offre)` → étape « Confirmation » : récapitulatif carte, vendeur, prix, solde (UX006, EF030) ; avertissement si le cours est périmé.
2. **Achat** : `ConfirmerAchatCommand` (bouton neutralisé, EF035) → contrôles locaux (offre non expirée, pas sa propre offre, solde suffisant) → relecture de l'offre → `AcheterAsync(offre, carte, cleIdempotence)` → `POST /orders/buy` + `Idempotency-Key` → reçu seulement si statut final (liste blanche) + identifiant de transaction (RM005) → `ActualiserSoldeAsync()` ; le Garage relit `GET /portfolio` à son ouverture.
3. **Solde insuffisant** (402), **offre expirée** (410), **offre indisponible** (409) : `ApiException` traduite, message et action de reprise (EF036).
4. **Réservation** : `ReserverCommand` → `ReserverAsync(offre)` → `POST /offers/{id}/reservations` → étape « Réservation » avec expiration.
5. **Prix modifié / offre disparue** (§7.3, REC07) : l'offre est relue juste avant le paiement ; si elle a disparu ou changé de prix, rien n'est envoyé et le nouveau prix doit être confirmé.
6. **Réponse inconnue** (REC06, §7.3) : délai, réseau coupé, 5xx ou statut absent / en attente → `VerifierAchatAsync` relit `GET /transactions` ; si l'achat y figure, le reçu s'affiche ; sinon la nouvelle tentative réutilise la même `Idempotency-Key` : une seule transaction logique (RM006).

## Tests
`Achat_reussi_affiche_le_recu`, `Offre_vendue_entre_temps_pas_d_achat`, `Prix_change_entre_temps_l_utilisateur_doit_reconfirmer`, `RM006_resultat_inconnu_le_nouvel_essai_garde_la_meme_cle`, `EF036_solde_insuffisant_bloque_avant_l_envoi`, `RM005_sans_identifiant_de_transaction_pas_de_recu`, `Section7_3_resultat_inconnu_mais_achat_retrouve_dans_l_historique`, `EF033_reservation_confirmee`.
