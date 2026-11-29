# Catalogue des erreurs

**Version 1.0.0.** Implémenté dans `APCommun/Resources/ErrorCatalog.cs` ; toute erreur technique est traduite en message utilisateur + action de reprise.
Le **message technique du serveur n'est jamais affiché** (test `Technical_server_messages_are_never_shown_to_the_user`). Les codes métier sont comparés sans casse ni séparateurs
(`OFFER_NOT_AVAILABLE` = `OfferNotAvailable`) : **la liste exacte des codes du serveur doit être confirmée par l'encadrant** (validation du cahier des charges).

## 1. Erreurs par statut HTTP ou cause technique

| Cas | `ApiErrorKind` | Titre affiché | Message utilisateur | Action de reprise | Réessai automatique | Journalisation autorisée |
|---|---|---|---|---|---|---|
| Aucun réseau | `Network` | Réseau indisponible | Impossible de joindre le serveur. Vérifiez votre connexion. | Réessayer | GET : 1 fois | Niveau Warning : méthode, chemin sans paramètres, nature, tentative, identifiant de corrélation |
| Délai dépassé | `Timeout` | Délai dépassé | Le serveur met trop de temps à répondre. | Réessayer | GET : 1 fois ; écriture : **jamais** | idem |
| 400, 422 | `Validation` | Saisie invalide | Corrigez la saisie : *(3 premières erreurs de validation)* | Corriger la saisie | non | Statut, corrélation |
| 401 | `Unauthorized` | Session expirée | Reconnectez-vous pour continuer. | Se reconnecter | **1 renouvellement de jeton**, puis rejeu unique ; jamais de boucle | Statut, corrélation (aucun jeton) |
| 403 | `Forbidden` | Action non autorisée | Vous n'avez pas le droit d'effectuer cette action. | Actualiser | non | Statut, corrélation |
| 404 | `NotFound` | Élément introuvable | Cet élément n'existe plus. | Actualiser | non | Statut, corrélation |
| 409 | `Conflict` | Conflit | L'état a changé côté serveur pendant votre action. | Actualiser | non | Statut, code, corrélation |
| 429 | `RateLimited` | Trop de requêtes | Patientez quelques secondes avant de réessayer. | Réessayer plus tard | non | Statut, corrélation |
| 500, 501… | `Server` | Serveur indisponible | Le serveur rencontre un problème. Réessayez dans un instant. | Réessayer | GET : 502/503/504 une fois ; écriture : jamais | Statut, corrélation |
| JSON invalide / vide inattendu | `InvalidResponse` | Réponse inattendue | Le serveur a renvoyé une réponse inexploitable. | Réessayer | non | Corps **non** journalisé |
| Annulation par l'appelant (écran quitté, recherche remplacée) | — (`OperationCanceledException`) | *(aucun)* | *(ignorée silencieusement)* | — | — | Aucune |

**Résultat inconnu** (`ApiException.IsOutcomeUnknown` : réseau, délai, 5xx) : pour toute écriture, l'écran garde la clé d'idempotence, relit l'état serveur et propose une relance **avec la même clé** (RM006, section 7.3).

## 2. Erreurs métier (code API reconnu)

| Fragment de code normalisé | Titre | Message | Action | Relecture automatique | Exigence |
|---|---|---|---|---|---|
| `insufficient`, `balance`, `funds` | Solde insuffisant | Votre solde ne permet pas cette opération. | Choisir une offre moins chère | non | EF036 |
| `reservationexpired` | Réservation expirée | La réservation n'est plus valable. | Actualiser l'offre | **oui** | EF036, RM004 |
| `offernotavailable`, `offerunavailable`, `offersold`, `alreadysold` | Offre indisponible | Cette offre n'est plus disponible : un autre membre l'a peut-être achetée. | Actualiser les offres | **oui** | EF036, §7.3 |
| `offerexpired` | Offre expirée | Cette offre a expiré. | Actualiser les offres | **oui** | EF036 |
| `owner`, `notowned`, `copynot` | Conflit de propriété | Cet exemplaire ne vous appartient plus ou est déjà engagé. | Actualiser le portefeuille | **oui** | EF036, RM003 |
| `recipient`, `usernotfound`, `beneficiar` | Bénéficiaire introuvable | Aucun membre ne correspond à cet identifiant. | Vérifier l'identifiant | non | RM009 |
| `price` + `changed`/`revised` | Prix modifié | Le prix a changé. Vérifiez le nouveau montant avant de confirmer. | Confirmer à nouveau | **oui** | §7.3 |
| `ordernotmodifiable`, `orderexecuted`, `orderalready` | Ordre non modifiable | Cet ordre a déjà été exécuté ou n'est plus modifiable. | Actualiser les ordres | **oui** | EF043, RM007 |
| `engaged`, `locked`, `incompatible` | Carte engagée | Cette carte est déjà engagée dans une autre opération. | Actualiser le portefeuille | **oui** | EF061, RM003 |
| `invalidcredentials`, `badcredentials`, `loginfailed` | Connexion refusée | Identifiant ou mot de passe incorrect. | Vérifier la saisie | non | EF001 |
| `usernametaken`, `alreadyexists`, `duplicateuser` | Identifiant déjà pris | Cet identifiant est déjà utilisé. | Choisir un autre identifiant | non | EF001 |
| *autre code* | selon le statut HTTP (tableau 1) | — | — | — | — |

Format d'erreur attendu (annexe A) : `{ "code": "OFFER_NOT_AVAILABLE", "message": "...", "correlationId": "...", "errors": [] }` ; le client lit aussi `errorCode`, `detail`, `title`, `traceId`.

## 3. Règles de journalisation (ENF008, section 12)

- **Autorisé** : niveau, méthode HTTP, **chemin sans paramètres de requête**, statut, durée, nature de l'erreur, identifiant de corrélation, tentative.
- **Interdit** : mots de passe, jetons (accès et renouvellement), en-tête `Authorization`, corps des requêtes et réponses, données personnelles complètes.
- Vérifié par le test `ApiClientTests.Logs_never_contain_tokens_or_passwords`.
