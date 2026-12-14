# Diagramme de séquence — Ordre automatique

Version du projet : 1.3 (version commune unique) — Exigences : EF040 à EF044, RM007, RM008, UX006, REC09, REC10. Fichier : `08_Sequence_Ordre_Automatique.drawio`.

## Participants
Utilisateur, OrdresPage, OrdresViewModel, ServiceApi (ordres), API REST, Moteur serveur, ITempsReel (SignalR).

## Scénarios
1. **Création** : `EnregistrerCommand` (seuil > 0, quantité de 1 à 99 pour un achat, expiration au plus tôt aujourd'hui, carte ou exemplaire choisi) → `CreerOrdreAsync(carte, copie, achat, seuil, expiration)` → `POST /conditional-orders` → ordre actif.
2. **Attente et déclenchement** (loop) : le moteur serveur surveille le cours ; seuil atteint → exécution et transaction, même application fermée (RM008).
3. **Exécution** (REC09) : événement `order.executed` → `OnOrdresModifies()` → `RecupererOrdresAsync()` ; le Garage relit aussi le portefeuille et une alerte s'affiche (EF044).
4. **Expiration, rejet** : pas d'événement dédié dans le contrat minimal ; le statut est relu par REST (chargement ou `Resynchronisation`) et affiché « Expiré » ou « Rejeté ».
5. **Annulation** : `OrdresViewModel.AnnulerOrdreAsync` → confirmation par `IDialogueService` (UX006) → `IOrdreService.AnnulerOrdreAsync(ordre)` → `DELETE /conditional-orders/{id}`.
6. **Annulation concurrente** (REC10) : le serveur répond `409` (ordre déjà exécuté) ; l'écran affiche « Cet ordre n'est plus annulable… », relit les ordres et montre « Exécuté », sans annoncer d'annulation.

## Tests
`EF040_ordre_d_achat_cree`, `EF040_seuil_invalide_refuse`, `EF041_ordre_de_vente_sur_un_exemplaire_possede`, `EF040_quantite_entre_1_et_99`, `EF043_annulation_acceptee`, `UX006_annulation_refusee_dans_le_recapitulatif`, `REC10_annuler_un_ordre_deja_execute_pas_de_faux_succes`, `REC09_EF044_ordre_execute_la_liste_est_relue`.
