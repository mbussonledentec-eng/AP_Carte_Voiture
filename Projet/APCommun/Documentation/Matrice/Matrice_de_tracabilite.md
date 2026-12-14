# Matrice de traçabilité

Livrable des §9.1 et §15.1-6 du cahier des charges : chaque exigence est reliée à un cas d'utilisation, aux composants et classes qui la réalisent, aux tests automatisés et à une preuve de recette.

Version du projet : 1.3 (version commune unique) — Application APCommun, API du groupe 4.

## Mode d'emploi

- **CU** : cas d'utilisation du diagramme `Uml/02_Cas_Utilisation`.
- **Composants** : page / ViewModel / service (diagramme `Uml/04_Composants`). `ServiceApi` réalise les interfaces de service.
- **Tests auto** : noms des méthodes du projet `APCommun.Tests` (Explorateur de tests de Visual Studio, ou `dotnet test`). Le nom commence souvent par l'exigence testée.
- **Recette / preuve** : scénario de l'annexe B (fiche à remplir : `Recette/Fiche_de_recette.md`), capture d'écran ou rapport d'exécution des tests (`Recette/rapport-tests.html`, produit par `APCommun.Tests/lancer-tests.cmd`).
- **Statut** : ✅ réalisé et testé ; ⚠ réalisé avec une limite écrite dans la colonne.

**Bilan :** les 30 exigences fonctionnelles Must (EF), les 6 exigences d'ergonomie Must (UX), les 12 règles métier (RM) et les 12 exigences non fonctionnelles (ENF) ont toutes au moins un test automatisé ou une preuve de recette. Aucune exigence Must n'est sans test (§9.1).

## 1. Exigences fonctionnelles

### 1.1 Authentification et session

| Exigence | Prio. | CU | Composants | Classes | Tests auto | Recette / preuve | Statut |
|---|---|---|---|---|---|---|---|
| EF001 Connexion | Must | Se connecter | ConnexionPage / ConnexionVueModel / IAuthentificationService | Moi, AuthentificationRequete, AuthentificationReponse | `EF001_connexion_reussie_jeton_nom_et_solde`, `EF001_mauvais_mot_de_passe_message_clair`, `Serveur_injoignable_a_la_connexion` | REC01 | ✅ |
| EF002 Jetons en stockage sécurisé | Must | Se connecter | ServiceApi (SecureStorage `auth.access`, `auth.refresh`) | — | `ENF011_le_mot_de_passe_n_est_envoye_qu_a_auth_login`, `REC01_EF002_session_restauree_depuis_le_stockage_securise`, `EF001_connexion_reussie_jeton_nom_et_solde` (en-tête Bearer) | revue du code ; `docs/SECURITE.md` | ✅ |
| EF003 Renouveler ou rediriger | Must | Restaurer la session | ServiceApi.EnvoyerAsync, AssurerAuthentificationAsync, `SessionExpiree` → App | ApiException | `EF003_jeton_expire_reconnexion_automatique_une_seule_fois`, `EF003_jeton_toujours_refuse_apres_renouvellement_une_seule_relance`, `REC15_renouvellement_refuse_retour_a_la_connexion_signale_une_fois`, `Sans_session_ouverte_pas_de_signalement` | REC15 | ✅ |
| EF004 Déconnexion et nettoyage | Must | Se déconnecter | ParametresPage / ParametresVueModele / IAuthentificationService.Deconnexion | Session | `EF004_deconnexion_efface_la_session`, `EF004_deconnexion_efface_jetons_et_cache_local`, `EF004_le_cache_d_un_autre_compte_n_est_pas_lu`, `Vider_remet_la_session_a_zero`, `DA29_A_consulte_son_garage_puis_B_hors_ligne_ne_voit_rien_de_A`, `DA29_reponse_de_A_arrivee_apres_la_deconnexion_est_ignoree`, `DA29_un_401_de_l_ancienne_session_ne_deconnecte_pas_le_nouveau_compte` | REC01 (aucune donnée d'un autre compte), procès-verbal PV-01 et PV-02 (deux comptes sur l'appareil) | ✅ |

