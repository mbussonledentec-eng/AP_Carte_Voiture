# Sécurité et protection des données

Ce document répond à la section 12 du cahier des charges : analyse courte des menaces et
liste des données conservées sur l'appareil.

## 1. Analyse des menaces

| Menace | Risque | Mesures dans l'application | Limite restante |
|---|---|---|---|
| **Vol de jeton** | Quelqu'un utilise la session d'un joueur | Jetons uniquement dans le stockage sécurisé du système (`SecureStorage`, EF002) ; jamais dans les préférences, le journal ou une capture ; effacés à la déconnexion (EF004) ; sauvegarde automatique Android désactivée (`allowBackup="false"`) | Un appareil déverrouillé et compromis reste vulnérable |
| **Usurpation d'identité** | Connexion avec le compte d'un autre | Authentification faite par le serveur ; message d'erreur générique « Identifiant ou mot de passe incorrect » (n'indique pas lequel est faux) ; aucun mot de passe enregistré sur l'appareil | Pas de verrouillage après plusieurs échecs côté client (rôle du serveur) |
| **Répétition d'une transaction** | Achat ou cadeau envoyé deux fois après une coupure réseau | Clé `Idempotency-Key` sur chaque création ; achat à réponse inconnue renvoyé une fois avec la **même** clé, reçu exact renvoyé par le serveur, jamais deviné dans l'historique (RM006, DA-27) ; boutons bloqués pendant l'envoi (EF035) ; reçu seulement avec un identifiant de transaction (RM005) | Le contrat OpenAPI ne décrit pas l'en-tête : il faut confirmer avec l'encadrant que le serveur mémorise le résultat d'une clé |
| **Falsification d'un prix affiché** | Le joueur croit acheter à un autre prix | Le client ne calcule jamais le cours (RM001) ; le serveur fixe le prix final ; événements plus anciens ignorés (numéro de version) ; cours signalé « périmé » s'il n'est plus à jour (EF023) | — |
| **Accès au cache d'un autre compte** | Un 2e joueur voit les données du 1er sur le même appareil | Réservations locales enregistrées avec une clé propre au compte ; cache des cartes, profil et liste du catalogue enregistrée sur l'appareil (un fichier par compte) vidés à la déconnexion ; écrans des onglets vidés (`Session.Videe`) ; réponses réseau et messages temps réel de l'ancien compte ignorés, sans toucher au jeton du nouveau (DA-29) | À confirmer sur l'appareil (procès-verbal PV-01, PV-02, PV-05) |
| **Interception réseau** | Lecture ou modification des échanges | HTTPS uniquement : `ServiceApi` refuse de démarrer avec une adresse non chiffrée (hors machine locale) et Android interdit le trafic non chiffré (`usesCleartextTraffic="false"`) ; jeton REST envoyé dans l'en-tête `Authorization`, jamais dans l'adresse | Le canal temps réel SignalR en WebSocket transmet le jeton dans le paramètre `access_token` de l'adresse (comportement standard de SignalR, protégé par HTTPS mais visible dans d'éventuels journaux du serveur). Pas d'épinglage de certificat |

## 2. Journal technique

- Classe `Services/Journal.cs` : écrit seulement dans la sortie de débogage (builds Debug).
- Contenu : méthode, chemin (sans les paramètres), statut HTTP, identifiant de corrélation (celui du serveur, sinon
  celui envoyé par l'application dans `X-Correlation-Id`).
- Jamais de mot de passe, de jeton ni d'en-tête d'autorisation. `AuthentificationRequete.ToString()`
  masque le mot de passe.
- Les messages affichés à l'utilisateur ne montrent pas les détails internes du serveur.

## 3. Données conservées sur l'appareil

| Donnée | Où | Pourquoi | Durée |
|---|---|---|---|
| Jeton d'accès et jeton de renouvellement | Stockage sécurisé du système | Reprendre la session au lancement (REC01) | Jusqu'à la déconnexion ou l'expiration |
| Réservations créées sur l'appareil | Préférences, clé propre au compte | L'API n'a pas de route « mes réservations » | Effacées à la déconnexion ; les plus vieilles de plus d'un jour sont supprimées |
| Dernière liste du catalogue | Fichier du dossier cache de l'application, un par compte | Afficher des cartes quand le réseau est coupé | Remplacée à chaque chargement réussi ; supprimée à la déconnexion |
| Identifiants saisis | Mémoire uniquement | Renouveler la session si l'API ne fournit pas de jeton de renouvellement | Jusqu'à la déconnexion ou la fermeture de l'application ; jamais écrits sur le disque |

## 4. Points à vérifier dans le dépôt

- Aucun mot de passe, jeton ou adresse privée dans le code (ENF011).
- **Action à faire** : un mot de passe en clair a été signalé dans un dossier personnel du dépôt
  (dossier de Dimitry). Il faut le retirer et changer ce mot de passe, car il reste visible dans
  l'historique Git.
- Un fichier `.gitignore` est fourni à la racine du dépôt (`.vs/`, `bin/`, `obj/`, `*.user`, clés et fichiers `.env`).
  Si `.vs/` a déjà été envoyé sur GitHub : `git rm -r --cached .vs`.
- Aucune instance statique ne garde de donnée de session : tout est créé par l'injection de dépendances et vidé à la déconnexion.
