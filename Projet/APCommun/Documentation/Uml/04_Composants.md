# Diagramme de composants

Version du projet : 1.3 (version commune unique) — Exigences : ENF006, ENF007, §13. Fichier : `04_Composants.drawio`.

## Objectif
Décrire l'architecture MVVM **telle qu'elle est codée** dans APCommun (version remise).

## Composants
| Composant | Contenu | Dossier |
|---|---|---|
| Vues (Pages XAML) | ConnexionPage, InscriptionPage, CartePage (Marché), CarteDetailPage, AchatPage, GaragePage, VentePage, ReservationsPage, OrdresPage, CadeauPage, HistoriquePage, NotificationsPage, ParametresPage, PlusPage, BientotPage ; composants BarreTitre, BarreNavigation, BandeauEtat, BandeauAlerte, GraphiqueCoursDrawable ; `LiaisonSession` (donne la session du conteneur aux composants XAML) | `Vues/` |
| VueModels | ConnexionVueModel, InscriptionVueModel, CarteListeViewModel, CarteDetailViewModel, AchatViewModel, VenteViewModel, ReservationsViewModel, OrdresViewModel, GarageViewModel, CadeauViewModel, HistoriqueViewModel, NotificationsViewModel, ParametresVueModele ; états Loading, Content, Empty, Error, Offline ; les cinq ViewModels d'onglet héritent de `VueModeleCompte` (écran vidé à la déconnexion, DA-29) | `VueModels/` |
| Contrats de services | IAuthentificationService, ICatalogueService, ITransactionService, IOrdreService, IActiviteService (regroupés dans IServiceApi), ITempsReel, ISession, ICacheCatalogue, IHorloge, INavigationService, IDialogueService ; interfaces MAUI IConnectivity, IPreferences, ISecureStorage, IFileSystem | `Services/` |
| Models | Carte, CoursCarte, Offre, Reservation, OrdreAuto, PositionPortefeuille, LigneGarage, Recu, Moi, LigneHistorique, NotificationApi, ApiException ; événements temps réel | `Models/` |
| ServiceApi | client REST ; réalise les cinq interfaces de domaine ; `HttpClient`, stockage sécurisé, préférences, horloge et cache injectés ; GET rejoués jusqu'à 3 fois, écritures jamais ; `X-Correlation-Id` ; lecture des erreurs `{ code, message, correlationId, errors }` ; cache mémoire `CartesConnues` ; événement `SessionExpiree` ; réponse arrivée après une déconnexion ignorée (`SessionChangeeException`, DA-29) | `Services/` |
| ServiceTempsReel | client SignalR ; réalise ITempsReel | `Services/` |
| Session | état du joueur et bandeaux ; réalise ISession ; reçoit `IHorloge` ; aucune instance statique ; `Generation` et événement `Videe` (DA-29) | `Services/` |
| Services transverses | CacheCatalogue (fichier JSON par compte), HorlogeSysteme, NavigationShell, DialogueShell, CatalogueErreurs (codes métier), Journal (Debug), Textes (Textes.resx), ConfigurationApi, ServiceTheme, Affichage | `Services/`, `Resources/` |
| Stockage de l'appareil | SecureStorage : jetons ; Preferences : réservations locales et thème ; dossier cache : catalogue | Appareil |
| API REST, Hub SignalR | serveur fourni | Externe |
| APCommun.Tests | tests xUnit : doubles des interfaces, `FauxTempsReel`, faux serveur HTTP injecté dans `ServiceApi` | projet séparé |

## Dépendances
- Les Vues sont liées aux ViewModels (liaison de données) ; le code-behind ne fait qu'afficher, ouvrir les boîtes de confirmation et activer ou désactiver les abonnements (`OnAppearing` / `OnDisappearing`).
- Les ViewModels dépendent des **interfaces** de services et des Models, jamais de `ServiceApi`, de `Shell.Current` ni de `DateTime.Now` directement (navigation, dialogues et horloge injectés).
- `ServiceApi`, `ServiceTempsReel` et `Session` réalisent les contrats.
- `ServiceApi` appelle l'API REST (HTTPS) et utilise SecureStorage ; `ServiceTempsReel` se connecte au hub (WSS).
- `App` s'abonne à `SessionExpiree` (retour à la connexion), aux événements temps réel (bandeaux d'alerte) et au changement de réseau (reprise immédiate du temps réel, DA-30).
- Les ViewModels d'onglet s'abonnent à `ISession.Videe` : à la déconnexion, ils effacent les données du compte (DA-29).
- `MauiProgram.cs` enregistre tout dans le conteneur d'injection (`HttpClient`, horloge, navigation, dialogues, services MAUI, cache, session et services en singleton ; ViewModels, pages et AppShell en transient). Aucune instance statique.
- Le projet `APCommun.Tests` référence la cible `net10.0` de l'application et remplace les services par des doubles.