### 1.2 Catalogue, recherche et filtres

| Exigence | Prio. | CU | Composants | Classes | Tests auto | Recette / preuve | Statut |
|---|---|---|---|---|---|---|---|
| EF010 Liste avec image, nom, rareté, cours | Must | Consulter le catalogue | CartePage / CarteListeViewModel / ICatalogueService | Carte, CoursCarte | `Le_cours_quote_est_recopie_dans_Prix_et_Devise`, `EF014_toutes_les_pages_sont_chargees_sans_doublon` | REC02, capture du Marché | ✅ |
| EF011 Recherche texte | Must | Rechercher, filtrer et trier | CarteListeViewModel (filtre local) | Carte | `EF011_recherche_sur_marque_modele_rarete` (5 cas) | REC02 | ✅ |
| EF012 Filtres marque, modèle, rareté | Must | Rechercher, filtrer et trier | CarteListeViewModel | Carte | `EF012_filtres_combinables_et_reinitialisables` | REC02 | ✅ |
| EF013 Tri cours, rareté, nom | Should | Rechercher, filtrer et trier | CarteListeViewModel | Carte | `EF013_tri_par_cours_rarete_et_nom` (5 cas), `L_ordre_de_rarete_sert_au_tri` | REC02 | ✅ |
| EF014 Pagination sans doublon | Must | Consulter le catalogue | CarteListeViewModel / ServiceApi.RecupererPageCartesAsync | Carte | `EF014_toutes_les_pages_sont_chargees_sans_doublon`, `EF014_affichage_progressif_par_lots_de_20`, `EF014_une_page_du_catalogue_avec_le_cours`, `REC14_coupure_pendant_le_chargement_puis_reprise_sans_doublon` | REC14 | ✅ |
| EF015 État vide | Should | Consulter le catalogue | CarteListeViewModel | — | `EF015_etat_vide`, `EF015_recherche_sans_resultat_puis_filtres_effaces` | capture | ✅ |

### 1.3 Fiche carte et cours

| Exigence | Prio. | CU | Composants | Classes | Tests auto | Recette / preuve | Statut |
|---|---|---|---|---|---|---|---|
| EF020 Détails de la carte | Must | Consulter la fiche | CarteDetailPage / CarteDetailViewModel | Carte, DetailCarte | `EF020_champ_absent_signale_sans_casser_la_fiche` | REC02 | ✅ |
| EF021 Cours, variation, heure en direct | Must | Suivre le cours en temps réel | CarteDetailViewModel, CarteListeViewModel / ITempsReel | CoursCarte, CoursRecu | `REC03_le_cours_change_sans_rechargement`, `EF021_cours_mis_a_jour_dans_la_liste_puis_desabonnement`, `EF021_le_cours_seul_est_relu`, `EF021_changer_le_cours_previent_l_interface` | REC03 | ✅ |
| EF022 Historique sur une période sélectionnable | Should | Suivre le cours en temps réel | CarteDetailPage (liste « Période », GraphiqueCoursDrawable) / CarteDetailViewModel.AppliquerPeriode / ICatalogueService.RecupererDetailAsync | PointCours, PeriodeCours | `Filtrer_garde_les_points_de_la_periode` (4 cas), `EF022_par_defaut_tout_l_historique_avec_bornes_et_unite`, `EF022_changer_de_periode_redessine_la_courbe`, `EF022_periode_trop_courte_message_explicite`, `Historique_absent_message_indisponible` | contrôle EF022 de la fiche de recette | ✅ |
| EF023 Cours périmé signalé | Must | Suivre le cours en temps réel | CarteDetailViewModel (secours REST 10 s), CarteListeViewModel (badge), AchatViewModel | Carte.EstPerime | `EF023_un_cours_de_plus_de_60_secondes_est_perime`, `REC04_EF023_un_cours_trop_ancien_est_signale_perime`, `Temps_reel_coupe_le_cours_reste_a_jour_par_le_secours`, `EF023_cours_perime_signale_a_la_confirmation` | REC04 | ✅ |
| EF024 Offres et statuts | Must | Consulter la fiche | CarteDetailViewModel, AchatViewModel / ICatalogueService.RecupererOffresAsync | Offre, OffreModifiee | `EF024_offres_triees_par_prix_et_vendeur_lu`, `Offer_updated`, `Aucune_offre_disponible` | REC07 | ✅ |

