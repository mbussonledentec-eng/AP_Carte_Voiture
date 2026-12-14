# Plan de tests — APCommun (section 14 du cahier des charges)

## 1. Stratégie

| Niveau (section 14.1) | Ce qui est testé | Comment | Où |
|---|---|---|---|
| Tests unitaires | Modèles (prix, variation, fraîcheur, gain/perte, états), ViewModels de tous les écrans de données (validations, confirmations, états) | xUnit, services remplacés par des doubles | `APCommun.Tests/Modeles`, `APCommun.Tests/VueModeles` |
| Tests de services | Lecture JSON, codes d'erreur et codes métier, authentification et restauration de session, idempotence, lectures rejouées, corrélation, réseau coupé, délai dépassé | Faux serveur HTTP (`FauxGestionnaireHttp`), faux stockage sécurisé, fausses préférences et faux cache injectés dans `ServiceApi` | `APCommun.Tests/Services` |
| Tests temps réel | Lecture des 5 événements, cours en direct, cours périmé, désabonnement, garage relu après un ordre exécuté | Faux canal (`FauxTempsReel`) qui envoie les événements à la demande | `LectureTempsReelTests`, `CarteDetailViewModelTests`, `GarageViewModelTests` |
| Recette manuelle | Scénarios REC01 à REC15 (annexe B) | Sur l'appareil, avec l'API de démonstration | Fiche de recette ci-dessous |

Aucun test automatisé n'appelle la vraie API : ils sont rapides, toujours reproductibles et
fonctionnent sans réseau. L'intégration avec l'API fournie est vérifiée par la recette manuelle.

## 2. Lancer les tests

**Visual Studio** : menu *Test* → *Explorateur de tests* → *Exécuter tout*.

**Ligne de commande** (dans le dossier qui contient `APCommun.Tests`) :

```
dotnet test APCommun.Tests
```

**Rapport d'exécution** (livrable 15.1-5) : double-cliquer sur `APCommun.Tests/lancer-tests.cmd`. Le script lance les tests et range `rapport-tests.html` (et `rapport-tests.trx`) dans `Documentation/Recette/`.

## 3. Organisation du projet de tests

```
APCommun.Tests/
├── Outils/
│   ├── FauxGestionnaireHttp.cs   faux serveur : réponses préparées, requêtes enregistrées
│   ├── FauxServices.cs           doubles des services (connexion, catalogue, transactions, ordres, activité, temps réel,
│   │                             navigation, dialogues, cache, stockage sécurisé, préférences)
│   ├── Fabrique.cs               objets prêts à l'emploi + formats français pour tous les tests
│   └── Attente.cs                attendre la fin d'un rechargement déclenché par un événement
├── Modeles/                      Carte, Affichage, LigneGarage, OrdreAuto, Reservation, ApiException, Moi, LigneHistorique
├── Services/                     ServiceApi (connexion, achat, lecture), Session, lecture des messages temps réel
├── VueModeles/                   Achat, Marché (liste), Vente, Ordres, Cadeau, Garage, Historique,
│                                 Notifications, fiche d'une carte
└── Integration/                  vrai ServiceApi + vraie Session + vrais ViewModels face au faux serveur :
                                  changement de compte (DA-29), achat à réponse perdue (DA-27)
```

Pour être testable, l'application :
- cible aussi `net10.0` (sans plateforme, en dernier dans `TargetFrameworks`) ;
- reçoit son `HttpClient` par injection (`ServiceApi(ISession, HttpClient, ISecureStorage, IPreferences, IHorloge, ICacheCatalogue)`) ;
- donne accès à ses éléments `internal` au projet de tests (`InternalsVisibleTo`).

## 4. Traçabilité exigences → tests

