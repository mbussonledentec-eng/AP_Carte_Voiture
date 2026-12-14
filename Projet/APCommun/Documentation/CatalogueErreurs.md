# Catalogue des erreurs

Document de la section 9.3 du cahier des charges (catalogue des erreurs). Il décrit, pour chaque situation d'erreur, ce que reçoit l'application, ce que voit l'utilisateur, l'action de reprise et ce qui peut être journalisé.

Version du projet : 1.3 (version commune unique) — Exigences concernées : EF003, EF036, UX002, ENF005, ENF008, RM004 à RM006, RM007.

## 1. Principe de traitement

1. Toute erreur HTTP est transformée en `ApiException` (propriétés `Statut`, `Code`, `Titre`, `Reprise`, `CorrelationId`, `Erreurs`) par `ServiceApi.CreerErreur`.
2. Si le serveur fournit un **code métier connu**, `Services/CatalogueErreurs.cs` donne le titre, le message et l'action de reprise (§2.1 ci-dessous). Sinon, `ApiException.Traduire(statut, message)` choisit un texte de `Resources/Textes/Textes.resx` (ENF009) et `CatalogueErreurs.RepriseParStatut` l'action de reprise. Le détail technique d'une erreur 5xx n'est jamais affiché ; sa référence de corrélation l'est.
3. Le ViewModel affiche l'erreur dans l'état d'écran **Erreur** ou **Hors ligne** et propose l'action de reprise (UX002).
4. Le journal technique (`Services/Journal.cs`) ne reçoit que la méthode, le chemin sans paramètres, le statut et l'identifiant de corrélation (ENF008, section 12).

Ordre de décision de `Traduire` : d'abord le statut 402, puis 410, puis 409 ou un mot-clé du message serveur, ensuite le tableau par statut. Un mot-clé du message (« insufficient », « solde », « balance », « expire », « reserved », « sold », « vendu ») prime donc sur un statut générique.

## 2. Format d'erreur reçu