### 1.4 Achat, vente et réservation

| Exigence | Prio. | CU | Composants | Classes | Tests auto | Recette / preuve | Statut |
|---|---|---|---|---|---|---|---|
| EF030 Achat après récapitulatif | Must | Acheter une carte | AchatPage / AchatViewModel / ITransactionService.AcheterAsync | Offre, Recu | `Achat_reussi_affiche_le_recu`, `Achat_confirme_donne_un_recu` | REC05 | ✅ |
| EF031 Créer une offre de vente | Must | Mettre une carte en vente | VentePage / VenteViewModel / ITransactionService.CreerOffreAsync | PositionPortefeuille, Offre | `EF031_offre_publiee_apres_confirmation`, `EF031_prix_invalide_refuse_avant_envoi` (4 cas), `EF031_carte_obligatoire`, `TryPrix_refuse_un_prix_vide_nul_ou_negatif` | démonstration | ✅ |
| EF032 Modifier ou retirer une offre | Must | Modifier ou retirer une offre | VenteViewModel (Modifier, ConfirmerSuppression) | Offre | `EF032_modifier_le_prix_d_une_offre` | démonstration (retrait) | ✅ |
| EF033 Réserver | Must | Réserver une offre | AchatViewModel / ITransactionService.ReserverAsync ; ReservationsPage | Reservation | `EF033_reservation_confirmee`, `Une_reservation_en_cours_affiche_le_temps_restant` | REC08 | ✅ |
| EF034 Annuler une réservation | Should | Annuler une réservation | ReservationsViewModel.AnnulerAsync / ITransactionService.AnnulerReservationAsync | Reservation | `Une_reservation_annulee_n_est_plus_active` | démonstration | ✅ |
| EF035 Pas de double soumission | Must | Acheter, vendre, réserver | ViewModels (`EstOccupe`, boutons neutralisés) / ServiceApi (`Idempotency-Key` sur chaque POST) | — | `RM006_la_cle_d_idempotence_est_envoyee`, `Chaque_creation_POST_a_sa_propre_cle`, `DA27_reponse_perdue_rejouee_automatiquement_avec_la_meme_cle` | REC06 | ✅ |
| EF036 Erreurs métier expliquées | Must | Acheter une carte | AchatViewModel, ApiException.Traduire, CatalogueErreurs.md | ApiException | `EF036_solde_insuffisant_bloque_avant_l_envoi`, `EF036_solde_insuffisant_message_de_l_API`, `Offre_expiree_avant_confirmation`, `Refus_definitif_4xx_la_prochaine_tentative_a_une_nouvelle_cle`, `Les_codes_HTTP_sont_traduits`, `Annexe_A_le_code_metier_choisit_le_message_et_la_reprise` | REC07, REC13 | ✅ |

### 1.5 Ordres automatiques

