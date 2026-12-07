# Analyse du projet : Application mobile de collection et d'échange de cartes automobiles

## 1. Présentation du projet

Le projet consiste à développer une application mobile en .NET MAUI permettant à des utilisateurs de consulter, collectionner, acheter, vendre, réserver et offrir des cartes numériques représentant des voitures rares.

L'application ne gère pas elle-même les données du marché. Toutes les informations sont fournies par une API distante qui constitue l'unique source de vérité pour les comptes utilisateurs, les cartes, les transactions, les réservations, les offres de vente et les cours des cartes.

L'application mobile assure l'affichage des données et la communication avec l'API.
## 2. Objectif de l'application

L'objectif principal est de permettre à un utilisateur :

- de consulter un catalogue de cartes automobiles.
- de suivre l'évolution du prix des cartes.
- d'acheter ou vendre des cartes.
- de réserver des offres.
- de créer des ordres automatiques d'achat ou de vente. 
- consulter et administrer les cartes qu'il possède.
- d'offrir une carte à un autre utilisateur.
- de consulter son historique d'activités.

L'application doit rester synchronisée avec le serveur afin d'afficher les informations les plus récentes possibles.

## 3. Acteurs du système

### Utilisateur authentifié

L'utilisateur est l'acteur principal de l'application.

Selon ses actions, il peut jouer plusieurs rôles :

- Collectionneur : consulte et gère sa collection.
- Acheteur : achète ou réserve des cartes.
- Vendeur : met des cartes en vente.
- Donateur : offre des cartes à d'autres utilisateurs.

L'utilisateur authentifié est l'acteur principal du système. Selon les actions qu'il réalise, il peut consulter sa collection, acheter, vendre, réserver ou offrir des cartes.

## 4. Fonctionnalités principales

L'application doit permettre :

### Gestion du compte

- Connexion.
- Conservation sécurisée du jeton d'authentification.
- Restauration de session.
- Déconnexion.

### Catalogue

- Consultation des cartes disponibles.
- Recherche de cartes.
- Filtrage par marque.
- Filtrage par modèle.
- Filtrage par rareté.

### Consultation d'une carte

- Affichage des informations détaillées.
- Consultation du cours actuel.
- Consultation des offres disponibles.
- Affichage des mises à jour de prix.

### Transactions

- Achat d'une carte.
- Vente d'une carte.
- Réservation d'une offre.
- Annulation d'une réservation lorsque cela est autorisé.

### Ordres automatiques

- Création d'ordres d'achat.
- Création d'ordres de vente.
- Consultation des ordres.
- Modification ou annulation des ordres.

### Portefeuille

- Consultation des cartes possédées.
- Consultation de la valeur totale du portefeuille.
- Affichage des gains et pertes.

### Cadeaux et activité

- Offrir une carte à un autre utilisateur.
- Consulter l'historique des actions réalisées.
- Consulter les notifications importantes.

## 5. Objets métier principaux

L'étude du cahier des charges fait apparaître plusieurs objets importants.

### Utilisateur

Représente une personne utilisant l'application.

### CarteAutomobile

Représente une carte numérique associée à un véhicule.

### Exemplaire

Représente une occurrence unique d'une carte possédée par un utilisateur.

### Offre

Représente une carte mise en vente sur le marché.

### Réservation

Représente le blocage temporaire d'une offre pour un utilisateur.

### OrdreConditionnel

Représente une demande d'achat ou de vente automatique selon un seuil de prix.

### Transaction

Représente une opération d'achat, de vente ou de transfert.

### Portefeuille

Représente l'ensemble des cartes possédées par un utilisateur.

### Notification

Représente un événement transmis à l'utilisateur.

## 6. Règles métier importantes

Le fonctionnement de l'application est soumis à plusieurs règles :

- Le cours officiel d'une carte est calculé uniquement par le serveur.
- L'application ne doit jamais calculer elle-même le prix d'une carte.
- Une transaction n'est réussie que si le serveur la valide.
- Une réservation possède une date d'expiration.
- Une carte engagée dans une opération incompatible ne peut pas être utilisée dans une autre opération.
- Les montants doivent être gérés avec le type decimal.
- Les prix affichés doivent correspondre aux données fournies par l'API.
- L'application doit empêcher les doubles transactions.

## 7. Contraintes techniques

Le projet doit respecter les contraintes suivantes :

- Architecture MVVM.
- Utilisation de l'injection de dépendances.
- Communication avec une API REST.
- Gestion de données au format JSON.
- Stockage sécurisé des jetons via SecureStorage.
- Gestion des mises à jour en temps réel des cours et des événements métier selon le mécanisme fourni par l'API.
- Séparation entre les pages, les ViewModels et les services.

## 8. Conclusion

Cette application a pour objectif de permettre la gestion complète d'une collection de cartes automobiles numériques. L'utilisateur doit pouvoir consulter le marché, suivre l'évolution des prix, réaliser des transactions et gérer sa collection personnelle. L'ensemble des données métier et des décisions importantes est contrôlé par le serveur, tandis que l'application mobile assure l'affichage, les interactions utilisateur et la communication avec l'API.