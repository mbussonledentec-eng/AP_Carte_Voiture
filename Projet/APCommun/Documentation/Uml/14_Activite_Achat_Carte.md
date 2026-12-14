# Diagramme d'activité — Achat d'une carte

Version du projet : 1.3 (version commune unique) — Exigences : EF021, EF023, EF024, EF030, EF035, EF036, RM005, RM006, UX006, §7.3, REC05 à REC07. Fichier : `14_Activite_Achat_Carte.drawio`.

## Déroulement (de la sélection à la synchronisation)
1. Consulter le Marché → ouvrir la fiche (cours en direct ou ⚠ périmé) → afficher les offres.
2. **Offre disponible ?** non → « Aucune offre disponible ».
3. Choisir une offre → récapitulatif (carte, vendeur, prix, solde).
4. **Confirmé ?** non → retour à la liste des offres.
5. **Contrôles locaux OK ?** (offre non expirée, pas sa propre offre, solde suffisant) non → erreur et action de reprise (EF036).
6. Relire l'offre juste avant de payer. **Même offre, même prix ?** non → conflit expliqué, nouvelle confirmation (REC07).
7. Envoyer `POST /orders/buy` + `Idempotency-Key`, bouton neutralisé (EF035).
8. **Réponse reçue ?** non (réseau coupé, délai, 5xx, statut en attente) → résultat inconnu : après 1 s, la même demande est renvoyée automatiquement avec la **même** clé ; le serveur rend le reçu exact de la première demande. Toujours sans réponse : la clé est gardée et « Réessayer » renvoie encore la même demande. L'historique n'est jamais lu pour deviner un achat (RM006, REC06, §7.3, DA-27).
9. **Statut final + identifiant de transaction ?** non → refus traduit ; la prochaine tentative aura une nouvelle clé (RM005).
10. Afficher le reçu → synchroniser : solde (`GET /auth/me`), garage (`GET /portfolio`), offre retirée (`offer.updated`).

Le diagramme d'états `16_Etat_Transaction` détaille les états de la transaction pendant ce parcours.