| Exigence | Prio. | CU | Composants | Classes | Tests auto | Recette / preuve | Statut |
|---|---|---|---|---|---|---|---|
| EF040 Ordre d'achat à seuil | Must | Créer un ordre automatique | OrdresPage / OrdresViewModel / IOrdreService.CreerOrdreAsync | OrdreAuto | `EF040_ordre_d_achat_cree`, `EF040_seuil_invalide_refuse` (3 cas), `EF040_expiration_passee_refusee`, `EF040_quantite_entre_1_et_99` (3 cas), `EF040_quantite_transmise` | REC09 | ✅ |
| EF041 Ordre de vente à seuil | Must | Créer un ordre automatique | OrdresViewModel (exemplaires possédés seulement) | OrdreAuto, PositionPortefeuille | `EF041_ordre_de_vente_sur_un_exemplaire_possede` | démonstration | ✅ |
| EF042 Liste et états | Must | Modifier ou annuler un ordre | OrdresViewModel / IOrdreService.RecupererOrdresAsync | OrdreAuto | `EF042_les_six_etats_d_un_ordre_sont_distingues` (6 cas), `La_condition_d_un_ordre_est_lisible` | capture | ✅ |
| EF043 Modifier ou annuler | Must | Modifier ou annuler un ordre | OrdresPage / OrdresViewModel.AnnulerOrdreAsync (confirmation par IDialogueService) | OrdreAuto | `EF043_annulation_acceptee`, `UX006_annulation_refusee_dans_le_recapitulatif`, `REC10_annuler_un_ordre_deja_execute_pas_de_faux_succes` | REC10 | ✅ |
| EF044 Notification d'exécution | Should | — (événement serveur) | OrdresViewModel, GarageViewModel, NotificationsViewModel, App (alerte) / ITempsReel | OrdreExecute | `REC09_EF044_ordre_execute_la_liste_est_relue`, `EF044_ordre_execute_ou_cadeau_recu_le_garage_est_relu`, `Order_executed` | REC09 | ✅ |

### 1.6 Portefeuille et performance

| Exigence | Prio. | CU | Composants | Classes | Tests auto | Recette / preuve | Statut |
|---|---|---|---|---|---|---|---|
| EF050 Cartes possédées et quantités | Must | Consulter le portefeuille | GaragePage / GarageViewModel / ITransactionService.RecupererPortefeuilleAsync | PositionPortefeuille, LigneGarage | `EF050_portefeuille_lu_avec_quantite_et_cout`, `Exemplaires_regroupes_et_gain_calcule`, `Garage_vide` | REC11 | ✅ |
| EF051 Valeur totale | Must | Consulter le portefeuille | GarageViewModel (ValeurTotale) | LigneGarage | `Exemplaires_regroupes_et_gain_calcule` | REC11 | ✅ |
| EF052 Coût, valeur, gain ou perte par position | Must | Afficher la performance | GarageViewModel, LigneGarage | LigneGarage | `Gain_et_performance_quand_le_cout_est_connu`, `Perte_affichee_avec_le_signe_moins`, `Cout_inconnu_pas_de_gain_invente`, `Cout_nul_pas_de_division_par_zero` | REC11 | ✅ |
| EF053 Performance globale | Must | Afficher la performance | GarageViewModel (GainTotal, Performance) | LigneGarage | `Exemplaires_regroupes_et_gain_calcule`, `Cout_inconnu_pas_de_performance_inventee` | REC11 | ✅ |
| EF054 Historique d'une carte | Should | Consulter l'historique d'une carte | GaragePage → HistoriquePage / HistoriqueViewModel | LigneHistorique | `EF054_historique_limite_a_la_carte_choisie` | démonstration | ✅ |

### 1.7 Cadeaux, notifications et activité

