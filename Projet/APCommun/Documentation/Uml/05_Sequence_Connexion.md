# Diagramme de séquence — Connexion et restauration de session

Version du projet : 1.3 (version commune unique) — Exigences : EF001 à EF004, EF002, RM011, REC01, REC15. Fichier : `05_Sequence_Connexion.drawio`.

## Participants
Utilisateur, ConnexionPage, ConnexionVueModel, ServiceApi (authentification), SecureStorage, API REST. « ServiceApi » implémente IAuthentificationService, ICatalogueService, ITransactionService, IOrdreService et IActiviteService.

## Scénarios
1. **Restauration au démarrage** (REC01) : `ConnexionPage.OnAppearing` → `RestaurerSessionAsync()` lit `auth.access` et `auth.refresh`, puis `GET /auth/me` valide le jeton ; succès → `DemarrerAsync()` (temps réel) et `GoToAsync("//CartePage")` ; sinon l'utilisateur reste sur ConnexionPage.
2. **Connexion** : `SeConnecterCommand` → `SeConnecterAsync(identifiant, motDePasse)` → `POST /auth/login` → jetons rangés dans `auth.access` et `auth.refresh` → Marché.
3. **Identifiants invalides** : `401` → message « Identifiant ou mot de passe incorrect. », aucun jeton enregistré.
4. **Renouvellement** : sur un `401`, une seule tentative (`POST /auth/refresh`, ou reconnexion avec les identifiants gardés en mémoire) ; succès → requête rejouée avec la même `Idempotency-Key`.
5. **Renouvellement refusé** (REC15) : `ServiceApi` déclenche `SessionExpiree` ; `App` arrête le temps réel, appelle `Deconnexion()` et revient à `//Connexion` avec l'alerte « Session expirée ». Pas de boucle de requêtes, pas de perte silencieuse (EF003).
6. **Déconnexion** : `SeDeconnecterCommand` (ParametresPage, confirmation) → `ArreterAsync()` puis `Deconnexion()` (jetons, cache et réservations locales effacés ; la déconnexion a lieu même si l'arrêt du temps réel échoue) → `Session.Vider()` augmente `Generation` et envoie `Videe` : les onglets restés en mémoire effacent les données du compte, et toute réponse encore en route pour l'ancien compte est ignorée (DA-29) → `GoToAsync("//Connexion")` : le retour arrière ne rouvre pas un écran authentifié (EF004).

## Tests
`EF001_connexion_reussie_jeton_nom_et_solde`, `EF001_mauvais_mot_de_passe_message_clair`, `EF003_jeton_expire_reconnexion_automatique_une_seule_fois`, `REC15_renouvellement_refuse_retour_a_la_connexion_signale_une_fois`, `EF004_deconnexion_efface_la_session`.
