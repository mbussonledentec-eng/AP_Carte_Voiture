# Corrections apportées aux diagrammes UML

## 000. Mise à jour 1.3 — version commune unique : changement de compte et achats fiabilisés

| Mise à jour | Fichiers |
|---|---|
| Version portée à **1.3 (version commune unique)** dans chaque légende | tous |
| Achat : réponse inconnue → rejeu automatique de `POST /orders/buy` avec la **même** clé, reçu exact renvoyé par le serveur ; plus de lecture de l'historique (`VerifierAchatAsync` supprimée) ; refus au rejeu → message prudent | 07, 14, 16 |
| Déconnexion : `Session.Vider()` augmente `Generation` et envoie `Videe` (onglets vidés, réponses de l'ancien compte ignorées) | 05 |
| Composants : `VueModeleCompte`, `Generation` / `Videe` de la session, reprise réseau dans `App` | 04 |

## 00. Mise à jour 1.2 — fusion des deux versions du code (décembre 2026)

| Mise à jour | Fichiers |
|---|---|
| Composants : services injectés (`IHorloge`, `INavigationService`, `IDialogueService`, `ICacheCatalogue`, interfaces MAUI), plus d'instance statique, bandeaux et `LiaisonSession`, `CatalogueErreurs`, relance des GET | 04 |
| Catalogue : cache fichier par compte, reprise du chargement, annulation à la sortie de l'écran | 06 |
| Achat : réponse inconnue → `VerifierAchatAsync` (historique) avant la relance avec la même clé ; statut final en liste blanche | 07, 14, 16 |
| Ordre : quantité (1 à 99) ; confirmation de l'annulation par `IDialogueService` | 08 |
| Classes : paquet Services complété | 03 |

## 0. Mise à jour 1.1 — alignement sur la version remise (décembre 2026)

Le §9 demande que le dossier de conception « corresponde à la version remise ». Cette mise à jour aligne les diagrammes sur le code final :

| N° | Mise à jour | Fichiers |
|---|---|---|
| A | Version portée à **1.2 (version remise)** dans chaque légende | tous |
| B | Plus de page d'accueil : après connexion, l'application ouvre le Marché (`//CartePage`) ; `AccueilPage` et `AccueilVueModele` retirés ; `BientotPage` ajoutée | 04, 05 |
| C | Composant **APCommun.Tests** (doubles, faux serveur HTTP) et `HttpClient` injecté | 04 |
| D | Renouvellement refusé : événement `SessionExpiree` → `App` → retour à `//Connexion` (EF003, REC15) | 05 |
| E | Pagination conforme au code (boucle de pages dans `ChargerCartesAsync`, lots de 20 à l'écran), resynchronisation par `RecupererCartesAsync` | 06 |
| F | Achat : `Choisir`, étape de confirmation, `ConfirmerAchatCommand`, statut final + identifiant (RM005), solde relu ; exceptions nommées `ApiException(402/409/410)` | 07 |
| G | Ordre : confirmation de l'annulation (UX006), `409` en annulation concurrente, relecture par `RecupererOrdresAsync`, pas d'événement `order.expired` / `order.rejected` (hors contrat) | 08 |
| H | Cadeau : codes `409` / `404` et messages réels | 09 |
| I | Offre : état initial **Brouillon** (§8.2), achat immédiat Active → Vendue, Réservée → Active, modification du prix en transition interne | 10 |
| J | Réservation : refus du serveur depuis Demandée, compte à rebours en transition interne | 11 |
| K | Ordre : modification en transition interne, note sur l'annulation concurrente | 12 |
| L | Activité refaite d'après le code : contrôles locaux, relecture de l'offre, boucle « résultat inconnu » avec la même clé, synchronisation | 14 |
| M | **Nouveau** diagramme d'états de la transaction (§8.2) | 16 |
| N | Classes : paquets « Objets de transfert » et « Services » (§9.1 : distinguer entités, objets de transfert et services) | 03 |
| O | Cas d'utilisation : « Consulter l'historique d'une carte » (EF054) étend « Consulter l'historique » | 02 |
| P | Points « à vérifier » de la table de correspondance résolus | Correspondance |

Les sections suivantes décrivent la correction précédente (version 1.0).

Les fichiers de ce dossier remplacent ceux du dossier `Uml` d'origine (qui n'est pas modifié). Les `.drawio` s'ouvrent dans draw.io (app.diagrams.net ou l'extension VS Code).

## 1. Ce qui a été corrigé

