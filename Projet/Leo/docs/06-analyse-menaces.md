# Analyse des menaces

**Version 1.0.0.** Méthode simple (STRIDE allégé) sur les six scénarios minimaux de la section 12. Gravité × vraisemblance : F (faible) / M (moyenne) / É (élevée), après mesures.

## Actifs et frontières
Actifs : jetons de session, solde et collection de l'utilisateur, intégrité des transactions. Frontières : appareil (confiance 1) · réseau public (non fiable) · serveur fourni (confiance 2, hors périmètre). Le serveur reste **autoritaire** (validation, prix, exécution).

| # | Menace | Scénario | Mesures dans l'application | Preuve | Risque résiduel |
|---|---|---|---|---|---|
| T1 | **Vol de jeton** | Lecture des préférences, journaux, sauvegardes cloud, captures de diagnostic | Jetons uniquement dans `SecureStorage` (Keystore) ; aucune écriture `Preferences`/fichier ; `allowBackup=false` ; jetons et en-tête `Authorization` jamais journalisés ; suppression à la déconnexion ; renouvellement unique | `Tokens_are_written_only_to_the_secure_store`, `Logs_never_contain_tokens_or_passwords` | M→F : appareil rooté ou jeton volé en mémoire (hors périmètre mobile) ; durée de vie courte du jeton côté serveur |
| T2 | **Usurpation d'identité** | Reprise de session sur un appareil partagé ; rejeu d'un jeton expiré | Déconnexion qui vide tout, retour arrière sans écran authentifié, expiration → retour connexion, message de connexion **générique** (ne révèle pas si l'identifiant existe) | `Logout_removes_…`, `Rejected_credentials_give_one_generic_message…` | M : pas de verrouillage biométrique (hors périmètre) ; politique de mot de passe côté serveur |
| T3 | **Répétition d'une transaction** | Double appui, relance après délai, rejeu réseau | Commande exclusive, bouton neutralisé, **clé d'idempotence par intention** conservée tant que le résultat est inconnu, aucune relance automatique des écritures, relecture de l'état serveur | `Double_tap_on_buy_sends_only_one_request`, `Unknown_outcome_keeps_the_same_idempotency_key…`, `Write_is_never_retried_automatically` | F si le serveur applique l'idempotence ⚠ (à confirmer) |
| T4 | **Falsification d'un prix affiché** | Événement forgé/rejoué, prix périmé présenté comme en direct | Prix = valeur serveur reçue en TLS ; événements antérieurs ignorés (version/horodatage) ; péremption signalée dès que le flux n'est pas connecté ; la décision d'exécution reste serveur (le prix affiché n'engage rien) | `Late_quote_does_not_overwrite_a_newer_one`, `Lost_stream_marks_…`, `Out_of_order_quote_is_ignored` | F : un prix affiché ne déclenche aucune transaction sans validation serveur |
| T5 | **Accès au cache d'un autre compte** | Changement de compte sur le même appareil | Cache **en mémoire**, clé de portée = compte, vidé à la déconnexion et au changement de portée ; aucune donnée sur disque | `Cache_is_isolated_per_account`, `Logout_removes_…` | F |
| T6 | **Interception réseau** | Réseau hostile, proxy, attaque de l'homme du milieu | HTTPS obligatoire (validation au démarrage), clair-texte interdit par le manifeste, SignalR sur TLS ; pas de contournement de la validation du certificat | `Only_https_is_accepted_except_for_an_explicitly_allowed_local_host` | M : pas d'épinglage de certificat (non demandé ; option de durcissement) |

## Autres risques traités
- **Injection / URL** : paramètres encodés par `QueryBuilder`, identifiants typés `Guid` dans les chemins ; les textes distants sont affichés comme texte (jamais interprétés comme balisage).
- **Fuite d'informations internes** : messages utilisateur issus de `ErrorCatalog`, détails techniques uniquement en journal sans secret (`Technical_server_messages_are_never_shown_to_the_user`).
- **Dépôt** : `.gitignore` (bin/obj/.vs/clés/`appsettings.Local.json`) ; aucun identifiant de test ni URL privée committés.
- **Données personnelles** : seuls identifiant, nom affiché et solde sont conservés (stockage sécurisé), aucun autre.

## Recommandations de durcissement (hors périmètre minimal)
Épinglage de certificat, verrouillage biométrique de l'application, durée de vie plus courte du jeton d'accès, détection d'appareil rooté.
