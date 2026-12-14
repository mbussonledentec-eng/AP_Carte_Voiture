# Dossier de conception — APCommun (cartes automobiles, .NET MAUI)

Livrable 4 du §15.1 du cahier des charges, avec la matrice de traçabilité (livrable 6). Version du projet : **1.3 (version commune unique)**. Les diagrammes décrivent l'architecture et les interactions de la version finale (§18).

## Contenu

| Document | Section du cahier | Fichier |
|---|---|---|
| Analyse du projet (acteurs, fonctions, objets métier) | §1 à §5 | `Analyse/Analyse_Projet_Groupe.md` |
| Diagramme de contexte | §9.1 | `Uml/01_Contexte` |
| Diagramme de cas d'utilisation | §9.1 | `Uml/02_Cas_Utilisation` |
| Diagramme de classes du domaine (entités, objets de transfert, services) | §8, §9.1 | `Uml/03_Classes` |
| Diagramme de composants (architecture réellement codée) | §9.1, §13 | `Uml/04_Composants` |
| Séquence 1 — Connexion et restauration de session | §9.2 | `Uml/05_Sequence_Connexion` |
| Séquence 2 — Catalogue et cours en temps réel | §9.2 | `Uml/06_Sequence_Catalogue` |
| Séquence 3 — Achat ou réservation | §9.2 | `Uml/07_Sequence_Achat_Reservation` |
| Séquence 4 — Ordre automatique | §9.2 | `Uml/08_Sequence_Ordre_Automatique` |
| Séquence 5 — Offrir une carte | §9.2 | `Uml/09_Sequence_Offrir_Carte` |
| États — Offre de vente | §8.2, §9.1 | `Uml/10_Etat_Offre` |
| États — Réservation | §8.2, §9.1 | `Uml/11_Etat_Reservation` |
| États — Ordre conditionnel | §8.2, §9.1 | `Uml/12_Etat_Ordre_Conditionnel` |
| États — Connexion temps réel | §8.2, §9.1 | `Uml/13_Etat_Connexion_Temps_Reel` |
| Activité — Achat d'une carte (de la sélection à la synchronisation) | §9.1 | `Uml/14_Activite_Achat_Carte` |
| Déploiement | §9.1, §12 | `Uml/15_Deploiement` |
| États — Transaction d'achat (complément) | §8.2 | `Uml/16_Etat_Transaction` |
| Correspondance diagrammes → code | §16 | `Uml/Correspondance_Diagrammes_Code.md` |
| Historique des corrections des diagrammes | — | `Uml/Corrections_UML.md` |
| Dictionnaire des données | §9.3 | `Dictionnaire.md` |
| Catalogue des erreurs | §9.3 | `CatalogueErreurs.md` |
| Journal des décisions d'architecture (DA-01 à DA-30) | §9.3 | `JournalDecisions.md` |
| Contrats d'interfaces | §9.3 | `ContratsInterfaces.md` |
| Matrice de traçabilité | §9.1, §15.1-6 | `Matrice/Matrice_de_tracabilite.md` |
| Fiche de recette à remplir (annexe B) et rapport d'exécution des tests | §14.1, §15.1-5 | `Recette/Fiche_de_recette.md`, `Recette/rapport-tests.html` |
| Procès-verbal d'exécution sur appareil (deux comptes, captures, version, résultats) — **à remplir** | §14.1, §15 | `Recette/Proces_verbal_recette.md` |
| Revue statique des risques 1.3 (nullabilité, `async void`, accessibilité, réseau, arrière-plan) | ENF006, §12 | `Recette/Revue_statique_1.3.md` |

Dans le dossier de l'application (`APCommun/`) : `README.md` (installation, configuration, limites), `docs/PLAN_DE_TESTS.md` (plan de tests, données de test, fiche de recette REC01 à REC15), `docs/GUIDE_UTILISATEUR.md`, `docs/DEMONSTRATION.md`, `docs/SECURITE.md` (analyse des menaces). Les tests automatisés sont dans le projet `APCommun.Tests`.

## Lire les diagrammes

Chaque diagramme existe en deux fichiers : le `.drawio` (le dessin) et le `.md` (son explication : participants, scénarios, transitions, tests liés). Pour ouvrir un `.drawio` : https://app.diagrams.net (Fichier → Ouvrir depuis l'appareil) ou l'extension « Draw.io Integration » de VS Code. Pour l'insérer dans un rapport : Fichier → Exporter en PNG ou PDF.

Chaque diagramme porte, dans le bloc gris du bas, un titre, la version du projet, les exigences concernées et une légende (§9).

## Ordre de lecture conseillé

1. Analyse, contexte et cas d'utilisation : ce que fait l'application et où s'arrête le projet.
2. Classes et composants : comment le code est organisé.
3. Séquences, états et activité : comment se déroulent les parcours, y compris les erreurs.
4. Dictionnaire, erreurs, contrats et décisions : les détails techniques et leurs justifications.
5. Matrice de traçabilité : la preuve que chaque exigence est réalisée et testée.

## Remarque

`Doc perso/Documentation_Code_Manoa.md` décrit une étape intermédiaire du projet (page d'accueil et profil temporaires, aujourd'hui remplacés par le Marché et les Paramètres). Elle est conservée comme historique de travail et ne décrit pas la version remise.
