# Procès-verbal d'exécution de la recette — APCommun 1.3

> **À remplir par l'équipe sur un appareil réel.** Ce document est un modèle : aucune case n'est remplie d'avance. L'analyse statique (`Revue_statique_1.3.md`) et les tests automatisés ne remplacent pas cette exécution. Un procès-verbal n'a de valeur que s'il décrit ce qui a vraiment été fait : version installée, appareil, comptes, captures et résultats observés.

Complète la fiche `Fiche_de_recette.md` (scénarios REC01 à REC15 de l'annexe B) avec les contrôles ajoutés en version 1.3 : changement de compte, achat à réponse perdue, accessibilité, reprise réseau et arrière-plan.

## 1. Identification

| Élément | Valeur |
|---|---|
| Version de l'application (Paramètres Android → Applications → APCommun → version) | 1.3 (code de version 3) — lue sur l'appareil : ________ |
| Archive ou commit installé | ______________________ (nom du zip ou identifiant Git) |
| Configuration de compilation | ☐ Debug ☐ Release |
| Appareil | modèle : ____________ · Android : ______ · ☐ téléphone ☐ émulateur |
| API | https://api-cartes-g4.fldsio.com |
| Compte A (pseudonyme seulement, jamais le mot de passe) | ______________________ |
| Compte B (pseudonyme seulement) | ______________________ |
| Date et heures | le ____ / ____ / 20____ de ____ h ____ à ____ h ____ |
| Testeur | ______________________ |
| Relecteur (autre membre de l'équipe) | ______________________ |

## 2. Règles de preuve

- Une capture par étape importante, avec l'heure visible dans la barre d'état du téléphone.
- Nom des captures : `PV-01_1.png`, `PV-01_2.png`… rangées dans `Documentation/Recette/Captures/`.
- Une vidéo courte (enregistreur d'écran d'Android) est conseillée pour PV-02, PV-03 et PV-07, où tout se joue en quelques secondes.
- Aucun mot de passe, jeton ou donnée personnelle sur les captures ni dans ce document.
- En cas de KO : remplir une ligne dans le tableau des anomalies (§5) avec le numéro de la capture.

## 3. Préalable : compilation et tests automatisés (PV-00)

| Contrôle | Résultat |
|---|---|
| Compilation de la solution sans erreur (Visual Studio 2026, cibles `net10.0-android` et `net10.0`) | ☐ OK ☐ KO |
| Nombre d'avertissements (Liste d'erreurs → Avertissements, solution entière) | ______ |
| Dont nullabilité (codes `CS86xx`) : fichier et ligne de chacun, à recopier ci-dessous | ______ |
| `APCommun.Tests/lancer-tests.cmd` : tests réussis / total (209 cas attendus) | ______ / ______ |
| Rapport `rapport-tests.html` présent dans ce dossier | ☐ oui ☐ non |

Avertissements de nullabilité relevés (à corriger ou à justifier un par un) :

| Code | Fichier : ligne | Texte | Corrigé / justifié |
|---|---|---|---|
| | | | |
| | | | |

## 4. Contrôles ajoutés en 1.3

| Id | Exigences | Étapes sur l'appareil | Résultat attendu | Observé | OK / KO | Captures |
|---|---|---|---|---|---|---|
| PV-01 | EF004, §12, DA-29 | 1. Se connecter avec **A**, ouvrir Garage, Marché, Échanges → Vendre (A doit avoir au moins une carte). 2. Plus → Paramètres → Déconnexion. 3. Se connecter avec **B**. 4. Activer le mode avion. 5. Ouvrir Garage, Marché, Vendre, Réservations, Ordres, et tirer vers le bas sur chacun. | À aucun moment une carte, une valeur, une offre ou un ordre de A n'apparaît chez B. Les écrans de B sont vides ou montrent seulement le message hors ligne. Le nom et le solde en haut sont ceux de B. | | | |
| PV-02 | §12, DA-29 | (Émulateur conseillé : Extended controls → Cellular → Network type **GPRS** pour ralentir le réseau.) 1. Connecté avec A, ouvrir le Garage et, pendant le chargement, aller tout de suite dans Plus → Paramètres → Déconnexion. 2. Se connecter avec B. 3. Revenir au Garage. | Aucune donnée de A n'apparaît chez B, même quand la réponse lente arrive ; aucun message d'erreur parasite ; B n'est pas renvoyé à l'écran de connexion. | | | |
| PV-03 | RM005, RM006, §7.3, DA-27 | 1. Acheter : choisir une offre, arriver au récapitulatif. 2. Toucher « Confirmer » puis **aussitôt** (moins d'une seconde) activer le mode avion depuis le volet rapide. 3. Noter le message affiché. 4. Désactiver le mode avion ; si l'écran propose « Réessayer », le toucher puis Confirmer. 5. Ouvrir l'Historique et le Garage. | Étape 3 : soit le reçu (l'achat a eu le temps d'aboutir), soit « Achat non confirmé » (la demande a été renvoyée une fois, sans réponse). Étape 4 : un reçu avec un numéro de transaction. Étape 5 : **une seule** ligne d'achat pour cette offre, solde débité une seule fois. ⚠ Si l'étape 4 affiche « L'offre n'est plus disponible… a peut-être abouti » alors que l'achat figure dans l'historique : le serveur n'applique pas la clé d'idempotence (hypothèse de DA-27) → à signaler à l'encadrant. (Mode avion activé **avant** Confirmer : l'appli refuse d'acheter car elle ne peut pas relire l'offre ; c'est normal.) | | | |
| PV-04 | RM006, DA-27 | 1. Avec **B**, publier **deux** offres sur deux exemplaires de la même carte, **au même prix**. 2. Avec **A**, acheter la première, revenir, acheter la seconde dans la minute. 3. Noter les deux numéros de reçu. 4. Ouvrir l'Historique et le Garage de A. | Deux reçus avec **deux numéros différents**, chacun égal à celui de la ligne d'historique correspondante. Deux exemplaires de plus dans le Garage. Aucun reçu en double. | | | |
| PV-05 | §12, DA-29 | 1. Avec A, créer un ordre automatique dont le seuil sera atteint bientôt. 2. Se déconnecter tout de suite et se connecter avec B. 3. Attendre l'exécution de l'ordre de A. | B ne voit ni l'alerte « ordre exécuté » de A, ni l'ordre de A dans Échanges → Ordres. | | | |
| PV-06 | UX003, UX005, ENF009 | 1. Activer TalkBack (Paramètres → Accessibilité). 2. Parcourir Connexion, Marché, une fiche, Garage, Achat. 3. Désactiver TalkBack ; mettre la taille du texte au maximum (Affichage → Taille de police). 4. Refaire le parcours. | TalkBack : chaque bouton et onglet est annoncé par son nom ; les liens « Créer un compte » et « Se connecter » donnent leur indice ; les émojis décoratifs (🏎️, 🔍, ⏱️…) ne sont pas lus ; une tuile du Garage annonce « Touchez pour ouvrir la fiche ». Grande police : prix, gains et boutons restent lisibles, sans texte coupé qui empêche d'agir. | | | |
| PV-07 | ENF005, §7.2, DA-30 | 1. Connecté, ouvrir la fiche d'une carte (« ● En direct »). 2. Mode avion pendant 2 minutes (le bandeau « Hors ligne » apparaît). 3. Désactiver le mode avion et **chronométrer**. | Le bandeau disparaît et la fiche revient à « ● En direct » en moins de 10 s (sans attendre le palier de 30 s) ; le cours et les offres sont relus. Temps mesuré : ____ s. | | | |
| PV-08 | ENF010, DA-30 | (Appareil branché, Visual Studio en Debug, fenêtre Sortie ouverte.) 1. Ouvrir la fiche d'une carte. 2. Bouton Accueil du téléphone : l'appli passe en arrière-plan. 3. Attendre 1 minute en regardant la fenêtre Sortie. 4. Revenir dans l'appli. | Pendant l'arrière-plan : aucune ligne `GET cards/…` dans la Sortie. Au retour : le temps réel se reconnecte, le cours est relu, « ● En direct ». | | | |

## 5. Anomalies

| N° | Contrôle | Description (ce qui a été vu) | Gravité (bloquante, majeure, mineure) | Capture | Correction (commit, date) |
|---|---|---|---|---|---|
| | | | | | |
| | | | | | |

## 6. Synthèse

| | Nombre |
|---|---|
| Scénarios REC01 à REC15 (fiche de recette) OK / exécutés | ____ / 15 |
| Contrôles PV-01 à PV-08 OK / exécutés | ____ / 8 |
| Anomalies bloquantes ouvertes | ____ |
| Anomalies majeures ouvertes | ____ |

Décision : ☐ recette prononcée ☐ prononcée avec réserves (liste ci-dessous) ☐ refusée

Réserves : ______________________________________________

| Rôle | Nom | Date | Signature |
|---|---|---|---|
| Testeur | | | |
| Relecteur | | | |
