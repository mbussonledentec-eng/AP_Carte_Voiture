# Revue statique des risques — APCommun 1.3

Revue faite en lisant le code, **sans compilateur** : l'environnement de préparation n'a pas le SDK .NET. Elle ne remplace donc pas la liste réelle des avertissements de Visual Studio, à relever au contrôle PV-00 du procès-verbal (`Proces_verbal_recette.md`).

Périmètre demandé par l'équipe : nullabilité et avertissements à risque, gestionnaires `async void`, désabonnements, accessibilité, reprise réseau, traitements en arrière-plan.

## 1. Corrections faites

| Thème | Fichier | Risque trouvé | Correction |
|---|---|---|---|
| Changement de compte | `Services/ServiceApi*.cs`, `Session.cs`, `VueModels/*` | Réponse d'A arrivée après la déconnexion → données d'A chez B ; 401 tardif d'A → jeton de B effacé et B renvoyé à la connexion ; jeton renouvelé d'A rangé après la connexion de B | Génération de session, `SessionChangeeException`, contrôle **avant** toute action sur le jeton (DA-29) |
| Changement de compte | `RecupererCoutsAchatAsync`, `RecupererMesOffresAsync` | Un `catch { }` avalait l'exception de session changée : le Garage ou la Vente affichaient ensuite des données d'A | L'annulation est relancée ; les offres sont contrôlées après `Task.WhenAll` |
| Changement de compte | `ServiceTempsReel.Publier` | Message SignalR reçu avant l'arrêt, traité après sur le thread d'interface → alerte d'A chez B | Numéro de connexion comparé au moment du traitement |
| Achat | `AchatViewModel` | Rapprochement par nom, prix et date : deux offres semblables confondues | Rejeu de la même clé, plus de lecture de l'historique (DA-27) |
| Nullabilité | `ServiceApi.AuthentifierAsync` | `DeserializeObject` rangé dans une variable non nullable (avertissement CS8600) | Variable `AuthentificationReponse?` |
| Nullabilité | `VenteViewModel.EnregistrerAsync` | `offreEnEdition!` et `PositionChoisie!` relus **après** l'attente de la boîte de confirmation : la sélection pouvait avoir changé (ou être vidée par une déconnexion) → `NullReferenceException` | Offre et exemplaire copiés dans des variables locales avant la question |
| Nullabilité | `OrdresViewModel.EnregistrerAsync` | `CarteChoisie!` / `ExemplaireChoisi!` atteints aussi quand une édition a perdu son ordre | Lecture sans `!` et message « Choisissez la carte de l'ordre » |
| Nullabilité | `CartePage.OnCarteSelectionnee` | `((CollectionView)sender!)` | `if (sender is CollectionView liste)` |
| `async void` | `App.RetourConnexionAsync`, `Window.Stopped`, `Window.Resumed` | Une exception dans un gestionnaire `async void` ferme l'application | `try` / `catch` + `Journal.Erreur` |
| Sécurité (EF004) | `ParametresVueModele.SeDeconnecterAsync`, `App.RetourConnexionAsync` | Si `ArreterAsync()` échouait, `Deconnexion()` n'était jamais appelée : jetons gardés | Arrêt du temps réel dans son propre `try` ; la déconnexion a toujours lieu |
| Reprise réseau | `App.ReseauChange` | Au retour du réseau, le temps réel attendait jusqu'à 30 s (palier de reconnexion) | Relance immédiate si l'état est « reconnexion » ou « déconnecté » (DA-30) |
| Arrière-plan | `CarteDetailViewModel.BoucleActualisationAsync` | `OnDisappearing` n'est pas appelé quand l'appli passe en arrière-plan : la fiche continuait à interroger l'API toutes les 10 s | Aucune requête tant que le temps réel est `Arrete` (DA-30) |
| Accessibilité | 11 émojis décoratifs (Connexion, Marché, Garage, Achat, Réservations, Notifications, Historique, Plus) | Lus par TalkBack (« voiture de course », « loupe »…) | `AutomationProperties.IsInAccessibleTree="False"` |
| Accessibilité | Liens « Créer un compte », « Se connecter » | Zone tactile de la hauteur du texte (13 px), aucun indice | `MinimumHeightRequest="44"` + `SemanticProperties.Hint` |
| Accessibilité | Tuile du Garage (geste) | Rien n'indiquait qu'elle s'ouvre | `SemanticProperties.Hint="Touchez pour ouvrir la fiche de la carte"` |
| Version | `APCommun.csproj` | Version affichée 1.0 | `ApplicationDisplayVersion` 1.3, `ApplicationVersion` 3 (nécessaire pour réinstaller par-dessus sur Android) |

## 2. Vérifié, sans changement

| Thème | Constat |
|---|---|
| `async void` des pages (`OnAppearing`, boutons) | Ils appellent des commandes ou des méthodes qui attrapent déjà toutes leurs erreurs (`catch (Exception)` dans chaque ViewModel). |
| `async void` des ViewModels (événements temps réel) | `OnChangementPortefeuille`, `OnOrdresModifies`, `OnResynchronisation`, `OnOffreMiseAJour` appellent des méthodes protégées par `try`. |
| `Session.AfficherAlerte` (`async void`) | Seule l'annulation peut survenir ; elle est attrapée. |
| Désabonnements | `Activer` / `Desactiver` symétriques dans les 6 écrans abonnés au temps réel ; l'abonnement des onglets à `Session.Videe` dure autant que le Shell (pas de fuite : les onglets ne sont créés qu'une fois). Les pages poussées ne s'abonnent pas à `Videe`. |
| Thread d'interface | Les événements du temps réel (`Publier`, `ChangerEtat`, `Resynchronisation`) passent par `MainThread.BeginInvokeOnMainThread`. |
| Écritures réseau | Aucune écriture n'est rejouée par le client HTTP ; seul l'achat est renvoyé par l'écran, avec la même clé. |
| `!` restants | `GarageViewModel` (`CoutAcquisition!.Value` après un filtre `!= null`), `ServiceApi` (valeurs JSON vérifiées juste avant), `VenteViewModel` (`positionAVendre!` dans la branche où l'offre est nulle, contrôlé juste au-dessus) : sans risque, à garder. |

## 3. À faire par l'équipe (nécessite Visual Studio et l'appareil)

1. Compiler la solution, relever **tous** les avertissements (contrôle PV-00) et traiter en priorité les `CS8600` à `CS8625` (nullabilité) et `CS4014` (tâche non attendue).
2. Lancer `APCommun.Tests/lancer-tests.cmd` : 209 cas attendus. Les nouveaux tests sont dans `APCommun.Tests/Integration/`.
3. Exécuter le procès-verbal `Proces_verbal_recette.md` (deux comptes, captures).
4. Demander à l'encadrant si le serveur mémorise le résultat d'une clé `Idempotency-Key` (hypothèse de DA-27, non décrite dans le contrat OpenAPI).
