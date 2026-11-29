# Plan de tests, données de test et fiche de recette

**Version 1.0.0.**

## 1. Stratégie (section 14.1)

| Niveau | Objet | Où | Preuve |
|---|---|---|---|
| Unitaire | ViewModels, validations, mappage, formats, états | `APCommun.Tests/Presentation`, `Domain` | `dotnet test` |
| Services / HTTP | Sérialisation, codes 400–5xx, authentification, renouvellement unique, idempotence, annulation, délai, réseau | `Infrastructure/ApiClientTests` (gestionnaire HTTP scripté `StubHandler`) | `dotnet test` |
| Temps réel | Cours, désordre, perte de flux, reconnexion, ordre exécuté, cadeau, resynchronisation | `FakeRealtime` déterministe, tests de ViewModels et de `SessionCoordinator` | `dotnet test` |
| Interface | Navigation et parcours critiques | **Recette manuelle** REC01–REC15 et contrôles CT01–CT12 ci-dessous, avec captures | Fiche signée |

Les tests automatisés ne dépendent d'aucun réseau ni émulateur. La recette finale utilise **l'API fournie** (pas les doubles).

## 2. Données de test (14.2)

| Besoin | Où / comment |
|---|---|
| ≥ 4 marques, 8 modèles, 3 raretés ; cours en hausse, en baisse, stable | `Support/TestData.Catalog()` (Alpha, Boreal, Cirrus, Delta ; `common`/`rare`/`legendary`) |
| Carte sans offre, avec une offre, avec plusieurs offres | `CardDetailViewModelTests` (`withOffer`), `MarketActionsTests` (deux offres) |
| Portefeuille gagnant / perdant / coût absent ou nul / vide | `PortfolioViewModelTests` |
| Réservations actives et expirées | `MarketActionsTests.Active_reservation…`, `Expired_reservation…` |
| Ordres actifs, exécutés, annulés, expirés, rejetés | `OrdersViewModelTests.All_order_states…` |
| Réponses 400, 401, 403, 404, 409, 422, 429, 5xx, absence de réseau, délai | `ApiClientTests.Http_status_is_mapped_…` (Theory), `Network_failure_…`, `Timeout_…` |
| Recette manuelle | Comptes et données de démonstration fournis par le serveur (non committés) ; créer deux comptes A et B |

## 3. Exécution et rapport

```
dotnet test APCommun.Tests --logger "trx;LogFileName=resultats.trx"
```

Rapport d'exécution à compléter après la première exécution :

| Date | Version | Machine | Tests exécutés | Réussis | Échecs | Observations |
|---|---|---|---|---|---|---|
| *(à renseigner)* | 1.0.0 | | 120 attendus | | | |

## 4. Contrôles complémentaires (CT)

| ID | Contrôle | Étapes | Résultat attendu | Exigence |
|---|---|---|---|---|
| CT01 | Navigation | Parcourir les 5 onglets et ouvrir une fiche, retour | Aucun parcours ambigu | UX001 |
| CT02 | Hors ligne au démarrage | Mode avion, lancer l'application connectée | Écran « hors ligne » avec « Réessayer » ; aucun écran blanc | UX002 |
| CT03 | Retour arrière après déconnexion | Se déconnecter puis appuyer sur Retour | La connexion reste affichée ; aucun écran authentifié | EF004 |
| CT04 | Lecteur d'écran | Activer TalkBack ; parcourir catalogue, fiche, portefeuille | Cartes, prix, variation (« hausse »/« baisse »), états et boutons annoncés clairement ; ordre logique | UX004, UX003 |
| CT05 | Texte agrandi | Taille de police système « Très grande » ; écran 5" et 6,7" | Aucune action coupée ni inaccessible, boutons ≥ 48 dp | UX005, EF010 |
| CT06 | Thème sombre | Basculer le thème de l'appareil | Textes, cartes et courbe lisibles | UX008 |
| CT07 | Historique | Changer la période 20/50/100 | Courbe lisible, bornes min/max et dates en texte | EF022 |
| CT08 | Annulation de réservation | Réserver puis annuler | État de l'offre et portefeuille resynchronisés | EF034 |
| CT09 | Fuseau horaire | Changer le fuseau de l'appareil | Heures affichées dans le fuseau local | RM011 |
| CT10 | Compilation et installation | Régénérer, lancer sur émulateur | 0 erreur, application démarrée | ENF001 |
| CT11 | Réactivité | Chronométrer retour visuel d'un appui et chargement d'écran | < 300 ms / < 3 s | ENF002, ENF003 |
| CT12 | Revue du dépôt | Rechercher secrets, URL privées, identifiants | Aucun | ENF011 |

