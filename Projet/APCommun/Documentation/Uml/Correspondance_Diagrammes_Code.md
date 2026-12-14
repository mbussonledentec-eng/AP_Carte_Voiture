# Correspondance diagrammes → code (APCommun)

Version du projet : 1.3 (version commune unique). Tous les noms ci-dessous ont été vérifiés dans le code remis.

À joindre au dossier de conception : elle relie chaque nom conceptuel à ce qui existe dans le code (§16 : correspondance avec le code).

## Pages et ViewModels
| Ancien nom (diagrammes) | Nom dans le code |
|---|---|
| LoginPage / LoginViewModel | ConnexionPage / ConnexionVueModel |
| CataloguePage / CatalogueViewModel | CartePage / CarteListeViewModel |
| DetailCardPage / MarketViewModel | CarteDetailPage (sélection de l'offre) puis AchatPage / AchatViewModel |
| OrdersPage / OrdersViewModel | OrdresPage / OrdresViewModel |
| GiftPage / GiftViewModel | CadeauPage / CadeauViewModel |
| (déconnexion) | ParametresPage / ParametresVueModele |

## Services
| Ancien nom | Nom dans le code |
|---|---|
| AuthService | `IAuthentificationService` (implémenté par `ServiceApi`) |
| CardService | `ICatalogueService` |
| MarketService, PortfolioService | `ITransactionService` |
| OrderService | `IOrdreService` |
| (cadeau) | `IActiviteService.OffrirCarteAsync` |
| Client Temps Réel | `ITempsReel` / `ServiceTempsReel` |
| Cache | `ServiceApi.CartesConnues` (mémoire) |
| Client HTTP | `HttpClient` injecté dans `ServiceApi(ISession, HttpClient, ISecureStorage, IPreferences, IHorloge, ICacheCatalogue)` |
| Cache local (fichier) | `ICacheCatalogue` / `CacheCatalogue` |
| Navigation, confirmations, heure | `INavigationService`, `IDialogueService`, `IHorloge` (plus de `Shell.Current` ni `DateTime.Now` dans les ViewModels) |
| Achat à réponse inconnue | `AchatViewModel.AcheterAvecRejeuAsync` : même demande renvoyée avec la même clé (§7.3, DA-27) ; `VerifierAchatAsync` supprimée en 1.3 |
| Changement de compte | `ISession.Generation`, événement `ISession.Videe`, base `VueModeleCompte` (`ViderDonnees`), `SessionChangeeException` (DA-29) |

## Méthodes
| Ancien nom | Nom dans le code |
|---|---|
| LoginAsync | `SeConnecterAsync` |
| RestoreSessionAsync | `RestaurerSessionAsync` |
| LogoutAsync | `Deconnexion` (et `ArreterAsync` du temps réel) ; appelle `Session.Vider()` |
| (session expirée) | événement `IAuthentificationService.SessionExpiree`, traité dans `App.xaml.cs` |
| GetCardsAsync | `RecupererPageCartesAsync` |
| GetOffersAsync | `RecupererOffresAsync` |
| BuyAsync | `AcheterAsync` |
| ReserveAsync | `ReserverAsync` |
| RefreshPortfolioAsync | `RecupererPortefeuilleAsync` |
| CreateOrderAsync | `CreerOrdreAsync` |
| CancelOrderAsync | `AnnulerOrdreAsync` |
| GiftCardAsync | `OffrirCarteAsync` |

## Commandes de ViewModels (générées par `[RelayCommand]`)
| Ancien nom | Nom dans le code | Statut |
|---|---|---|
| LoginCommand | `SeConnecterCommand` | confirmé |
| LoadCardsCommand | `ChargerCartesCommand` | confirmé |
| LoadMoreCommand | `ChargerPlusCommand` | confirmé |
| CreateOrderCommand | `EnregistrerCommand` | confirmé |
| GiftCommand / ConfirmGift | `DemanderConfirmationCommand` / `ConfirmerCommand` | confirmé |
| LogoutCommand | `SeDeconnecterCommand` | confirmé |
| BuyCommand | `AcheterCommand` (CarteDetailViewModel : ouvre AchatPage) puis `Choisir(offre)` (AchatViewModel) | confirmé |
| ConfirmBuy | `ConfirmerAchatCommand` (AchatViewModel) | confirmé |
| ReserveCommand | `ReserverCommand` (AchatViewModel) | confirmé |
| CancelOrderCommand | pas de commande : bouton « Annuler l'ordre » → `OrdresPage.OnAnnuler` → méthode publique `OrdresViewModel.AnnulerOrdreAsync(ordre)`, qui demande la confirmation à `IDialogueService` (UX006) | confirmé |
| SellCommand | `EnregistrerCommand` (VenteViewModel), récapitulatif par `IDialogueService` | confirmé |
| OnOrderStateChanged | `OnOrdresModifies` (OrdresViewModel, abonné à `OrdreExecuteRecu` et `Resynchronisation`) | confirmé |

## Navigation (routes Shell)
| Écran | Route |
|---|---|
| Connexion | `//Connexion` (racine : le retour arrière ne rouvre pas un écran authentifié) |
| Marché | `//CartePage` (onglet) |
| Fiche, achat, historique, cadeau, notifications, paramètres | routes enregistrées dans `AppShell.xaml.cs` (`nameof(Page)`) |

## Remarque
L'ancienne page d'accueil temporaire (`AccueilPage`, `ProfilTemporairePage`, voir `Doc perso/`) n'existe plus : après la connexion, l'application ouvre directement le Marché, et le profil (thème, déconnexion) est dans **Paramètres**.