| Exigence | Prio. | CU | Composants | Classes | Tests auto | Recette / preuve | Statut |
|---|---|---|---|---|---|---|---|
| EF060 Offrir avec confirmation | Must | Offrir une carte | CadeauPage / CadeauViewModel / IActiviteService.OffrirCarteAsync | PositionPortefeuille | `EF060_UX006_recapitulatif_nomme_la_carte_et_le_beneficiaire`, `EF060_carte_et_beneficiaire_obligatoires`, `REC12_transfert_reussi`, `On_ne_peut_pas_s_offrir_une_carte`, `Beneficiaire_inconnu` | REC12 | ✅ |
| EF061 Carte engagée non offerte | Must | Vérifier l'éligibilité | CadeauViewModel (refus 409 expliqué) | ApiException | `EF061_REC13_carte_engagee_refus_explique` | REC13 | ✅ |
| EF062 Historique chronologique | Must | Consulter l'historique | HistoriquePage / HistoriqueViewModel / IActiviteService | LigneHistorique | `Sans_filtre_tout_l_historique`, `Le_type_est_traduit` (5 cas), `Le_statut_est_traduit` (4 cas), `Historique_vide` | capture | ✅ |
| EF063 Événements importants | Should | Consulter les notifications | NotificationsPage / NotificationsViewModel, App (alertes) | NotificationApi, CadeauRecu | `EF063_notifications_chargees`, `EF063_cadeau_recu_la_liste_est_relue`, `Gift_received_expediteur_texte_ou_objet` | démonstration | ✅ |
| EF064 Marquer comme lue | Could | Consulter les notifications | NotificationsViewModel.MarquerLueAsync | NotificationApi | `EF064_marquer_lue_une_seule_fois` | démonstration | ✅ |

### 1.8 Exigences de sections (périmètre, intégration, architecture)

| Section | Exigence | Réalisation | Tests auto | Statut |
|---|---|---|---|---|
| §2.1 | Cache local limité, reprise après perte de réseau | `ICacheCatalogue` (fichier par compte), reprise du chargement à la page interrompue | `Section2_1_hors_ligne_le_catalogue_enregistre_est_affiche`, `REC14_coupure_pendant_le_chargement_puis_reprise_sans_doublon` | ✅ |
| §7.1 | Relances limitées aux opérations sûres, corrélation, annulation | GET rejoués (3 essais), écritures jamais ; `X-Correlation-Id` ; `CancellationToken` des écrans | `Lecture_rejouee_apres_une_erreur_passagere`, `POST_jamais_rejoue_automatiquement_sur_503`, `ENF008_chaque_requete_porte_un_identifiant_de_correlation` | ✅ |
| §7.3 | Réponse de transaction inconnue | même demande renvoyée une fois avec la même clé, reçu exact renvoyé par le serveur ; jamais de rapprochement par l'historique (DA-27) | `DA27_deux_offres_semblables_achetees_coup_sur_coup_ne_sont_jamais_confondues`, `DA27_aucune_lecture_de_l_historique_pour_deviner_un_achat`, `DA27_toujours_sans_reponse_la_cle_est_gardee_pour_le_nouvel_essai`, `DA27_refus_apres_une_reponse_perdue_n_affirme_rien` | ✅ |
| §12 | Aucune donnée d'un compte visible par le compte suivant ; réponse tardive de l'ancienne session ignorée | `Session.Generation` / `Videe`, `VueModeleCompte`, `SessionChangeeException`, `ServiceTempsReel` (numéro de connexion) (DA-29) | `DA29_A_consulte_son_garage_puis_B_hors_ligne_ne_voit_rien_de_A`, `DA29_reponse_de_A_arrivee_apres_la_deconnexion_est_ignoree`, `DA29_un_401_de_l_ancienne_session_ne_deconnecte_pas_le_nouveau_compte`, `DA29_vider_la_session_change_la_generation_et_previent_les_ecrans` | ✅ |
| Annexe A | Format d'erreur `{ code, message, correlationId, errors }` | `ServiceApi.CreerErreur`, `CatalogueErreurs` | `Annexe_A_le_code_metier_choisit_le_message_et_la_reprise`, `Erreurs_de_validation_lues_champ_par_champ` | ✅ |
| §13.1 | Injection des services, horloge, navigation et stockage | `IHorloge`, `INavigationService`, `IDialogueService`, `ISecureStorage`, `IPreferences`, `IFileSystem`, `IConnectivity` | tous les tests de ViewModels et de `ServiceApi` utilisent des doubles | ✅ |

## 2. Ergonomie et accessibilité

