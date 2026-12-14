# Diagramme de séquence — Catalogue et cours en temps réel

Version du projet : 1.3 (version commune unique) — Exigences : EF010 à EF015, EF021, EF023, ENF004, ENF010, REC02 à REC04, REC14. Fichier : `06_Sequence_Catalogue.drawio`.

## Participants
Utilisateur, CartePage, CarteListeViewModel, ServiceApi (catalogue), API REST, ITempsReel (SignalR), Cache (`CartesConnues` en mémoire et `ICacheCatalogue`, un fichier par compte).

## Scénarios
1. **Chargement** : `ChargerCartesCommand` → `RecupererPageCartesAsync(1)` → `GET /cards?page=1&pageSize=20`. La première page s'affiche tout de suite.
2. **Pagination** (loop) : `ChargerCartesAsync` lit les pages suivantes jusqu'à `totalPages`, sans doublon (EF014) ; à l'écran, `ChargerPlusCommand` ajoute le lot suivant de 20 cartes déjà chargées.
3. **Erreur réseau ou 5xx** (REC14) : le GET est d'abord rejoué jusqu'à 3 fois ; puis `ApiException` → message avec action de reprise ; les cartes déjà reçues restent affichées et le chargement reprend à la page interrompue ; si aucune carte n'est affichée, la dernière liste enregistrée est relue (« ⚠ Hors ligne ») ; le geste « tirer pour actualiser » (RefreshView) recharge sans doublon.
4. **Événement de prix** : `quote.updated` → `OnCoursMisAJour(cours)` ; un événement de version plus ancienne est ignoré ; le badge « ⚠ Périmé » est réévalué toutes les 10 s (EF023).
5. **Reconnexion** : temporisation 0, 2, 5, 10 s puis 30 s ; à la reconnexion, `OnResynchronisation()` relit les cours par `RecupererCartesAsync()` avant de reprendre les événements (§7.2).
6. **Recherche modifiée** : filtre **local** (`OnRechercheChanged → Appliquer()`), sans requête réseau ; il n'y a donc pas de requête de recherche à annuler (écart justifié dans le journal des décisions, DA-19).
7. **Écran quitté** : `Desactiver()` → désabonnement et `Cancel()` de la surveillance de fraîcheur et du chargement en cours (§7.1, ENF010).
8. **Cache** : les cartes lues sont mémorisées dans `CartesConnues` et, après un chargement complet, enregistrées dans un fichier propre au compte (`ICacheCatalogue`) ; les deux sont vidés à la déconnexion (EF004).

## Tests
`EF014_toutes_les_pages_sont_chargees_sans_doublon`, `EF012_filtres_combinables_et_reinitialisables`, `EF011_recherche_sur_marque_modele_rarete`, `EF013_tri_par_cours_rarete_et_nom`, `REC14_coupure_pendant_le_chargement_puis_reprise_sans_doublon`, `Section2_1_hors_ligne_le_catalogue_enregistre_est_affiche`, `EF004_le_cache_d_un_autre_compte_n_est_pas_lu`, `EF021_cours_mis_a_jour_dans_la_liste_puis_desabonnement`.
