# Procédure de démonstration (soutenance)

Durée visée : 10 à 12 minutes. Elle montre tout ce que demande la « définition de terminé » (section 18) :
cours en temps réel, transactions, ordres automatiques, portefeuille et cadeau.

## Préparation (avant la soutenance)

| Élément | À vérifier |
|---|---|
| Application | compilée et installée sur la cible (Windows ou émulateur Android) |
| API | `https://api-cartes-g4.fldsio.com/` répond (ouvrir `/swagger` dans un navigateur) |
| Compte A | joueur principal, avec un solde suffisant et au moins 2 cartes |
| Compte B | second joueur (destinataire du cadeau) |
| Offre | au moins une carte en vente par le compte B, pour l'achat |
| Réseau | Wi-Fi stable ; savoir couper le réseau de l'émulateur (mode avion) pour la démo hors ligne |

## Déroulé

### 1. Connexion et session (≈ 1 min) — EF001, EF003, REC01

1. Se connecter avec le compte A : le Marché s'ouvre, le solde apparaît en haut à droite.
2. Fermer puis relancer l'application : la session est reprise sans ressaisir le mot de passe.

### 2. Catalogue et cours en direct (≈ 2 min) — EF010 à EF015, EF021, REC02, REC03

1. Onglet **Marché** : rechercher une marque, filtrer par rareté, trier par cours.
2. Montrer l'état vide (filtre sans résultat) et le bouton **Réinitialiser**.
3. Ouvrir une fiche : l'indicateur affiche **● En direct**.
4. Attendre un changement de cours : le prix, la variation et l'heure changent sans rien toucher.

### 3. Coupure réseau et cours périmé (≈ 1 min) — EF023, REC04, REC14

1. Couper le réseau de l'appareil.
2. Le bandeau **⚠ Hors ligne** apparaît ; sur la fiche, le cours passe en **⚠ Cours périmé**
   (dernière valeur connue).
3. Rétablir le réseau : reconnexion automatique, l'état est relu et l'indicateur repasse au vert.

### 4. Achat et réservation (≈ 2 min) — EF030, EF033, EF035, EF036, REC05, REC07, REC08

1. Sur la fiche, **Acheter cette carte** → choisir l'offre du compte B → récapitulatif → **Confirmer l'achat**.
2. Le reçu affiche la référence de transaction ; le bouton est bloqué pendant l'envoi (pas de double achat).
3. Montrer un cas d'erreur : offre déjà vendue ou solde insuffisant → message clair.
4. Réserver une autre offre : le compte à rebours est visible dans **Échanges → Réservations**.

### 5. Vente (≈ 1 min) — EF031, EF032

1. **Échanges → Vendre** : choisir une carte, saisir un prix, publier.
2. Modifier le prix, puis supprimer l'offre (confirmation demandée).

### 6. Ordre automatique (≈ 1 min 30) — EF040 à EF044, REC09, REC10

1. **Échanges → Ordres** : créer un achat automatique avec un seuil proche du cours actuel.
2. Quand le cours franchit le seuil, le serveur exécute l'ordre : l'alerte « ✅ Ordre automatique exécuté »
   apparaît, l'ordre passe à **Exécuté** et le garage est mis à jour.
3. Tenter d'annuler un ordre exécuté : l'application affiche l'état réel, pas une fausse annulation.

### 7. Garage et cadeau (≈ 1 min 30) — EF050 à EF053, EF060, EF061, REC11, REC12, REC13

1. **Garage** : valeur totale, coût, gain ou perte avec signe et pourcentage.
2. **Plus → Cadeau** : offrir une carte au compte B → récapitulatif → **Offrir**.
3. La carte quitte le garage du compte A ; l'historique et les notifications sont mis à jour.
4. Tenter d'offrir une carte en vente : refus expliqué.

### 8. Déconnexion (≈ 30 s) — EF004

1. **Plus → Paramètres** : montrer le compte, l'état des connexions et les données gardées sur l'appareil.
2. **Se déconnecter** : retour à la connexion ; le bouton retour ne rouvre pas l'application.

## Si quelque chose ne marche pas pendant la démo

| Problème | Que dire / que faire |
|---|---|
| L'API ne répond pas | Montrer l'état d'erreur et le bandeau hors ligne : c'est une exigence (UX002) |
| Aucun événement temps réel | La fiche reste à jour grâce à la relecture toutes les 10 s (secours REST) |
| Ordre non déclenché | Le seuil dépend du cours réel : choisir un seuil très proche, ou montrer la liste des états |