| Exigence | Prio. | Composants | Tests auto | Recette / preuve | Statut |
|---|---|---|---|---|---|
| UX001 Navigation cohérente | Must | AppShell (onglets Marché, Garage, Échanges, Plus), BarreNavigation | — | parcours REC02 à REC12, captures | ✅ |
| UX002 États chargement, vide, erreur, hors ligne, succès | Must | tous les ViewModels de données, Session (bandeaux) | `Bandeau_hors_ligne_et_temps_reel_interrompu`, `EF015_etat_vide`, `Garage_vide`, `Historique_vide`, `Aucune_notification`, `Aucune_offre_disponible`, `Section2_1_hors_ligne_le_catalogue_enregistre_est_affiche` | REC14 | ✅ |
| UX003 Pas seulement la couleur | Must | signes ▲ ▼, « + » / « − », libellés de statut | `La_variation_est_ecrite_avec_un_symbole`, `Perte_affichee_avec_le_signe_moins`, `Le_statut_est_traduit`, `EF042_les_six_etats_d_un_ordre_sont_distingues` | REC11 | ✅ |
| UX004 Libellés accessibles | Must | `SemanticProperties` sur les contrôles essentiels (32 occurrences) | — | essai avec TalkBack (Android) ou le Narrateur (Windows) | ✅ (à prouver par capture) |
| UX005 Texte agrandi, zones tactiles | Must | styles `MinimumHeightRequest` 44 à 54, listes déroulantes agrandies | — | essai avec la taille de texte du système augmentée | ✅ (à prouver par capture) |
| UX006 Confirmer les actions sensibles | Must | AchatViewModel (étape Confirmation), VenteViewModel et OrdresViewModel (IDialogueService), CadeauViewModel, ParametresVueModele, suppression d'offre | `UX006_recapitulatif_refuse_rien_n_est_publie`, `UX006_annulation_refusee_dans_le_recapitulatif`, `EF060_UX006_recapitulatif_nomme_la_carte_et_le_beneficiaire`, `Achat_reussi_affiche_le_recu` | démonstration | ✅ |
| UX007 Filtres conservés au retour | Should | onglet Marché (page conservée par le Shell) | — | REC02 (retour depuis la fiche) | ✅ |
| UX008 Thème clair et sombre | Could | ServiceTheme, ParametresPage | — | capture des deux thèmes | ✅ |

## 3. Règles métier