## 5. Fiche de recette (annexe B)

*Remplir : version testée, date, testeur, appareil/émulateur. Résultat : OK / KO / Bloqué. Anomalie : numéro de fiche liée.*

**Version testée : 1.0.0 · Environnement : API de démonstration · Testeur : ________ · Date : ________**

| ID | Précondition et action | Résultat attendu | Moyen de déclenchement | Résultat | Anomalie liée | Preuve |
|---|---|---|---|---|---|---|
| REC01 | Se connecter avec un compte valide puis relancer l'application | Session restaurée ; aucune donnée d'un autre compte | Fermer l'application depuis le sélecteur d'applications et la rouvrir ; se connecter avec A puis B pour vérifier l'isolement | ☐ | | |
| REC02 | Filtrer le catalogue par marque, modèle et rareté puis ouvrir une carte | Liste conforme aux filtres ; fiche = carte choisie | Déployer « Filtres » | ☐ | | |
| REC03 | Émettre `quote.updated` pendant que la fiche est ouverte | Cours, variation et heure changent en < 2 s sans rechargement | Provoquer une variation de cours côté serveur de démonstration (ou l'outil de test fourni par l'encadrant) ; chronométrer | ☐ | | |
| REC04 | Couper le flux temps réel après chargement d'un cours | Dernière valeur visible, signalée « dernière valeur / flux interrompu » | Mode avion sur l'émulateur | ☐ | | |
| REC05 | Acheter une offre disponible avec solde suffisant | Une transaction, reçu affiché, portefeuille rafraîchi | Compte B achète l'offre de A | ☐ | | |
| REC06 | Envoyer deux fois la même intention d'achat avec la même clé | Une seule transaction logique | Double appui rapide ; puis délai simulé (réseau lent) et relance : même clé | ☐ | | |
| REC07 | Tenter d'acheter une offre devenue indisponible | Conflit expliqué ; offres actualisées | A et B ouvrent la même offre ; A achète ; B tente | ☐ | | |
| REC08 | Réserver une offre puis atteindre l'expiration | Compte à rebours arrêté, action de confirmation retirée, état resynchronisé | Réserver et attendre la durée serveur | ☐ | | |
| REC09 | Créer un ordre d'achat puis simuler le franchissement du seuil | Ordre « exécuté » ; portefeuille mis à jour à la réception de l'événement | Seuil proche du cours, provoquer la variation | ☐ | | |
| REC10 | Annuler un ordre déjà exécuté côté serveur | État « exécuté » affiché ; pas d'annonce d'annulation | Exécuter l'ordre pendant que l'écran confirme l'annulation | ☐ | | |
| REC11 | Consulter un portefeuille avec une position gagnante et une perdante | Valeurs, signes, pourcentages et total corrects, lisibles sans la couleur | Collection de démonstration | ☐ | | |
| REC12 | Offrir une carte disponible à un autre compte | Transfert confirmé ; carte retirée du donateur ; activité ajoutée | Donateur A → bénéficiaire B | ☐ | | |
| REC13 | Tenter d'offrir une carte engagée dans une offre active | Action empêchée ou refus traduit | Carte mise en vente puis « Offrir » | ☐ | | |
| REC14 | Perdre le réseau pendant le chargement du catalogue puis le rétablir | État hors ligne ; reprise contrôlée sans doublon | Mode avion pendant le chargement, puis rétablir | ☐ | | |
| REC15 | Faire expirer le jeton pendant une requête | Renouvellement tenté une fois, ou retour à la connexion | Jeton expiré/invalidé côté serveur ; observer le message « session expirée » | ☐ | | |

### Modèle de fiche d'anomalie
Identifiant · Environnement (appareil, version Android, version de l'application, API) · Étapes de reproduction · Résultat observé · Résultat attendu · Preuve (capture, journal sans secret) · Gravité (bloquante / majeure / mineure) · Exigence liée.

### Critères bloquants (14.3)
Démarrage ou connexion impossible · transaction envoyable plusieurs fois par une action · prix « temps réel » sans indication de coupure · carte vendable/réservable/offrable malgré un état incompatible · secret dans le dépôt, un journal ou un stockage non sécurisé · parcours Must sans preuve.
