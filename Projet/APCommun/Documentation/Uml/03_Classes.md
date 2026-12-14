# Diagramme de classes du domaine

Version du projet : 1.3 (version commune unique) — Exigences : RM001 à RM012, §8.1, §8.2. Fichier : `03_Classes.drawio`.

## Objectif
Représenter les entités du domaine, leurs relations (avec cardinalités), les valeurs d'état et les invariants. Deux paquets, à droite du diagramme, distinguent les **objets de transfert** (classes C# du dossier `Models/`) et les **services** (contrats du dossier `Services/`), comme le demande le §9.1. Détails : `../ContratsInterfaces.md` et `../Dictionnaire.md`.

## Classes
| Classe | Attributs |
|---|---|
| Utilisateur | Id, Username, DisplayName |
| Portefeuille | ValeurTotale, Gain, Perte |
| Exemplaire | Id, Etat |
| CarteAutomobile | Id, Marque, Modele, Variante, Annee, Rarete, Circulation |
| Cours | Prix, Devise, Variation, Horodatage |
| Offre | Id, Prix, Statut, DateCreation |
| Reservation | Id, Expiration, Statut |
| OrdreConditionnel | Id, Type, Seuil, Quantite, Expiration, Statut |
| Transaction | Id, Type, Montant, Date, Statut, Idempotence |
| Notification | Id, Type, Message, Date, EtatLu |

## Relations et cardinalités
| Relation | Cardinalité |
|---|---|
| Utilisateur — Portefeuille | 1 — 1 |
| Portefeuille — Exemplaire | 1 — * |
| Exemplaire — CarteAutomobile | * — 1 |
| CarteAutomobile — Cours | 1 — 1 (cours courant) |
| Exemplaire — Offre | 1 — 0..1 |
| Offre — Reservation | 1 — 0..1 |
| Utilisateur — OrdreConditionnel | 1 — * |
| Utilisateur — Transaction | 1 — * |
| Utilisateur — Notification | 1 — * |

## Énumérations (§8.2)
- **StatutOffre** : Brouillon, Active, Réservée, Vendue, Retirée, Expirée.
- **StatutReservation** : Demandée, Active, Confirmée, Annulée, Expirée, Rejetée.
- **StatutOrdre** : Actif, EnCoursExécution, Exécuté, Annulé, Expiré, Rejeté.
- **StatutTransaction** : Demandée, EnTraitement, Réussie, Échouée, ÉtatInconnuÀVérifier.

## Invariants
- RM003 : une carte vendue, réservée ou offerte ne peut pas être engagée dans une autre opération incompatible.
- RM004 : une réservation a une date d'expiration ; après cette date, l'état est relu avant toute confirmation.
- RM005 : une transaction n'est réussie que si le serveur renvoie un statut final positif et un identifiant.
- RM010 et RM012 : valeurs du portefeuille issues du serveur, montants en `decimal`.

## Correspondance domaine → objets de transfert (code)
| Entité du domaine | Classe(s) du code | Remarque |
|---|---|---|
| Utilisateur | `Moi` | profil et solde (`GET /auth/me`) |
| CarteAutomobile | `Carte` | le cours est dans `Carte.Cours` |
| Cours | `CoursCarte`, `PointCours` (historique) | `Version` sert à ignorer un événement ancien |
| Offre | `Offre` | `Expiree`, vendeur (`VendeurId`, `VendeurUsername`) |
| Reservation | `Reservation` | `EstActive`, compte à rebours |
| OrdreConditionnel | `OrdreAuto` | `StatutLibelle` couvre les 6 états du §8.2 ; `PeutEtreModifie` (RM007) |
| Exemplaire, Portefeuille | `PositionPortefeuille`, `CartePossedee`, `LigneGarage` | `LigneGarage` regroupe les exemplaires d'une carte et calcule gain, perte et % pour l'affichage |
| Transaction | `Recu` (achat), `LigneHistorique` (historique) | référence = identifiant de transaction (RM005) |
| Notification | `NotificationApi` | `Lue` |
| (erreur) | `ApiException` | `Statut`, `Titre` (message traduit) |
| (temps réel) | `CoursRecu`, `OffreModifiee`, `ReservationModifiee`, `OrdreExecute`, `CadeauRecu` | annexe A |

Les statuts sont reçus en texte (`"active"`, `"executed"`…) puis traduits en libellés ; les énumérations du diagramme sont le modèle conceptuel, pas des `enum` C#.