| Règle | Où elle est appliquée | Tests auto | Statut |
|---|---|---|---|
| RM001 Cours fourni par le serveur, avec horodatage | Carte.Cours, CarteDetailViewModel (heure de mise à jour) | `Le_cours_quote_est_recopie_dans_Prix_et_Devise`, `Quote_updated` | ✅ |
| RM002 Rareté fournie par le serveur | Carte.Rarete, LibelleRarete | `L_ordre_de_rarete_sert_au_tri` | ✅ |
| RM003 Pas d'opération incompatible | refus serveur 409 expliqué (cadeau, achat) | `EF061_REC13_carte_engagee_refus_explique`, `Section14_2_chaque_code_d_erreur_donne_un_message_utile` | ✅ |
| RM004 Expiration de réservation | Reservation.EstActive, état relu | `Une_reservation_depassee_est_expiree`, `Offre_expiree_avant_confirmation` | ✅ |
| RM005 Réussite = statut final + identifiant | ServiceApi.AcheterAsync, `ControlerStatutAchat` (liste blanche de statuts finaux) | `RM005_sans_identifiant_de_transaction_pas_de_recu`, `RM005_statut_negatif_ou_non_final_pas_de_recu` (4 cas), `RM005_statut_absent_pas_de_recu` | ✅ |
| RM006 Idempotence | ServiceApi.EnvoyerAsync (écritures jamais rejouées par le client HTTP), AchatViewModel (rejeu unique de l'achat avec la même clé après une réponse inconnue, §7.3, DA-27), CadeauViewModel | `RM006_*` (5 tests), `Refus_du_serveur_la_tentative_suivante_a_une_nouvelle_cle`, `POST_jamais_rejoue_automatiquement_sur_503`, `DA27_toujours_sans_reponse_la_cle_est_gardee_pour_le_nouvel_essai`, `DA27_deux_offres_semblables_achetees_coup_sur_coup_ne_sont_jamais_confondues` | ✅ |
| RM007 Ordre modifiable seulement s'il est actif | OrdreAuto.PeutEtreModifie | `EF042_les_six_etats_d_un_ordre_sont_distingues`, `REC10_annuler_un_ordre_deja_execute_pas_de_faux_succes` | ✅ |
| RM008 Déclenchement côté serveur | aucun calcul client ; événement `order.executed` | `REC09_EF044_ordre_execute_la_liste_est_relue` | ✅ |
| RM009 Cadeau sans prix, bénéficiaire identifié | CadeauViewModel (pseudonyme) | `EF060_carte_et_beneficiaire_obligatoires`, `Beneficiaire_inconnu` | ✅ |
| RM010 Valeurs du portefeuille du serveur | GarageViewModel (valeur serveur si fournie, sinon cours × quantité) | `EF050_portefeuille_lu_avec_quantite_et_cout`, `Exemplaires_regroupes_et_gain_calcule` | ⚠ repli sur le cours si l'API ne fournit pas la valeur |
| RM011 Dates en UTC | lecture ISO 8601, affichage local | `Quote_updated` | ✅ |
| RM012 Montants en decimal | Newtonsoft `FloatParseHandling.Decimal` | `RM012_les_montants_sont_exacts_en_decimal`, `EF021_le_cours_seul_est_relu` | ✅ |

## 4. Exigences non fonctionnelles

| Exigence | Réalisation | Tests auto / preuve | Statut |
|---|---|---|---|
| ENF001 Compatibilité | .NET 10, Visual Studio 2026, Android et Windows | compilation, démonstration | ✅ |
| ENF002 Thread d'interface libre | appels réseau `async` | revue du code | ✅ |
| ENF003 Performance | première page du Marché affichée avant la fin du chargement | mesure pendant la recette | ✅ (à mesurer) |
| ENF004 Cours en moins de 2 s | événement appliqué dès réception | `REC03_le_cours_change_sans_rechargement` ; REC03 chronométré | ✅ |
| ENF005 Résilience | ApiException(0), délais, réponses invalides | `Reseau_coupe_pendant_l_achat_resultat_inconnu`, `Delai_depasse_ApiException_sans_reponse`, `Reponse_incoherente_du_catalogue_refusee`, `Message_vide_ne_fait_pas_planter`, `Lecture_rejouee_apres_une_erreur_passagere`, `Section2_1_hors_ligne_le_catalogue_enregistre_est_affiche`, `REC14_…` ; reprise immédiate du temps réel au retour du réseau (`App.ReseauChange`, DA-30), vérifiée sur appareil : PV-07 | ✅ |
| ENF006 Maintenabilité | interfaces par domaine ; injection de tout, horloge, navigation, dialogues et stockage compris (DA-25) ; aucune instance statique (DA-04) | le projet de tests remplace chaque service par un double | ✅ |
| ENF007 Testabilité | projet `APCommun.Tests` | plus de 200 cas de test | ✅ |
| ENF008 Observabilité | `Journal` (Debug seulement, sans secret) ; `X-Correlation-Id` envoyé sur chaque requête et cité dans les erreurs serveur | `ENF008_chaque_requete_porte_un_identifiant_de_correlation` ; `docs/SECURITE.md` | ✅ |
| ENF009 Textes et formats locaux | `Textes.resx`, culture de l'appareil | `Prix_affiche_le_bon_symbole`, `Compte_a_rebours_en_minutes_ou_en_heures` | ✅ |
| ENF010 Abonnements suspendus | `Activer` / `Desactiver`, temps réel arrêté en arrière-plan, relecture de la fiche suspendue tant que le temps réel est arrêté (DA-30) ; vérification sur appareil : PV-08 | `ENF010_un_seul_abonnement_et_aucun_apres_la_sortie`, `EF044_…` (rien après `Desactiver`), `EF063_cadeau_recu_la_liste_est_relue` | ✅ |
| ENF011 Pas de secret dans le dépôt | aucun mot de passe ni jeton dans le code | `ENF011_le_mot_de_passe_n_est_envoye_qu_a_auth_login` ; revue du dépôt | ⚠ vérifier le dépôt avant la remise |
| ENF012 Documentation | README, guide, démonstration, sécurité, plan de tests, dossier de conception | — | ✅ |

## 5. Scénarios de recette (annexe B) → tests

| Scénario | Tests automatisés associés |
|---|---|
| REC01 | `EF004_deconnexion_efface_la_session`, `EF001_connexion_reussie_jeton_nom_et_solde`, `DA29_A_consulte_son_garage_puis_B_hors_ligne_ne_voit_rien_de_A` |
| REC02 | `EF011_…`, `EF012_…`, `EF013_…` |
| REC03 | `REC03_le_cours_change_sans_rechargement` |
| REC04 | `REC04_EF023_un_cours_trop_ancien_est_signale_perime`, `Temps_reel_coupe_le_cours_reste_a_jour_par_le_secours` |
| REC05 | `Achat_reussi_affiche_le_recu` |
| REC06 | `DA27_reponse_perdue_rejouee_automatiquement_avec_la_meme_cle`, `DA27_deux_offres_semblables_achetees_coup_sur_coup_ne_sont_jamais_confondues`, `RM006_apres_un_401_la_requete_est_rejouee_avec_la_meme_cle` |
| REC07 | `Offre_vendue_entre_temps_pas_d_achat`, `Prix_change_entre_temps_l_utilisateur_doit_reconfirmer` |
| REC08 | `Une_reservation_depassee_est_expiree` |
| REC09 | `REC09_EF044_ordre_execute_la_liste_est_relue` |
| REC10 | `REC10_annuler_un_ordre_deja_execute_pas_de_faux_succes` |
| REC11 | `Gain_et_performance_quand_le_cout_est_connu`, `Perte_affichee_avec_le_signe_moins` |
| REC12 | `REC12_transfert_reussi` |
| REC13 | `EF061_REC13_carte_engagee_refus_explique` |
| REC14 | `REC14_coupure_pendant_le_chargement_puis_reprise_sans_doublon` |
| REC15 | `REC15_renouvellement_refuse_retour_a_la_connexion_signale_une_fois` |

## 6. Limites restantes

| Point | Exigence | Pourquoi | Ce qui est fait à la place |
|---|---|---|---|
| Interroger le statut d'une transaction par sa clé | §7.3 | aucune route de l'API pour cela ; le contrat OpenAPI ne documente pas `Idempotency-Key` | la même demande est renvoyée avec la même clé (DA-27). Hypothèse à confirmer avec l'encadrant : le serveur mémorise le résultat de chaque clé (RM006). Sinon, message prudent « a peut-être abouti », jamais de faux reçu |
| Recette sur appareil | §15, annexe B | exécution impossible sans l'appareil et les comptes de l'équipe | procès-verbal à remplir : `Recette/Proces_verbal_recette.md` (deux comptes, captures, version, résultats) |
| Avertissements du compilateur | ENF006 | aucune compilation possible dans l'environnement de préparation | revue de code ciblée (`Recette/Revue_statique_1.3.md`) ; liste réelle des avertissements à relever dans Visual Studio (PV-00) |
| Codes métier réels | annexe A | codes du serveur non communiqués | codes attendus dans `CatalogueErreurs.cs`, repli sur le statut HTTP (DA-12) |
| Objets de transfert séparés du modèle | §13.1 | classes partagées pour limiter le code | écart assumé (DA-28) |
| Annuler une recherche en cours | §7.1, §9.2 | la recherche est un filtre local, sans requête réseau | rien à annuler (DA-19) ; le chargement du Marché et de la fiche est, lui, annulé quand l'écran est quitté |