La matrice complète (exigence → cas d'utilisation → composant → classe → test → preuve) est dans le dossier de conception : `Documentation/Matrice/Matrice_de_tracabilite.md`. Toutes les exigences Must ont au moins un test automatisé ou une preuve de recette.

Résumé par classe de test :

| Classe de test | Exigences couvertes |
|---|---|
| `CarteTests`, `AffichageTests` | EF010, EF020, EF021, EF023, EF031 (saisie du prix), RM001, RM002, RM012, ENF009, UX003 |
| `LigneGarageTests`, `OrdreEtReservationTests`, `LigneHistoriqueTests` | EF033, EF042, EF052, EF062, RM004, RM007, REC08, REC11 |
| `ApiExceptionTests`, `MoiTests` | EF036, §14.2 (codes d'erreur), propre offre |
| `ServiceApiConnexionTests`, `SessionTests` | EF001 à EF004, REC01 (session restaurée), REC15, ENF011, UX002 |
| `ServiceApiAchatTests` | EF030, EF035, EF036, RM005, RM006, §7.3 (statut final en liste blanche), REC06, ENF005 |
| `ServiceApiLectureTests` | EF014, EF021, EF024, EF050, §14.2 (400, 403, 404, 409, 422, 429, 5xx, délai dépassé), §7.1 (lectures rejouées, corrélation), annexe A (code métier, erreurs de validation) |
| `LectureTempsReelTests` | §7.2 (5 événements, reconnexion progressive), RM011 |
| `AchatViewModelTests` | EF023, EF030, EF033, EF036, RM006, §7.3 (rejeu unique avec la même clé, message prudent après un refus), REC05, REC07 |
| `AchatRejeuTests` (Integration) | RM006, §7.3, DA-27 : deux offres semblables achetées coup sur coup → deux reçus exacts, aucun doublon, aucune lecture de l'historique |
| `ChangementDeCompteTests` (Integration) | EF004, §12, DA-29 : A puis B hors ligne sans aucune donnée de A ; réponse tardive de A ignorée ; 401 tardif sans effet sur B |
| `CarteListeViewModelTests` | EF011 à EF015, EF021, ENF010, REC02, REC14, §2.1 (catalogue hors ligne, isolé par compte) |
| `VenteViewModelTests` | EF031, EF032, UX006 (faux dialogue) |
| `OrdresViewModelTests` | EF040 à EF044 (dont la quantité), RM007, UX006, REC09, REC10 |
| `CadeauViewModelTests` | EF060, EF061, RM006, RM009, REC12, REC13 |
| `GarageViewModelTests` | EF044, EF050 à EF053, ENF010 |
| `HistoriqueViewModelTests` | EF054, EF062 |
| `NotificationsViewModelTests` | EF063, EF064 |
| `CarteDetailViewModelTests` | EF021, EF023, ENF010, REC03, REC04 |
| `HistoriqueCoursTests` | EF022 (période, bornes, unité, historique vide) |

## 5. Fiche de recette manuelle (annexe B)

Version détaillée, étape par étape, à imprimer ou remplir : `Documentation/Recette/Fiche_de_recette.md`. Résumé :

À remplir sur l'appareil cible avec l'API de démonstration. Version testée : ________ · Date : ________ · Testeur : ________

| Id | Action | Résultat attendu | Test auto associé | Résultat (OK / KO) | Anomalie |
|---|---|---|---|---|---|
| REC01 | Se connecter, fermer puis relancer l'appli | Session restaurée, aucune donnée d'un autre compte | `EF004_deconnexion_efface_la_session` | | |
| REC02 | Filtrer par marque, modèle, rareté puis ouvrir une carte | Liste filtrée, la fiche reprend la carte | `EF012_filtres_combinables_et_reinitialisables` | | |
| REC03 | Fiche ouverte, un cours change sur le serveur | Cours, variation et heure changent en moins de 2 s | `REC03_le_cours_change_sans_rechargement` | | |
| REC04 | Couper le Wi-Fi sur une fiche | Dernière valeur visible, signalée « ⚠ Cours périmé » | `REC04_EF023_…` | | |
| REC05 | Acheter une offre avec un solde suffisant | Un seul reçu, garage et solde à jour | `Achat_reussi_affiche_le_recu` | | |
| REC06 | Couper le réseau juste après « Confirmer » puis « Réessayer » (contrôle PV-03) | Une seule transaction dans l'historique ; reçu exact | `DA27_…`, `RM006_reseau_coupe_meme_cle_au_rejeu` | | |
| REC07 | Acheter une offre vendue entre-temps (2ᵉ compte) | Conflit expliqué, liste des offres actualisée | `Offre_vendue_entre_temps_pas_d_achat` | | |
| REC08 | Réserver puis attendre la fin du compte à rebours | Compte à rebours arrêté, bouton de confirmation retiré | `Une_reservation_depassee_est_expiree` | | |
| REC09 | Créer un ordre d'achat, le seuil est franchi | Ordre « Exécuté », garage mis à jour | `EF044_ordre_execute_…` | | |
| REC10 | Annuler un ordre déjà exécuté côté serveur | État « Exécuté » affiché, pas de faux succès | `REC10_annuler_un_ordre_deja_execute_pas_de_faux_succes` | | |
| REC11 | Garage avec une carte gagnante et une perdante | Signes, %, total corrects, texte + couleur | `Gain_et_performance_…`, `Perte_affichee_…` | | |
| REC12 | Offrir une carte à un autre compte | Transfert confirmé, carte retirée du garage, activité ajoutée | `REC12_transfert_reussi` | | |
| REC13 | Offrir une carte en vente | Action empêchée ou refus traduit en message clair | `Les_codes_HTTP_sont_traduits` | | |
| REC14 | Couper le réseau pendant le chargement du Marché puis le rétablir | Bandeau hors ligne, rechargement sans doublon | `REC14_coupure_pendant_le_chargement_…` | | |
| REC15 | Laisser expirer le jeton pendant une requête | Reconnexion tentée une fois, sinon retour à la connexion | `REC15_renouvellement_refuse_…` | | |

## 6. Données de test (section 14.2)

Les tests automatisés utilisent leurs propres données, conformes au §14.2 :

- **Catalogue** (`CarteListeViewModelTests`) : 5 marques (Peugeot, Renault, Alpine, Ferrari, Citroën), 8 modèles, 4 raretés (commune, rare, épique, légendaire), réparties sur 2 pages de l'API ; un catalogue de 25 cartes pour le chargement par lots ; un catalogue vide.
- **Offres** : carte sans offre, avec une offre, avec plusieurs offres (dont une à prix nul ignorée) ; cours en hausse, en baisse et stable.
- **Portefeuille** : position gagnante, position perdante, coût nul, coût absent, garage vide.
- **Réservations** : active, annulée, expirée. **Ordres** : les six états (actif, en cours, exécuté, annulé, expiré, rejeté).
- **Réponses serveur** : 400, 401, 402, 403, 404, 409, 410, 422, 429, 500, 503, réseau coupé, délai dépassé, réponse incomplète.

## 7. Rapport d'exécution

À joindre à la remise (livrable 15.1-5) : `Documentation/Recette/rapport-tests.html`, produit par `lancer-tests.cmd`, ou une capture de l'Explorateur de tests montrant le nombre de tests réussis, avec la date et la version testée. Reporter le nombre de tests réussis en haut de la fiche de recette.