Le contrat recommande `{ "code", "message", "correlationId", "errors": [] }` (annexe A). Le client lit les quatre champs : `code` (ou `errorCode`), `message` (ou `error`, `detail`, `title`), `correlationId` (sinon l'en-tête de la réponse, sinon le `X-Correlation-Id` envoyé) et `errors` (liste ou objet « champ → messages »). Voir DA-12.

### 2.1 Par code métier

Les codes ci-dessous sont les codes **attendus** (l'annexe A donne l'exemple `OFFER_NOT_AVAILABLE`) ; les codes réels du serveur sont à confirmer avec l'encadrant.

| Code API | Titre affiché | Message | Action de reprise |
|---|---|---|---|
| `OFFER_NOT_AVAILABLE` | Offre indisponible | Cette offre vient d'être vendue, réservée ou retirée. | Actualisez la liste des offres et choisissez-en une autre. |
| `OFFER_EXPIRED` | Offre expirée | Cette offre n'est plus valable. | Actualisez la liste des offres. |
| `INSUFFICIENT_FUNDS` | Solde insuffisant | Votre solde ne permet pas cette opération. | Choisissez une offre moins chère ou vendez une carte. |
| `RESERVATION_EXPIRED` | Réservation expirée | Le délai de la réservation est dépassé. | Actualisez l'offre puis réservez-la de nouveau. |
| `NOT_OWNER` | Carte non possédée | Vous ne possédez plus cet exemplaire. | Actualisez votre garage. |
| `CARD_LOCKED` | Carte engagée | Cette carte est déjà engagée dans une vente, une réservation ou un ordre. | Retirez l'offre ou l'ordre concerné, puis réessayez. |
| `ORDER_NOT_MODIFIABLE` | Ordre non modifiable | Cet ordre a déjà été exécuté, annulé ou a expiré. | Actualisez la liste des ordres pour voir son état final. |
| `USER_NOT_FOUND` | Bénéficiaire introuvable | Aucun membre ne porte cet identifiant. | Vérifiez l'identifiant saisi. |
| `VALIDATION_ERROR` | Saisie invalide | Une valeur saisie n'est pas acceptée par le serveur. | Corrigez les champs indiqués puis réessayez. |
| `RATE_LIMITED` | Trop de demandes | Le serveur limite temporairement vos demandes. | Patientez quelques secondes puis réessayez. |
| `UNAUTHORIZED` | Session expirée | Votre session n'est plus valide. | Reconnectez-vous. |

Les tableaux suivants décrivent le traitement **par statut HTTP**, utilisé quand le serveur ne fournit pas de code connu.

## 3. Catalogue

Légende — **Journalisation** : ce que le journal technique peut contenir pour cette erreur. Dans tous les cas, jamais de mot de passe, de jeton ni d'en-tête d'autorisation.

### 3.1 Erreurs réseau et disponibilité

| Code interne | Déclencheur | Message utilisateur | Action de reprise | Journalisation | Exigences |
|---|---|---|---|---|---|
| `Statut 0` — pas de réseau | `HttpRequestException` | « Connexion impossible » (en connexion : « Impossible de joindre le serveur. ») | Bandeau « ⚠ Hors ligne » ; lecture rejouée jusqu'à 3 fois ; Marché : dernière liste enregistrée affichée (« ⚠ Hors ligne : … ») et reprise du chargement à la page interrompue | `Journal.Erreur` : type d'exception et message technique | ENF005, REC14 |
| `Statut 0` — délai dépassé | `TaskCanceledException` (délai de 15 s, `ConfigurationApi.DelaiRequete`) | « Le serveur ne répond pas. » | Nouvelle tentative manuelle ; aucun rejeu automatique d'une transaction | idem | ENF005 |
| 5xx | Panne ou indisponibilité serveur | « Erreur du serveur » suivi de « (référence xxxxxxxx) » ; jamais le détail interne | Lecture : rejouée jusqu'à 3 fois pour 502, 503, 504 ; sinon réessayer plus tard, l'état d'erreur reste affiché sans écran blanc | Méthode, chemin, statut, corrélation | UX002, §12 |
| Temps réel interrompu | Perte de la connexion SignalR | Bandeau « ⟳ Temps réel interrompu : reconnexion en cours… » ; fiche « ⚠ Cours périmé » | Reconnexion automatique (0, 2, 5, 10 s puis 30 s) puis relecture REST ; secours : relecture du cours toutes les 10 s | Changement d'état du canal | EF023, REC04 |

### 3.2 Authentification

| Code interne | Déclencheur | Message utilisateur | Action de reprise | Journalisation | Exigences |
|---|---|---|---|---|---|
| Identifiants refusés | Échec de `AuthentifierAsync` | « Identifiant ou mot de passe incorrect. » (ne dit pas lequel est faux) | Saisir de nouveau ; le mot de passe n'est pas conservé | `POST auth/login -> 401` seulement | EF001 |
| 401 sur une requête | Jeton expiré ou invalide | « Session expirée » + « Votre session n'a pas pu être renouvelée. Reconnectez-vous pour continuer. » (seulement si le renouvellement échoue) | Un seul renouvellement automatique avec rejeu de la requête, même clé d'idempotence ; sinon événement `SessionExpiree` : `App` efface la session et revient à l'écran de connexion | Statut 401 et chemin | EF003, REC15 |
| Inscription refusée | `POST auth/register` non réussi | Message du serveur nettoyé, à défaut « L'inscription a échoué. » | Corriger l'identifiant ou le mot de passe | Statut, sans le corps de la requête | EF001 |
| 403 | Droit insuffisant | « Action non autorisée » | Action masquée ou désactivée ; aucune reprise | Statut et chemin | section 3 du cahier |

### 3.3 Erreurs métier de marché

| Code interne | Déclencheur | Message utilisateur | Action de reprise | Journalisation | Exigences |
|---|---|---|---|---|---|
| Solde insuffisant | 402, ou message contenant « insufficient », « solde » ou « balance » | « Solde insuffisant » | Choisir une offre moins chère ; le solde est relu | Statut seulement | EF036 |
| Offre expirée | 410, ou message contenant « expire » | « Offre expirée » | Retour à la liste ; l'offre est relue avant toute nouvelle confirmation | Statut seulement | RM004, EF036, REC08 |
| Offre indisponible | 409, ou message contenant « reserved », « réserv », « sold » ou « vendu » | « Offre indisponible » ; sur l'écran d'achat : « Cette offre n'est plus disponible : elle a été vendue, réservée ou retirée. » | Fermer l'attente, rafraîchir les offres | Statut seulement | EF024, REC07 |
| Prix modifié | Prix de l'offre relu différent avant paiement | « Le prix de l'offre a changé : ancien → nouveau. Vérifiez puis confirmez à nouveau. » | Nouvelle confirmation explicite de l'utilisateur | Aucune | RM005, §7.3 |
| Cours périmé à l'achat | Cours non rafraîchi depuis plus de 60 s | « Le cours de cette carte n'est plus à jour. Le prix de l'offre est revérifié avant l'achat. » | L'offre est relue avant l'envoi | Aucune | EF023 |
| Conflit de propriété | Carte déjà vendue, réservée ou engagée (offre, réservation, ordre, cadeau) | Cadeau (409) : « Cette carte est engagée dans une vente, une réservation ou un ordre. Retirez l'offre ou l'ordre concerné, puis réessayez. » ; autres écrans : « Offre indisponible » | Bouton désactivé en amont ; sinon refus expliqué et état relu | Statut seulement | RM003, EF061, REC13 |
| Ordre déjà exécuté | 409 sur l'annulation ou la modification d'un ordre non actif | « Cet ordre n'est plus annulable : il vient sans doute d'être exécuté. État actualisé ci-dessous. » | Relecture de la liste des ordres : l'état réel (« Exécuté ») est affiché, aucune fausse annulation | Statut seulement | RM007, EF043, REC10 |
| Réponse inconnue | Délai dépassé, réseau coupé, 5xx ou statut absent / en attente sur un achat ou un cadeau | Achat : « Achat non confirmé » + « Le serveur n'a pas confirmé l'achat, même après une seconde demande… » ; refus reçu après une demande perdue : « L'offre n'est plus disponible. Votre première demande… a peut-être abouti… » | Achat : la même demande est renvoyée une fois automatiquement avec la même clé `Idempotency-Key` ; le reçu affiché est celui renvoyé par le serveur. Toujours sans réponse : la clé est gardée, « Réessayer » renvoie encore la même demande (RM006, DA-27). Cadeau : même clé à la relance | Chemin et statut | RM005, RM006, §7.3, REC06 |

### 3.4 Erreurs de saisie et de données

| Code interne | Déclencheur | Message utilisateur | Action de reprise | Journalisation | Exigences |
|---|---|---|---|---|---|
| 400 ou 422 | Requête refusée par le serveur | « Demande invalide » | Corriger la saisie signalée | Statut et chemin | EF036 |
| Saisie locale invalide | Prix ou seuil non numérique (`Affichage.TryPrix`), identifiant ou mot de passe vide, bénéficiaire vide | Message de validation sur l'écran (par exemple « Saisissez l'identifiant du bénéficiaire. ») | Corriger avant envoi ; aucun appel réseau | Aucune | EF031, EF040, EF060 |
| 404 | Ressource supprimée | « Élément introuvable » | Retour à la liste | Statut et chemin | — |
| Exemplaire absent | `copyId` absent du portefeuille | Erreur 400 locale : identifiant d'exemplaire absent | Actualiser le garage | Aucune | RM003 |
| Réponse invalide | JSON mal formé ou enveloppe sans `items` ou `totalPages` | « Opération impossible » | Nouvelle tentative ; l'application ne s'arrête pas | `Journal.Erreur` : type d'exception | ENF005 |
| 429 | Trop de requêtes | « Trop de demandes » (code `RATE_LIMITED`), sinon « Opération impossible » | Une lecture est rejouée automatiquement (jusqu'à 3 fois, `Retry-After` respecté) ; sinon « Patientez quelques secondes puis réessayez » | Statut | DA-26 |
| Portefeuille absent | Réponse sans portefeuille | « Le portefeuille est absent. » | Actualiser | Aucune | EF050 |

## 4. Tests associés

Le cahier (§14.2) demande des réponses 400, 401, 403, 404, 409, 422, 429, 5xx, une absence de réseau et un délai dépassé. Chaque situation a un test dans `APCommun.Tests` :

| Situation | Tests |
|---|---|
| 400, 403, 404, 409, 422, 429, 500, 503 | `Section14_2_chaque_code_d_erreur_donne_un_message_utile` (8 cas), `Les_codes_HTTP_sont_traduits`, `Erreur_serveur_traduite_en_ApiException` |
| Mot-clé du message serveur | `Le_message_du_serveur_est_reconnu_meme_avec_un_autre_code`, `Le_detail_de_l_API_est_garde_dans_le_message` |
| Pas de réseau | `Serveur_injoignable_a_la_connexion`, `Reseau_coupe_pendant_l_achat_resultat_inconnu`, `REC14_coupure_pendant_le_chargement_puis_reprise_sans_doublon` |
| Délai dépassé | `Delai_depasse_ApiException_sans_reponse` |
| Identifiants refusés | `EF001_mauvais_mot_de_passe_message_clair` |
| 401 et renouvellement | `EF003_jeton_expire_reconnexion_automatique_une_seule_fois`, `EF003_jeton_toujours_refuse_apres_renouvellement_une_seule_relance`, `REC15_renouvellement_refuse_retour_a_la_connexion_signale_une_fois` |
| Solde insuffisant | `EF036_solde_insuffisant_bloque_avant_l_envoi`, `EF036_solde_insuffisant_message_de_l_API` |
| Offre expirée | `Offre_expiree_avant_confirmation` |
| Offre indisponible, prix modifié | `Offre_vendue_entre_temps_pas_d_achat`, `Prix_change_entre_temps_l_utilisateur_doit_reconfirmer` |
| Conflit de propriété (cadeau), bénéficiaire inconnu | `EF061_REC13_carte_engagee_refus_explique`, `Beneficiaire_inconnu` |
| Ordre déjà exécuté | `REC10_annuler_un_ordre_deja_execute_pas_de_faux_succes` |
| Réponse inconnue | `DA27_reponse_perdue_rejouee_automatiquement_avec_la_meme_cle`, `RM006_reponse_inconnue_meme_cle_au_nouvel_essai` |
| Réponse invalide | `Reponse_incoherente_du_catalogue_refusee`, `RM005_sans_identifiant_de_transaction_pas_de_recu`, `Message_vide_ne_fait_pas_planter` |
| Saisie locale invalide | `TryPrix_refuse_un_prix_vide_nul_ou_negatif`, `EF031_prix_invalide_refuse_avant_envoi`, `EF040_seuil_invalide_refuse`, `EF060_carte_et_beneficiaire_obligatoires` |

| Code métier, corrélation, erreurs de validation | `Annexe_A_le_code_metier_choisit_le_message_et_la_reprise`, `Erreurs_de_validation_lues_champ_par_champ`, `ENF008_chaque_requete_porte_un_identifiant_de_correlation` |
| Lecture rejouée, écriture jamais rejouée | `Lecture_rejouee_apres_une_erreur_passagere`, `POST_jamais_rejoue_automatiquement_sur_503` |
| Achat au résultat inconnu : rejeu avec la même clé, reçu exact, aucune confusion entre deux offres semblables | `DA27_deux_offres_semblables_achetees_coup_sur_coup_ne_sont_jamais_confondues`, `DA27_toujours_sans_reponse_la_cle_est_gardee_pour_le_nouvel_essai` |
| Hors ligne (catalogue enregistré) | `Section2_1_hors_ligne_le_catalogue_enregistre_est_affiche` |

Limite connue : les codes métier réels du serveur restent à confirmer ; sans code connu, le traitement par statut HTTP s'applique.

## 5. Règles de journalisation

- Autorisé : méthode, chemin sans la partie `?…`, statut HTTP, identifiant de corrélation (`X-Correlation-Id`, `X-Request-Id` ou `Request-Id` de la réponse, sinon celui envoyé par l'application), type d'exception, niveau INFO ou ERREUR.
- Interdit : mot de passe, jeton d'accès ou de renouvellement, en-tête `Authorization`, corps de requête, données personnelles complètes.
- Le journal n'écrit que dans la sortie de débogage et seulement en configuration Debug : aucune trace en production.
