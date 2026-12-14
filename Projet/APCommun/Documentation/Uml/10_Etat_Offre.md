# Diagramme d'états — Offre de vente

Version du projet : 1.3 (version commune unique) — Exigences : RM003 à RM005, EF024, EF031 à EF033, UX006, §7.3. Fichier : `10_Etat_Offre.drawio`. Chaque transition est notée « événement [garde] / résultat ».

| De | Vers | Événement | Garde | Résultat |
|---|---|---|---|---|
| (initial) | Brouillon | ouvrir le formulaire de vente | carte possédée choisie | prix à saisir |
| Brouillon | Active | publier (récapitulatif UX006) | prix > 0, exemplaire possédé | `POST /offers` |
| Active | Active (transition interne) | modifier le prix | offre active | `PATCH /offers/{id}` |
| Active | Réservée | réserver | offre réservable | offre immobilisée |
| Active | Vendue | achat immédiat | statut final + identifiant de transaction (RM005) | propriété transférée |
| Réservée | Vendue | achat de la réservation | statut final + identifiant de transaction | propriété transférée |
| Réservée | Active | réservation expirée ou annulée | offre libérée par le serveur | offre relue (§7.3) |
| Active | Retirée | retirer (confirmation) | offre modifiable | `DELETE /offers/{id}` |
| Active | Expirée | expiration | date d'expiration atteinte | offre expirée |

Le serveur reste maître des états (§2.3) ; l'application les relit par REST ou par l'événement `offer.updated`. La transition Réservée → Active dépend de la règle serveur : elle est représentée comme la conséquence attendue du §7.3 (« recharger l'état de l'offre »).
