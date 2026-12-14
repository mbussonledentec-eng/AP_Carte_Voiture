# Fiche de recette — APCommun (annexe B du cahier des charges)

Version testée : 1.3 · Appareil : ______________________ (modèle, version d'Android) · API : https://api-cartes-g4.fldsio.com
Date : ____ / ____ / 2026 · Testeur : ______________________ · Comptes utilisés : A = ____________ , B = ____________

Procès-verbal d'exécution (contrôles 1.3, deux comptes, captures) : `Proces_verbal_recette.md`. Rapport des tests automatisés : `rapport-tests.html` (dans ce dossier, produit par `APCommun.Tests/lancer-tests.cmd`). Nombre de tests réussis : ______ / ______

## Avant de commencer

- Installer l'application sur le téléphone (ou l'émulateur Android) depuis Visual Studio, en configuration **Release** si possible.
- Avoir **deux comptes** (A et B) : B sert à rendre une offre indisponible (REC07) et à recevoir un cadeau (REC12).
- Le compte A doit avoir des crédits et au moins deux cartes dans son garage (une en gain, une en perte pour REC11 si possible).
- Pour chaque scénario : noter OK ou KO, et faire une **capture d'écran** du résultat (nommée `REC01.png`, `REC02.png`…, à ranger dans ce dossier). En cas de KO, remplir une ligne dans le tableau des anomalies en bas.
- Ordre conseillé : celui du tableau (REC15 en dernier, car il demande d'attendre l'expiration du jeton).

## Scénarios

