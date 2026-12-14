# Contrats d'interfaces

Document de la section 9.3 du cahier des charges (contrats d'interfaces principales). Il décrit les interfaces qui permettent de remplacer le serveur réel par un double de test (ENF006, ENF007).

Version du projet : 1.3 (version commune unique) — Exigences concernées : ENF006, ENF007, section 13.

Tous les contrats sont dans `Services/`. Les noms de types viennent du code ; les règles décrivent ce que chaque appelant peut attendre.

## 1. Vue d'ensemble

| Interface | Fichier | Implémentation | Durée de vie | Utilisée par |
|---|---|---|---|---|
| `IAuthentificationService` | `IServiceApi.cs` | `ServiceApi` | singleton | Connexion, Inscription, Paramètres, Marché, Achat, Ordres, Cadeau, `App`, temps réel |
| `ICatalogueService` | `IServiceApi.cs` | `ServiceApi` | singleton | Marché, fiche carte, achat |
| `ITransactionService` | `IServiceApi.cs` | `ServiceApi` | singleton | Achat, vente, réservations, garage |
| `IOrdreService` | `IServiceApi.cs` | `ServiceApi` | singleton | Ordres automatiques |
| `IActiviteService` | `IServiceApi.cs` | `ServiceApi` | singleton | Historique, notifications, cadeau |
| `IServiceApi` | `IServiceApi.cs` | `ServiceApi` | singleton | Enregistrement uniquement (regroupe les cinq précédentes) |
| `ITempsReel` | `ITempsReel.cs` | `ServiceTempsReel` | singleton | Marché, fiche carte, ordres, notifications |
| `ISession` | `ISession.cs` | `Session` (reçoit `IHorloge`) | singleton | Tous les écrans (solde, bandeaux) ; les composants XAML la reçoivent par `LiaisonSession` |
| `ICacheCatalogue` | `ICacheCatalogue.cs` | `CacheCatalogue` (reçoit `IFileSystem`) | singleton | Marché (lecture hors ligne), `ServiceApi` (effacement à la déconnexion) |
| `IHorloge` | `IHorloge.cs` | `HorlogeSysteme` | singleton | Fraîcheur du cours, expirations, session, ordres, achat |
| `INavigationService` | `INavigationService.cs` | `NavigationShell` | singleton | Connexion, Inscription, Fiche, Achat, Paramètres, `App` |
| `IDialogueService` | `IDialogueService.cs` | `DialogueShell` | singleton | Vente, Ordres, Paramètres, `App` |
| `IConnectivity`, `IPreferences`, `ISecureStorage`, `IFileSystem` | MAUI | `Connectivity.Current`, `Preferences.Default`, `SecureStorage.Default`, `FileSystem.Current` | singleton | `App`, Paramètres, `ServiceApi`, `CacheCatalogue` |

Règles communes à tous les contrats de service :

- Toutes les opérations réseau sont asynchrones (`Task`) et ne bloquent jamais le thread d'interface (ENF002).
- Un échec réseau, d'authentification ou métier est signalé par `ApiException` (`Statut`, `Titre`) ; voir `CatalogueErreurs.md`.
- Les montants sont des `decimal` ; les dates sont en UTC (RM011, RM012).
- Toute création (POST) porte une clé d'idempotence (RM006).
- `ServiceApi` reçoit tout par injection : `ServiceApi(ISession, HttpClient, ISecureStorage, IPreferences, IHorloge, ICacheCatalogue)` (délai HTTP de 15 s réglé dans `MauiProgram`). Les tests lui donnent un faux client HTTP et des doubles en mémoire.
- Les lectures (GET) sont rejouées jusqu'à 3 fois en cas d'erreur passagère ; les écritures jamais par le client HTTP (DA-26). Seul l'écran d'achat renvoie une fois la même demande, avec la même clé (DA-27).
- Une réponse arrivée après une déconnexion lève `SessionChangeeException` (hérite d'`OperationCanceledException`) : l'appelant l'ignore, sans message (DA-29). Les opérations du catalogue acceptent un `CancellationToken` (écran quitté, §7.1).

## 2. `IAuthentificationService`

Connexion, session, profil et solde.

| Membre | Signature | Entrée | Sortie / effet | Erreurs | Exigences |
|---|---|---|---|---|---|
| `EstAuthentifie` | `bool` (lecture) | — | Vrai si un jeton valide est détenu | — | EF001 |
| `Profil` | `Moi?` (lecture) | — | Dernier profil lu, `null` avant connexion | — | — |
| `SeConnecterAsync` | `Task (string identifiant, string motDePasse)` | identifiants non vides | Session ouverte, jetons en stockage sécurisé, profil chargé | Exception « Identifiant ou mot de passe incorrect. », ou réseau | EF001, EF002 |
| `InscriptionAsync` | `Task (string username, string displayName, string password)` | trois champs non vides | Compte créé | Message du serveur ou « L'inscription a échoué. » | EF001 |
| `RestaurerSessionAsync` | `Task<bool>` | — | Vrai si les jetons stockés permettent de reprendre la session | Faux, sans exception, si absents ou refusés | REC01, EF003 |
| `AssurerAuthentificationAsync` | `Task<bool>` | — | Vrai si un jeton valide est disponible, après renouvellement si besoin | Faux si impossible | EF003 |
| `Deconnexion` | `void` | — | Jetons effacés, réservations locales et cache vidés, session remise à zéro | — | EF004 |
| `RecupererMoiAsync` | `Task<Moi>` | — | Profil et solde du joueur | `ApiException` | — |
| `ActualiserSoldeAsync` | `Task` | — | Relit le solde au plus une fois toutes les 5 s ; garde l'ancienne valeur en cas d'échec | Aucune propagée | — |
| `ObtenirJetonAsync` | `Task<string?>` | — | Jeton d'accès valide, renouvelé si besoin (utilisé par le canal temps réel) | `null` si indisponible | §7.2 |
| `SessionExpiree` | `event EventHandler?` | — | Déclenché une seule fois quand une session ouverte ne peut plus être renouvelée ; `App` arrête le temps réel, appelle `Deconnexion` et revient à `//Connexion` | — | EF003, REC15 |

Invariant : après `Deconnexion`, `EstAuthentifie` est faux et aucune donnée privée ne subsiste en cache (EF004).

## 3. `ICatalogueService`

Catalogue, fiche d'une carte, cours et offres.

| Membre | Signature | Sortie / effet | Erreurs | Exigences |
|---|---|---|---|---|
| `CartesConnues` | `Dictionary<Guid, Carte>` (lecture) | Cache en mémoire des cartes déjà vues, vidé à la déconnexion | — | section 12 |
| `RecupererPageCartesAsync` | `Task<(List<Carte> Items, int TotalPages)> (int page, int taille = 20, CancellationToken annulation = default)` | Une page du catalogue et le nombre total de pages | `ApiException`, réponse sans `items` ou `totalPages` rejetée | EF014 |
| `RecupererCartesAsync` | `Task<List<Carte>> (CancellationToken annulation = default)` | Catalogue complet (filtres locaux) | `ApiException` | EF010 à EF013 |
| `RecupererDetailAsync` | `Task<DetailCarte> (Carte carte, CancellationToken annulation = default)` | Cours, historique et offres de la carte | `ApiException` | EF020 à EF024 |
| `RecupererCoursAsync` | `Task<CoursCarte?> (Guid idCarte, CancellationToken annulation = default)` | Cours courant, relu pour le secours REST | `null` si absent | EF021, EF023 |
| `RecupererOffresAsync` | `Task<List<Offre>> (Carte carte, CancellationToken annulation = default)` | Offres de la carte avec leur statut | `ApiException` | EF024 |

Invariant : le client ne calcule jamais un cours ; il affiche le prix, la variation et l'horodatage reçus (RM001).

## 4. `ITransactionService`

Achat, réservation, portefeuille et vente.

| Membre | Signature | Entrée | Sortie / effet | Erreurs métier | Exigences |
|---|---|---|---|---|---|
| `AcheterAsync` | `Task<Recu> (Offre offre, Carte? carte, string cleIdempotence)` | offre relue, clé unique par intention | `Recu` avec référence de transaction | solde insuffisant, offre indisponible, offre expirée | EF030, EF035, RM005, RM006 |
| `ReserverAsync` | `Task<Reservation> (Offre offre)` | offre réservable | Réservation active, durée de 5 minutes, conservée localement | offre indisponible | EF033, RM004 |
| `RecupererReservationsAsync` | `Task<List<Reservation>>` | — | Réservations locales du compte, hors périmées depuis plus d'un jour | — | EF033 |
| `AnnulerReservationAsync` | `Task (Reservation r)` | réservation active | Réservation annulée, état resynchronisé | état incompatible | EF034 |
| `RecupererPortefeuilleAsync` | `Task<List<PositionPortefeuille>>` | — | Positions avec valeur actuelle et coût d'acquisition | portefeuille absent | EF050 à EF053 |
| `RecupererCoutsAchatAsync` | `Task<Dictionary<string, decimal>>` | — | Coûts d'acquisition par exemplaire | — | EF052 |
| `RecupererCartesPossedeesAsync` | `Task<ObservableCollection<CartePossedee>>` | — | Collection du joueur | — | EF050 |
| `RecupererMesOffresAsync` | `Task<List<Offre>> (IEnumerable<Carte> cartes)` | cartes à examiner | Offres de vente du joueur | — | EF031 |
| `CreerOffreAsync` | `Task (PositionPortefeuille position, decimal prix)` | exemplaire possédé et éligible, prix valide | Offre publiée | conflit de propriété | EF031, RM003 |
| `ModifierOffreAsync` | `Task (Offre offre, decimal prix)` | offre modifiable | Prix mis à jour | offre vendue ou retirée | EF032 |
| `SupprimerOffreAsync` | `Task (Offre offre)` | offre modifiable | Offre retirée | offre vendue ou réservée | EF032 |

Invariants : une transaction n'est réussie que si le serveur renvoie un statut final positif et un identifiant (RM005) ; la même `cleIdempotence` envoyée deux fois ne produit qu'une transaction logique (RM006).

## 5. `IOrdreService`

Ordres automatiques (achat ou vente à seuil).

| Membre | Signature | Entrée | Sortie / effet | Exigences |
|---|---|---|---|---|
| `RecupererOrdresAsync` | `Task<List<OrdreAuto>>` | — | Ordres, actifs en premier | EF042 |
| `CreerOrdreAsync` | `Task (Carte carte, PositionPortefeuille? copie, bool achat, decimal seuil, DateTime expiration, int quantite = 1)` | `copie` nulle pour un achat, renseignée pour une vente | Ordre enregistré (quantité de 1 à 99 pour un achat, 1 pour une vente) ; le serveur surveille et déclenche, même application fermée | EF040, EF041, RM008 |
| `ModifierOrdreAsync` | `Task (OrdreAuto ordre, decimal seuil, DateTime expiration)` | ordre actif | Seuil et expiration modifiés (seuls champs autorisés) | EF043, RM007 |
| `AnnulerOrdreAsync` | `Task (OrdreAuto ordre)` | ordre actif | Ordre annulé | EF043, RM007 |

Invariant : le client n'annonce jamais une annulation réussie si le serveur renvoie un ordre déjà exécuté (REC10).

## 6. `IActiviteService`

Historique, notifications et cadeaux.

| Membre | Signature | Entrée | Sortie / effet | Exigences |
|---|---|---|---|---|
| `RecupererHistoriqueAsync` | `Task<List<LigneHistorique>>` | — | Opérations récentes (50 au plus) | EF062, EF054 |
| `RecupererNotificationsAsync` | `Task<List<NotificationApi>>` | — | Notifications du compte | EF063 |
| `MarquerNotificationLueAsync` | `Task (NotificationApi notification)` | notification non lue | Notification marquée lue | EF064 |
| `OffrirCarteAsync` | `Task (PositionPortefeuille position, string destinataire, string cleIdempotence)` | exemplaire non engagé, pseudonyme du bénéficiaire, clé unique | Propriété transférée sans prix | EF060, EF061, RM009 |

## 7. `ITempsReel`

Canal temps réel (SignalR). Les événements sont toujours déclenchés sur le thread d'interface : un ViewModel peut modifier ses propriétés directement dans le gestionnaire.

| Membre | Type | Rôle | Exigences |
|---|---|---|---|
| `Etat` | `EtatTempsReel` | `Deconnecte`, `Connexion`, `Connecte`, `Reconnexion`, `Arrete` | §8.2 |
| `DernierEvenement` | `DateTime` | Heure du dernier événement reçu (sert à savoir si le flux est vivant) | EF023 |
| `EtatChange` | `EventHandler<EtatTempsReel>` | Changement d'état du canal | UX002 |
| `CoursMisAJour` | `EventHandler<CoursRecu>` | Événement `quote.updated` | EF021, ENF004 |
| `OffreMiseAJour` | `EventHandler<OffreModifiee>` | Événement `offer.updated` | EF024 |
| `ReservationMiseAJour` | `EventHandler<ReservationModifiee>` | Événement `reservation.updated` | RM004 |
| `OrdreExecuteRecu` | `EventHandler<OrdreExecute>` | Événement `order.executed` | EF044 |
| `CadeauArrive` | `EventHandler<CadeauRecu>` | Événement `gift.received` | EF063 |
| `Resynchronisation` | `EventHandler` | Déclenché après chaque (re)connexion : les écrans relisent leur état par REST avant de reprendre les événements | §7.2 |
| `DemarrerAsync` | `Task` | Ouvre la connexion après authentification ; sans effet si déjà ouverte | §7.2 |
| `ArreterAsync` | `Task` | Ferme la connexion (déconnexion, arrière-plan) | ENF010 |

Règles : un événement dont la `Version` est plus ancienne que la valeur affichée est ignoré ; la reconnexion suit la temporisation 0, 2, 5, 10 s puis 30 s ; un abonnement est libéré quand l'écran disparaît (pas de fuite ni de doublon).

## 8. `ISession`

Joueur connecté et bandeaux d'état (implémentation `Session`, `INotifyPropertyChanged`).

| Membre | Type | Rôle |
|---|---|---|
| `Solde` | `decimal?` | Solde brut |
| `SoldeAffiche` | `string` | Solde formaté avec la devise |
| `NomAffiche`, `Identifiant` | `string` | Nom et pseudonyme du joueur |
| `EtatConnexionTexte` | `string` | Texte du bandeau haut (hors ligne, temps réel interrompu) |
| `Alerte` | `string` | Texte du bandeau bas (ordre exécuté, cadeau reçu, réservation expirée) |
| `MettreAJour(Moi moi)` | `void` | Charge le profil |
| `ActualisationDue(TimeSpan delai)` | `bool` | Vrai si le solde n'a pas été relu depuis `delai` |
| `MettreAJourConnexion(bool reseauDisponible, EtatTempsReel etat, bool authentifie)` | `void` | Met à jour le bandeau haut |
| `AfficherAlerte(string texte)` | `void` | Affiche une alerte |
| `Vider()` | `void` | Remet la session à zéro (déconnexion), augmente `Generation` puis envoie `Videe` |
| `Generation` | `int` | Numéro de session, augmenté à chaque `Vider()` : `ServiceApi` ignore une réponse dont la génération a changé (`SessionChangeeException`, DA-29) |
| `Videe` | `event EventHandler?` | Prévient les ViewModels d'onglet (`VueModeleCompte`) qu'ils doivent effacer les données du compte (DA-29) |

## 9. Modèles échangés

Les objets échangés par ces contrats sont décrits dans le dictionnaire des données : `Carte`, `CoursCarte`, `DetailCarte`, `Offre`, `Recu`, `Reservation`, `OrdreAuto`, `PositionPortefeuille`, `CartePossedee`, `LigneHistorique`, `NotificationApi`, `Moi` et les événements `CoursRecu`, `OffreModifiee`, `ReservationModifiee`, `OrdreExecute`, `CadeauRecu`.

## 10. Remplacer le serveur par un double de test

Chaque ViewModel reçoit seulement les interfaces dont il a besoin. Pour le tester, on fournit un double de la petite interface concernée et on déclenche les événements à la main.

```csharp
// Exemple : tester un écran d'historique sans serveur
class ActiviteFactice : IActiviteService
{
    public Task<List<LigneHistorique>> RecupererHistoriqueAsync() =>
        Task.FromResult(new List<LigneHistorique> {
            new() { Id = "tx_1", TypeBrut = "buy", NomCarte = "Ferrari 250 GTO", Montant = 48000m }
        });

    public Task<List<NotificationApi>> RecupererNotificationsAsync() => Task.FromResult(new List<NotificationApi>());
    public Task MarquerNotificationLueAsync(NotificationApi n) => Task.CompletedTask;
    public Task OffrirCarteAsync(PositionPortefeuille p, string destinataire, string cle) => Task.CompletedTask;
}

var vm = new HistoriqueViewModel(new ActiviteFactice());   // seul paramètre du constructeur
await vm.ChargerCommand.ExecuteAsync(null);
```

Le projet `APCommun.Tests` applique ce principe à tous les écrans : `Outils/FauxServices.cs` contient un double de chaque interface (`FauxAuthentification`, `FauxCatalogue`, `FauxTransactions`, `FauxOrdres`, `FauxActivite`, `FauxTempsReel`, `FauxNavigation`, `FauxDialogue`, `FauxCache`, `FauxStockageSecurise`, `FauxPreferences`) et `Outils/FauxGestionnaireHttp.cs` remplace le serveur pour tester `ServiceApi` lui-même (réponses préparées, requêtes enregistrées, réseau coupé, délai dépassé).

Les doubles de `ITempsReel` permettent de rejouer REC03 (événement de cours), REC04 (coupure) et REC09 (ordre exécuté) de façon déterministe, comme l'exige le cahier (§14.1).

## 11. Points à confirmer

- Noms exacts des événements SignalR et de l'en-tête `Idempotency-Key` (contrat de l'encadrant).
- Codes métier réels renvoyés par le serveur (`Services/CatalogueErreurs.cs` utilise les codes attendus).
- Pas de route de statut par clé d'idempotence : après une réponse inconnue, l'écran d'achat renvoie `AcheterAsync` avec la **même** clé et affiche le reçu renvoyé par le serveur (§7.3, DA-27). L'historique n'est jamais utilisé pour deviner un achat (version 1.3). Hypothèse à confirmer : le serveur mémorise le résultat de chaque clé (RM006), ce que le contrat OpenAPI ne documente pas.