| N° | Correction | Fichiers |
|---|---|---|
| 1 | Titre, version du projet, exigences concernées et légende ajoutés sur **chaque** diagramme (bloc gris sous le diagramme) | tous |
| 2 | Diagramme de cas d'utilisation **créé** (acteurs, extensions, inclusions, préconditions). Dans l'ancien `.md`, « Se déconnecter » était associé à `POST /auth/refresh` : c'est faux, la déconnexion supprime les jetons en local | 02 |
| 3 | Noms des pages, ViewModels et méthodes de services alignés sur le code (voir `Correspondance_Diagrammes_Code.md`) | 04 à 09 |
| 4 | Clé de stockage `"jwt"` remplacée par `auth.access` et `auth.refresh` | 05 |
| 5 | Séquence connexion : ajout du **renouvellement du jeton** (`POST /auth/refresh`, une seule tentative) | 05 |
| 6 | Séquence catalogue : ligne de vie **Cache** ajoutée ; recherche et écran quitté documentés tels qu'ils sont codés | 06 |
| 7 | Séquence achat : `Idempotency-Key` ajoutée, cas **prix modifié** et **réponse inconnue** ajoutés ; `GET /offers` corrigé en `GET /cards/{id}/offers` (annexe A) | 07 |
| 8 | Séquence ordre : cas **annulation concurrente** ajouté | 08 |
| 9 | Séquence cadeau : `Idempotency-Key` et cas **réponse inconnue** ajoutés | 09 |
| 10 | Diagrammes d'états : chaque transition suit maintenant « événement [garde] / résultat » | 10 à 13 |
| 11 | Connexion temps réel : état **Arrêtée** ajouté (cahier §8.2, `EtatTempsReel.Arrete`) avec ses transitions | 13 |
| 12 | Activité : décision **Réponse reçue ?** (erreur réseau ou délai dépassé) ajoutée | 14 |
| 13 | Classes : cardinalités, énumérations des statuts (§8.2) et invariants ajoutés ; classe Notification replacée dans la page (elle était à x = −320, hors zone) | 03 |
| 14 | Composants refait d'après l'architecture réellement codée (interfaces, ServiceApi, ServiceTempsReel, Session, injection) | 04 |
| 15 | Déploiement : cibles « Android / iOS / Windows » (le projet cible aussi Windows) et deux **frontières de confiance** ajoutées | 15 |
| 16 | Contexte : cibles corrigées, **périmètre étudiant** et serveur hors périmètre encadrés | 01 |
| 17 | Fichiers renommés et numérotés ; doublon `Diagramme_Connexion.drawio` (version simplifiée) supprimé ; fautes `Digramme_Context` et `Deploiment` corrigées | tous |

## 2. À vérifier dans draw.io

Je n'ai pas pu ouvrir les diagrammes dans draw.io. J'ai vérifié que les fichiers sont valides (XML, aucun identifiant en double, aucun lien cassé), mais pas leur rendu. À contrôler visuellement :

- les étiquettes des transitions (maintenant sur trois lignes) dans les diagrammes d'états : elles peuvent se chevaucher, à déplacer à la main ;
- le tracé des nouvelles flèches de l'état « Arrêtée » (13) ;
- la mise en page des diagrammes 02 (cas d'utilisation) et 04 (composants), générés automatiquement ;
- la position des cardinalités sur le diagramme de classes (03) et des deux paquets ajoutés à droite ;
- les diagrammes 14 (activité, refait) et 16 (transaction, nouveau), générés automatiquement ;
- les nouvelles transitions des états 10, 11 et 12 (étiquettes à déplacer si elles se chevauchent).

## 3. Ce que je n'ai pas modifié, faute de certitude

| Point | Pourquoi |
|---|---|
| Transition Réservée → Active (offre) | Ajoutée en 1.1 comme conséquence du §7.3 ; la règle exacte reste celle du serveur (à confirmer avec l'encadrant) |
| Annulation d'un ordre « En cours d'exécution » | Idem : règle exacte du serveur inconnue |
| Événements `order.expired` et `order.rejected` (séquence 08) | Absents du contrat minimal, conservés mais signalés |
| Codes d'erreur métier cités dans les séquences (`409`, `404`…) | Le contrat réel peut en utiliser d'autres |
| ~~Noms de certaines commandes~~ | Résolu en 1.1 : voir la table de correspondance |

## 4. Écarts entre le cahier et le code (à ne pas cacher)

- **Annulation d'une recherche** (§9.2, séquence catalogue) : dans le code, la recherche est un filtre local sur le catalogue déjà chargé. Il n'y a pas de requête de recherche à annuler. Le seul `CancellationToken` sert à la surveillance de fraîcheur du cours. Le diagramme décrit le comportement réel ; si le cahier est lu strictement, c'est un point à justifier dans le journal des décisions.
- **Interrogation du statut d'une transaction** à réponse inconnue (§7.3) : non codée ; la reprise réutilise seulement la même clé d'idempotence.
- **Code métier `code` de l'API** : non lu par le client (voir `CatalogueErreurs.md`).

## 5. Rectification d'une remarque précédente

J'avais indiqué que le `.md` et le dessin de l'état « Réservation » étaient en désaccord sur la transition vers « Rejetée ». C'était inexact : les deux placent « Rejetée » après « Active ». Rien à corriger sur ce point.