| Id | Étapes sur le téléphone | Résultat attendu | OK / KO | Capture | Anomalie |
|---|---|---|---|---|---|
| REC01 | 1. Se connecter avec A. 2. Fermer complètement l'appli (balayer dans les applis récentes). 3. La rouvrir. | L'appli s'ouvre directement sur le Marché, le nom et le solde de A sont en haut ; rien ne vient d'un autre compte. | | | |
| REC02 | 1. Marché : choisir une marque, puis un modèle, puis une rareté. 2. Taper sur une carte de la liste. 3. Revenir en arrière. | La liste ne montre que les cartes qui respectent les trois filtres ; la fiche est celle de la carte touchée ; au retour, les filtres sont toujours là (UX007). | | | |
| REC03 | 1. Ouvrir la fiche d'une carte. 2. Attendre sans toucher l'écran (jusqu'à 1 minute) qu'un nouveau cours arrive du serveur. | Le cours, la variation (▲/▼) et l'heure « Mis à jour le … » changent seuls, en moins de 2 s après l'arrivée du cours, avec « ● En direct (temps réel) ». | | | |
| REC04 | 1. Fiche d'une carte ouverte. 2. Activer le mode avion. 3. Attendre un peu plus d'une minute. | Le dernier prix reste affiché ; le bandeau « ⚠ Hors ligne » apparaît puis « ⚠ Cours périmé ». Désactiver le mode avion : retour à « En direct ». | | | |
| REC05 | 1. Fiche → Acheter. 2. Choisir une offre moins chère que le solde. 3. Vérifier le récapitulatif puis Confirmer. | Un reçu avec un numéro de transaction ; le solde baisse ; la carte apparaît dans le Garage ; une seule ligne dans l'Historique. | | | |
| REC06 | 1. Acheter : arriver au récapitulatif. 2. Activer le mode avion puis Confirmer. 3. Désactiver le mode avion et appuyer sur « Réessayer » puis Confirmer. | Mode avion avant Confirmer : l'appli ne peut pas relire l'offre et n'envoie rien (message de connexion). Pour une vraie réponse perdue, suivre le contrôle PV-03 du procès-verbal (mode avion juste **après** Confirmer) : « Achat non confirmé », puis après « Réessayer » un reçu, et **une seule** transaction dans l'Historique (même clé d'idempotence, renvoyée automatiquement une fois). | | | |
| REC07 | 1. Avec A, ouvrir l'écran d'achat d'une carte mise en vente par B et choisir l'offre (sans confirmer). 2. Avec B (autre téléphone ou navigateur), retirer ou vendre cette offre. 3. Avec A, Confirmer. | « Cette offre n'est plus disponible… » ; aucun paiement ; la liste des offres est actualisée. | | | |
| REC08 | 1. Acheter → Réserver une offre. 2. Ouvrir Échanges → Réservations et attendre la fin du compte à rebours (5 min). | Le compte à rebours s'arrête à « — », le statut passe à « Expirée » et le bouton « Annuler la réservation » disparaît ; l'état est relu par l'appli. | | | |
| REC09 | 1. Échanges → Ordres : créer un ordre d'**achat** sur une carte avec un seuil **au-dessus** du cours actuel. 2. Attendre. | L'ordre passe à « Exécuté » sans recharger ; bandeau « ✅ Un ordre automatique a été exécuté » ; la carte apparaît dans le Garage. | | | |
| REC10 | 1. Créer un ordre dont le seuil sera atteint tout de suite. 2. Sans attendre l'actualisation, appuyer sur « Annuler l'ordre » et confirmer. | Message « Cet ordre n'est plus annulable… » et l'ordre affiche « Exécuté » ; jamais « Ordre annulé ». (Si l'ordre est déjà affiché « Exécuté », le bouton d'annulation n'est plus proposé : noter OK.) | | | |
| REC11 | Ouvrir le Garage avec au moins une carte en gain et une en perte. | Pour chaque carte : valeur, coût, gain ou perte avec signe **+ / −** et pourcentage ; total et performance globale en haut ; compréhensible sans les couleurs. | | | |
| REC12 | 1. Plus → Cadeau. 2. Choisir une carte libre et saisir le pseudonyme de B. 3. Lire le récapitulatif puis confirmer. | « … a été offerte à @B » ; la carte quitte le Garage de A ; ligne « Cadeau » dans l'Historique ; B reçoit l'alerte « 🎁 Cadeau reçu de … ». | | | |
| REC13 | 1. Mettre une carte en vente (Échanges → Vendre). 2. Essayer de l'offrir à B. | Refus expliqué : « Cette carte est engagée dans une vente… Retirez l'offre… ». | | | |
| REC14 | 1. Activer le mode avion. 2. Ouvrir le Marché (ou tirer vers le bas pour actualiser). 3. Désactiver le mode avion et tirer vers le bas. | Bandeau « Hors ligne » ; si le Marché avait déjà été chargé, la dernière liste enregistrée s'affiche avec « ⚠ Hors ligne : … » ; sans écran blanc. Après le retour du réseau, la liste se recharge **sans doublon** (comparer le nombre de cartes affiché). | | | |
| REC15 | 1. Se connecter puis laisser l'appli ouverte au-delà de la durée de vie du jeton (à demander à l'encadrant). 2. Ouvrir un écran (Garage). | La requête est renouvelée une fois sans rien demander ; si le renouvellement est refusé : retour à l'écran de connexion avec « Session expirée ». | | | |

## Contrôles complémentaires (exigences Must sans scénario dédié)

| Exigence | Contrôle | OK / KO |
|---|---|---|
| EF022 | Fiche → Historique du cours : changer la période (1 heure, 24 heures, 7 jours, 30 jours, tout). La courbe change et la ligne « Du … au … · n points · prix en … » se met à jour. | |
| UX004 | Activer TalkBack (Paramètres Android → Accessibilité) : les boutons et listes du Marché et de l'achat sont annoncés clairement. | |
| UX005 | Augmenter la taille du texte d'Android au maximum : les boutons restent lisibles et utilisables. | |
| UX006 | Vente, achat, annulation d'ordre, cadeau et déconnexion demandent une confirmation avec un récapitulatif. | |
| EF040 | Ordre d'achat avec une quantité de 0, puis 100, puis 3 : les deux premières sont refusées avec un message, la troisième est acceptée. | |
| UX008 | Plus → Paramètres → Changer le thème : tout l'écran passe en clair puis en sombre, le graphique reste lisible. | |
| EF004 | Plus → Paramètres → Déconnexion → bouton Retour d'Android : on ne revient pas dans l'appli connectée. | |

## Anomalies

| N° | Scénario | Appareil et version | Étapes pour reproduire | Résultat observé | Résultat attendu | Preuve (capture) | Corrigée ? |
|---|---|---|---|---|---|---|---|
| 1 | | | | | | | |
| 2 | | | | | | | |

## Bilan

Scénarios réussis : ____ / 15 · Scénarios bloquants en échec (§14.3) : ________________________________
