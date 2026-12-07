# Journal des décisions d'architecture

Document de la section 9.3 du cahier des charges (journal des décisions d'architecture). Chaque décision indique le contexte, les options étudiées, le choix retenu et ses conséquences.

Version du projet : 1.2 (version remise, fusion des deux versions de l'équipe) — Exigences concernées : ENF006, ENF007, section 13 du cahier.

Statuts : **Retenue** (appliquée dans le code), **À revoir** (limite connue).

## Sommaire

| N° | Décision | Statut |
|---|---|---|
| DA-01 | MVVM avec CommunityToolkit.Mvvm | Retenue |
| DA-02 | Injection de dépendances dans `MauiProgram.cs` | Retenue |
| DA-03 | Interfaces par domaine, une seule implémentation `ServiceApi` | Retenue |
| DA-04 | Aucune instance statique : la session vient du conteneur | Retenue |
| DA-05 | Newtonsoft.Json avec lecture des nombres en `decimal` | Retenue |
| DA-06 | Lecture tolérante du JSON (noms de champs alternatifs) | À revoir |
| DA-07 | SignalR, reconnexion progressive et resynchronisation REST | Retenue |
| DA-08 | Relecture REST du cours toutes les 10 s et péremption à 60 s | Retenue |
| DA-09 | Clé d'idempotence sur chaque création (POST) | Retenue |
| DA-10 | Jetons en stockage sécurisé, identifiants gardés en mémoire | À revoir |
| DA-11 | Réservations conservées localement | À revoir |
| DA-12 | Erreurs traduites par code métier, puis statut HTTP | Retenue |
| DA-13 | Textes centralisés dans `Textes.resx` | Retenue |
| DA-14 | Thème clair / sombre par ressources dynamiques | Retenue |
| DA-15 | Journal technique limité à la sortie de débogage | Retenue |
| DA-16 | Code-behind minimal et états d'écran explicites | Retenue |
| DA-17 | Cache du catalogue en fichier, par compte | Retenue |
| DA-18 | Cibles Windows et Android | Retenue |
| DA-19 | Recherche filtrée en local, sans requête à annuler | Retenue |
| DA-20 | Projet de tests séparé, cible `net10.0` et `HttpClient` injecté | Retenue |
| DA-21 | Retour à la connexion par l'événement `SessionExpiree` | Retenue |
| DA-22 | Confirmations par un service de dialogue injecté | Retenue |
| DA-23 | Pas de booster ni de modification de l'API | Retenue |
| DA-24 | Période de l'historique filtrée dans l'application | Retenue |
| DA-25 | Horloge, navigation, dialogues et services de l'appareil injectés | Retenue |
| DA-26 | Lectures rejouées, écritures jamais rejouées | Retenue |
| DA-27 | Achat confirmé seulement par un statut final, vérification par l'historique | Retenue |
| DA-28 | Modèles partagés entre lecture de l'API et affichage | À revoir |

## DA-01 — MVVM avec CommunityToolkit.Mvvm

- **Contexte** : le cahier impose MVVM ou équivalent (§13.1) et interdit la logique de marché dans le code-behind.
- **Options** : (a) code-behind seul ; (b) MVVM écrit à la main avec `INotifyPropertyChanged` ; (c) MVVM avec CommunityToolkit.Mvvm.
- **Décision** : option (c), version 8.4.2 (`ObservableObject`, `[ObservableProperty]`, commandes).
- **Conséquences** : un ViewModel par écran, moins de code répétitif, propriétés générées à la compilation. Les ViewModels restent testables sans interface graphique. Les propriétés générées ne se voient pas dans le code source, ce qui demande de connaître l'outil.

## DA-02 — Injection de dépendances dans `MauiProgram.cs`

- **Contexte** : le cahier demande l'injection pour les services, clients API et stockage (§13.1).
- **Options** : (a) singleton statique `ServiceApi.Instance` ; (b) conteneur d'injection de MAUI.
- **Décision** : option (b). Services et session en singleton ; ViewModels, pages et `AppShell` en transient. Plus aucun accès à `ServiceApi.Instance`.
- **Conséquences** : chaque dépendance arrive par le constructeur, on peut la remplacer par un double dans les tests. Les pages sont créées par le conteneur, ce qui oblige à les déclarer toutes dans `MauiProgram.cs`.

## DA-03 — Interfaces par domaine, une seule implémentation `ServiceApi`

- **Contexte** : une seule interface de 35 méthodes rendrait les tests lourds (ENF006, ENF007).
- **Options** : (a) une interface unique ; (b) une interface par domaine ; (c) une classe par domaine.
- **Décision** : option (b) : `IAuthentificationService`, `ICatalogueService`, `ITransactionService`, `IOrdreService`, `IActiviteService`, regroupées dans `IServiceApi`. Une seule classe `ServiceApi` (en plusieurs fichiers `partial`) les implémente et partage le client HTTP, le jeton et les règles d'erreur.
- **Conséquences** : chaque ViewModel ne reçoit que ce dont il a besoin (par exemple `HistoriqueViewModel` reçoit seulement `IActiviteService`). La classe `ServiceApi` reste grosse ; la découper en une classe par domaine est possible plus tard sans changer les interfaces.

## DA-04 — Aucune instance statique : la session vient du conteneur

- **Contexte** : une vue XAML (barre de titre, bandeaux) n'a pas de constructeur injecté, mais doit afficher le solde et les bandeaux. Une première version lisait `Session.Instance` avec `{x:Static}`.
- **Options** : (a) garder le singleton statique ; (b) tout faire créer par le conteneur et donner la session aux composants XAML quand ils sont attachés.
- **Décision** : option (b). `Session` (qui reçoit `IHorloge`) est enregistrée une fois dans `MauiProgram` ; `Vues/LiaisonSession.cs` la récupère auprès du conteneur pour `BarreTitre`, `BandeauEtat` et `BandeauAlerte` ; `PlusPage` la reçoit par son constructeur.
- **Conséquences** : plus d'état global caché ; la session est vidée à la déconnexion et remplaçable dans un test (`new Session(horloge)`).

## DA-05 — Newtonsoft.Json avec lecture des nombres en `decimal`

- **Contexte** : les montants ne doivent jamais passer par un flottant binaire (RM012).
- **Options** : (a) `System.Text.Json` ; (b) Newtonsoft.Json avec `FloatParseHandling.Decimal`.
- **Décision** : option (b), version 13.0.4.
- **Conséquences** : les montants restent exacts de la réception à l'affichage. La lecture par `JToken` permet la tolérance décrite en DA-06. Dépendance supplémentaire et sérialisation un peu plus lente que `System.Text.Json`, sans effet visible ici.

## DA-06 — Lecture tolérante du JSON (noms de champs alternatifs)

- **Contexte** : le contrat d'API n'est pas figé (risque « contrat changeant », §17.2) ; le serveur peut nommer un même champ `price`, `amount` ou `total`.
- **Options** : (a) classes de transfert strictes ; (b) lecture par clés avec plusieurs noms acceptés ; (c) attendre le contrat définitif.
- **Décision** : option (b) pour les réponses de transactions, offres, réservations, ordres, historique et notifications (méthodes `Texte`, `Nombre`, `Date`, `Cle`).
- **Conséquences** : l'application résiste aux écarts de nommage et les écrans ne cassent pas. Contrepartie : le contrat réel est moins visible dans le code et le dictionnaire des données doit lister les noms de secours. **À revoir** : figer un seul nom par champ quand le Swagger sera définitif.

## DA-07 — SignalR, reconnexion progressive et resynchronisation REST

- **Contexte** : le cours doit être répercuté en moins de 2 s (ENF004) et rester cohérent après une coupure (§7.2).
- **Options** : (a) interrogation REST périodique seule ; (b) SignalR sans resynchronisation ; (c) SignalR avec reconnexion progressive et relecture REST.
- **Décision** : option (c). Connexion au hub `hubs/market` après authentification, avec le jeton ; temporisation 0, 2, 5, 10 s puis 30 s ; événement `Resynchronisation` après chaque (re)connexion ; événement plus ancien ignoré selon son numéro de version ; connexion coupée quand l'application passe en arrière-plan (ENF010).
- **Conséquences** : prix et états cohérents après perte de réseau. Le contrat ne décrit pas d'abonnement par carte : l'application reçoit tous les cours et ne garde que ceux des écrans affichés. Les noms d'événements doivent être confirmés avec l'encadrant.

## DA-08 — Relecture REST du cours toutes les 10 s et péremption à 60 s

- **Contexte** : si SignalR est coupé, l'utilisateur ne doit pas confondre dernière valeur connue et valeur en direct (EF023, RM001).
- **Options** : (a) rien, afficher la dernière valeur ; (b) bandeau seulement ; (c) relecture REST de secours et mention « périmé ».
- **Décision** : option (c). Délai de relecture de 10 s dans la fiche ; au-delà de 60 s sans valeur récente (`ConfigurationApi.DelaiPeremption`), affichage « ⚠ Cours périmé ». Le Marché réévalue le badge « ⚠ Périmé » toutes les 10 s, et l'écran d'achat relit l'offre avant de payer.
- **Conséquences** : une valeur périmée n'est jamais présentée comme en direct. Coût : quelques requêtes REST supplémentaires pendant une coupure du canal.

## DA-09 — Clé d'idempotence sur chaque création (POST)

- **Contexte** : une demande répétée après un délai réseau ne doit pas créer de double transaction (RM006, EF035).
- **Options** : (a) clé seulement pour achat et cadeau ; (b) clé sur tous les POST ; (c) aucune clé, blocage du bouton seul.
- **Décision** : option (b). L'en-tête `Idempotency-Key` est ajouté à tout POST ; la clé est créée une fois par intention (GUID) et conservée lors du rejeu après un 401. Les boutons sont aussi bloqués pendant l'envoi.
- **Conséquences** : protection contre la double transaction à deux niveaux. Le nom exact de l'en-tête reste à confirmer avec le contrat. Après une réponse inconnue, l'historique est relu avant tout nouvel essai (DA-27).

## DA-10 — Jetons en stockage sécurisé, identifiants gardés en mémoire

- **Contexte** : les jetons ne doivent pas apparaître dans les préférences, journaux ou captures (EF002, section 12).
- **Options** : (a) préférences ; (b) `SecureStorage` pour les jetons ; (c) `SecureStorage` plus enregistrement du mot de passe.
- **Décision** : option (b) (clés `auth.access` et `auth.refresh`). Si l'API ne fournit pas de jeton de renouvellement, les identifiants saisis restent seulement en mémoire pour renouveler la session ; ils ne sont jamais écrits sur le disque ni journalisés.
- **Conséquences** : session reprise au lancement sans conserver le mot de passe. Un appareil déverrouillé et compromis reste vulnérable ; les identifiants en mémoire sont un compromis à revoir si l'API fournit un renouvellement fiable.

## DA-11 — Réservations conservées localement

- **Contexte** : l'API n'a pas de route « mes réservations ».
- **Options** : (a) ne pas afficher de liste ; (b) conserver localement les réservations créées sur l'appareil ; (c) demander une route à l'encadrant.
- **Décision** : option (b) en attendant (c). Stockage dans les préférences avec une clé propre au compte, effacé à la déconnexion ; les plus anciennes réservations (plus d'un jour) sont supprimées.
- **Conséquences** : l'écran Réservations fonctionne, mais ne montre pas une réservation créée depuis un autre appareil. **À revoir** si une route serveur apparaît.

## DA-12 — Erreurs traduites par code métier, puis statut HTTP

- **Contexte** : EF036 demande un message et une action adaptés à chaque erreur métier ; l'annexe A recommande le format `{ code, message, correlationId, errors[] }` avec un code stable.
- **Options** : (a) table basée sur le `code` métier ; (b) table basée sur le statut HTTP avec repli sur des mots-clés du message ; (c) les deux, le code d'abord.
- **Décision** : option (c). `ServiceApi.CreerErreur` lit `code`, `message`, `correlationId` et `errors` ; `Services/CatalogueErreurs.cs` associe un code connu (`OFFER_NOT_AVAILABLE`, `INSUFFICIENT_FUNDS`, `CARD_LOCKED`…) à un titre, un message et une action de reprise ; sans code connu, `ApiException.Traduire` utilise le statut puis des mots-clés, et `RepriseParStatut` propose l'action.
- **Conséquences** : messages maîtrisés, jamais le détail technique d'une erreur 5xx (section 12) ; la référence de corrélation est citée. Les codes réels du serveur restent à confirmer avec l'encadrant.

## DA-13 — Textes centralisés dans `Textes.resx`

- **Contexte** : ENF009 demande de centraliser les textes et d'utiliser les formats locaux.
- **Options** : (a) textes dans le XAML et le C# ; (b) fichier de ressources lu par une classe `Textes`.
- **Décision** : option (b) : `Resources/Textes/Textes.resx`, lu par `Services/Textes.cs`. Dates et nombres suivent la culture de l'appareil.
- **Conséquences** : traduction possible en ajoutant `Textes.en.resx` avec les mêmes clés. Contrainte : ajouter une clé à chaque nouveau message, même court.

## DA-14 — Thème clair / sombre par ressources dynamiques

- **Contexte** : UX008 (Could) propose deux thèmes.
- **Options** : (a) un seul thème ; (b) thème du système ; (c) bascule manuelle mémorisée.
- **Décision** : option (c) : `ServiceTheme.Basculer()`, couleurs en `{DynamicResource}` (`FondPage`, `Accent`…).
- **Conséquences** : tous les écrans changent d'un coup et le choix est conservé. Le contraste des graphiques doit être vérifié dans les deux thèmes.

## DA-15 — Journal technique limité à la sortie de débogage

- **Contexte** : journaliser sans secret ni donnée personnelle (ENF008, section 12).
- **Options** : (a) journal fichier ; (b) service de journalisation distant ; (c) sortie de débogage seulement, en Debug.
- **Décision** : option (c) (`Services/Journal.cs`, attribut `[Conditional("DEBUG")]`), avec méthode, chemin sans paramètres, statut et corrélation.
- **Conséquences** : aucune fuite possible en production. Corollaire : aucun diagnostic distant ; un journal fichier filtré serait l'évolution naturelle.

## DA-16 — Code-behind minimal et états d'écran explicites

- **Contexte** : le cahier impose les états Loading, Content, Empty, Error et Offline (§13.1, UX002).
- **Options** : (a) logique dans les pages ; (b) logique dans les ViewModels, pages réduites à l'affichage.
- **Décision** : option (b). Chaque écran de données expose ses états ; les pages ne contiennent ni logique métier ni appel réseau.
- **Conséquences** : écrans testables, aucun écran blanc. Les ViewModels sont volumineux (jusqu'à 14 Ko).

## DA-17 — Cache du catalogue en fichier, par compte

- **Contexte** : le cahier prévoit un cache local limité (§2.1), isolé par compte et nettoyé à la déconnexion (section 12).
- **Options** : (a) cache en mémoire seulement ; (b) préférences (taille limitée) ; (c) un fichier JSON par compte dans le dossier cache de l'application.
- **Décision** : option (c) avec `ICacheCatalogue` / `CacheCatalogue` (`IFileSystem` injecté). Le Marché enregistre la liste après chaque chargement complet et la relit si le réseau est coupé, avec le message « ⚠ Hors ligne : … » ; la déconnexion efface tous les fichiers.
- **Conséquences** : catalogue consultable sans réseau ; aucune donnée d'un autre compte n'est lue (nom de fichier propre au compte). Les cours affichés hors ligne peuvent être périmés, ce que le message signale.

## DA-18 — Cibles Windows et Android

- **Contexte** : le cahier impose au moins une cible mobile (ENF001) ; la plateforme finale est fixée par l'établissement.
- **Options** : toutes les cibles MAUI (Android, iOS, MacCatalyst, Windows) ou un sous-ensemble démontrable.
- **Décision** : démonstration sur Windows (19041+) et émulateur Android (API 21 minimum) ; les cibles iOS et MacCatalyst restent déclarées dans le projet (hors Linux) mais ne sont pas testées.
- **Conséquences** : la recette porte sur Windows et Android. Les comportements propres à iOS (stockage sécurisé, arrière-plan) ne sont pas vérifiés.

## DA-19 — Recherche filtrée en local, sans requête à annuler

- **Contexte** : le §7.1 demande des jetons d'annulation pour une recherche remplacée, et la séquence catalogue du §9.2 cite « l'annulation d'une recherche ». EF011 demande aussi d'éviter les requêtes excessives.
- **Options** : (a) une requête `GET /cards?search=…` à chaque frappe, annulée par `CancellationToken` ; (b) charger tout le catalogue (pages successives) puis filtrer, trier et chercher en mémoire.
- **Décision** : option (b) dans `CarteListeViewModel.Appliquer()` (recherche sans accents ni majuscules, filtres combinables, tri conservé).
- **Conséquences** : aucune requête pendant la saisie, résultat immédiat, rien à annuler. Le seul `CancellationToken` du Marché arrête la surveillance de fraîcheur quand l'écran est quitté (ENF010). Limite : un très grand catalogue serait long à charger ; on passerait alors à l'option (a).

## DA-20 — Projet de tests séparé, cible `net10.0` et `HttpClient` injecté

- **Contexte** : le §14.1 demande des tests automatisés avec un serveur simulé ou un gestionnaire HTTP substituable ; une application MAUI ne se teste pas directement sur PC.
- **Options** : (a) tests sur l'émulateur ; (b) projet xUnit qui référence l'application compilée aussi pour `net10.0` (sans plateforme).
- **Décision** : option (b). L'application ajoute `net10.0` en dernier dans `TargetFrameworks` (exécutable seulement pour les plateformes) et `InternalsVisibleTo APCommun.Tests` ; `ServiceApi` reçoit par son constructeur le `HttpClient`, le stockage sécurisé, les préférences, l'horloge et le cache (DA-25), que les tests remplacent par des doubles en mémoire.
- **Conséquences** : plus de 200 cas de test rapides, sans réseau ni émulateur (`dotnet test`). Les API de l'appareil (SecureStorage, Preferences, fichiers) sont injectées : les tests leur substituent des doubles en mémoire.

## DA-21 — Retour à la connexion par l'événement `SessionExpiree`

- **Contexte** : EF003 : « renouveler la session ou rediriger vers la connexion », sans boucle ni perte silencieuse (REC15).
- **Options** : (a) chaque ViewModel teste le code 401 et navigue ; (b) le service signale une seule fois la perte de session et `App` s'en occupe.
- **Décision** : option (b). `ServiceApi` déclenche `SessionExpiree` quand le renouvellement échoue alors qu'une session était ouverte ; `App` arrête le temps réel, appelle `Deconnexion()`, revient à `//Connexion` par `INavigationService` et affiche « Session expirée » par `IDialogueService`.
- **Conséquences** : un seul endroit gère le cas, aucun ViewModel n'a de logique de navigation pour cela. Comme `Deconnexion()` efface le profil, l'événement ne peut pas se répéter en boucle.

## DA-22 — Confirmations par un service de dialogue injecté

- **Contexte** : UX006 impose un récapitulatif avant vente, achat, annulation d'ordre et cadeau ; un ViewModel qui ouvre lui-même une boîte de dialogue (`Shell.Current`) ne peut pas être testé.
- **Options** : (a) boîte de dialogue dans le ViewModel par `Shell.Current` ; (b) boîte dans le code-behind ; (c) service `IDialogueService` injecté ; (d) étape de confirmation affichée dans l'écran.
- **Décision** : (c) pour la vente, l'annulation d'ordre, la déconnexion et le message « Session expirée » ; (d) pour l'achat, le cadeau et la suppression d'offre.
- **Conséquences** : les récapitulatifs sont testés avec un faux dialogue qui répond « oui » ou « non » (`UX006_recapitulatif_refuse_rien_n_est_publie`, `UX006_annulation_refusee_dans_le_recapitulatif`). Aucune boîte de dialogue dans le code-behind.

## DA-23 — Pas de booster ni de modification de l'API

- **Contexte** : l'équipe a envisagé un « booster » donnant des cartes aléatoires ; il aurait fallu créer des cartes et des crédits côté serveur.
- **Options** : (a) modifier l'API ; (b) respecter le périmètre du cahier.
- **Décision** : option (b). Le serveur est hors périmètre (§2.2) : les cartes s'obtiennent par le marché (achat, ordre) ou par cadeau.
- **Conséquences** : aucune fonction hors contrat ; l'écran d'accueil prévu pour le booster a été retiré, l'application s'ouvre sur le Marché.

## DA-24 — Période de l'historique filtrée dans l'application

- **Contexte** : EF022 demande l'historique du cours « sur une période sélectionnable », avec unités et bornes temporelles. La route `GET /cards/{id}/quotes` n'accepte qu'un paramètre `limit` (nombre de points, 50 par défaut) : pas de date de début ni de fin.
- **Options** : (a) demander à l'encadrant une route avec dates ; (b) convertir la période en nombre de points (impossible : on ne connaît pas l'écart entre deux cours) ; (c) demander les 500 derniers points et garder ceux de la période dans l'application.
- **Décision** : option (c). Classe `PeriodeCours` (1 heure, 24 heures, 7 jours, 30 jours, tout l'historique) ; la période est comptée depuis le **point le plus récent**, pas depuis l'heure du téléphone, pour ne jamais afficher une courbe vide quand le dernier cours est un peu ancien. Sous le graphique : « Du … au … · n points · prix en … » ; l'unité est aussi écrite au-dessus de l'axe.
- **Conséquences** : aucune modification de l'API, filtrage testé (`HistoriqueCoursTests`). Limite : si le serveur publie beaucoup de cours, 500 points peuvent ne couvrir que quelques heures ; « 30 jours » montre alors tout ce qui a été reçu, et la ligne des bornes indique la vraie durée affichée.

## DA-25 — Horloge, navigation, dialogues et services de l'appareil injectés

- **Contexte** : le §13.1 demande l'injection des services, clients API, **horloge, navigation et stockage**. La fraîcheur du cours, l'expiration des réservations et la navigation dépendaient de `DateTime.Now`, `Shell.Current` et `SecureStorage.Default`.
- **Options** : (a) appels directs ; (b) interfaces injectées.
- **Décision** : option (b) : `IHorloge`, `INavigationService`, `IDialogueService`, et les interfaces MAUI `IConnectivity`, `IPreferences`, `ISecureStorage`, `IFileSystem`, toutes enregistrées dans `MauiProgram`. Les modèles d'affichage, qui n'ont pas de constructeur injecté, lisent `Horloge.Maintenant` (même instance que le conteneur).
- **Conséquences** : un test fige l'heure, enregistre les navigations, répond aux confirmations et remplace le stockage par un dictionnaire. Compromis assumé pour les modèles (accès statique à l'horloge, remplaçable en une ligne).

## DA-26 — Lectures rejouées, écritures jamais rejouées

- **Contexte** : §7.1 : « limiter les relances automatiques aux opérations sûres » ; ENF005 : supporter perte de réseau et délai dépassé.
- **Options** : (a) aucune relance ; (b) relance de toutes les requêtes ; (c) relance des seules lectures.
- **Décision** : option (c). Un GET est tenté jusqu'à 3 fois (attente 0,5 s puis 1 s, `Retry-After` respecté) après une coupure, un délai dépassé, un 429 ou un 502/503/504. Un POST, PATCH ou DELETE n'est jamais rejoué automatiquement. Chaque requête porte un `X-Correlation-Id` (ENF008). Le chargement du Marché et de la fiche est annulé quand l'écran est quitté (`CancellationToken`).
- **Conséquences** : moins d'erreurs passagères visibles, aucune double écriture. Une erreur durable apparaît après environ 1,5 s de plus.

## DA-27 — Achat confirmé seulement par un statut final, vérification par l'historique

- **Contexte** : RM005 (réussite = statut final positif + identifiant) et §7.3 (« interroger le statut avant de proposer une nouvelle tentative »). Le contrat n'a pas de route de statut par clé d'idempotence.
- **Options** : (a) accepter tout statut non négatif ; (b) liste blanche de statuts finaux ; (c) (b) + relecture de l'historique après une réponse inconnue.
- **Décision** : option (c). `ControlerStatutAchat` n'accepte que `success`, `completed`, `confirmed`, `executed`… ; statut absent, inconnu ou en attente → réponse inconnue (502). Après une réponse inconnue (0 ou 5xx), `AchatViewModel` appelle `VerifierAchatAsync`, qui relit `GET /transactions` : si l'achat y figure, le reçu est affiché ; sinon la même clé est gardée pour un nouvel essai.
- **Conséquences** : jamais de reçu inventé ni de double achat. Si l'historique est lui-même injoignable, l'achat reste « à vérifier ».

## DA-28 — Modèles partagés entre lecture de l'API et affichage

- **Contexte** : le §13.1 demande de séparer objets de transfert et modèle d'interface « lorsque leurs responsabilités diffèrent ».
- **Options** : (a) DTO séparés + conversion ; (b) mêmes classes (`Carte`, `Offre`, `Reservation`…) pour lire l'API et afficher.
- **Décision** : option (b), pour limiter le code dupliqué ; les noms JSON sont isolés par `[JsonProperty]` et par la lecture par clés de `ServiceApi`.
- **Conséquences** : moins de code ; à séparer si l'API change souvent. Écart assumé, noté dans le README.

