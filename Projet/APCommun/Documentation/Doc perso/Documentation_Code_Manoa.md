# Documentation - Authentification APManoa

## Objectif

Cette partie du projet permet :

- de se connecter
- de créer un compte
- d'accéder à une page d'accueil temporaire
- d'accéder à un profil temporaire
- de se déconnecter
- de changer le thème clair/sombre

Cette page d'accueil est provisoire le temps que l'équipe termine la vraie page principale.

---

# Fonctionnement général

L'utilisateur lance l'application.

```text
ConnexionPage
    ↓
Connexion réussie
    ↓
AccueilPage
    ↓
Bouton Profil
    ↓
ProfilTemporairePage
    ↓
Déconnexion
    ↓
ConnexionPage
```

---

# Connexion

## Rôle

Permet à un utilisateur de s'authentifier auprès de l'API.

### Fichier

```text
ConnexionPage.xaml
ConnexionVueModel.cs
AuthService.cs
```

---

## Processus détaillé

L'utilisateur saisit :

```text
Identifiant
Mot de passe
```

Puis clique :

```text
Se connecter
```

Le ViewModel appelle :

```csharp
await serviceApi.SeConnecterAsync(
    Identifiant,
    MotDePasse);
```

Dans AuthService :

```csharp
POST auth/login
```

est envoyé à l'API.

Si les informations sont correctes :

```json
{
    "accessToken": "..."
}
```

est reçu.

---

# ReponseConnexion

## Rôle

Récupérer la réponse de l'API.

### Exemple

```csharp
public class ReponseConnexion
{
    [JsonProperty("accessToken")]
    public string JetonAcces { get; set; } = "";
}
```

Lorsque :

```json
{
    "accessToken": "abc123"
}
```

est reçu,

alors :

```csharp
connexion.JetonAcces
```

contient :

```text
abc123
```

---

# Sauvegarde du token

## Pourquoi ?

Un token est une preuve d'authentification.

Sans sauvegarde :

```text
Fermeture application
    ↓
Token perdu
    ↓
Nouvelle connexion obligatoire
```

---

## Solution

Utilisation de SecureStorage.

```csharp
await SecureStorage.Default.SetAsync(
    "accessToken",
    connexion.JetonAcces);
```

---

## Ce que fait cette ligne

```text
Jeton reçu depuis l'API
        ↓
Enregistrement sécurisé
        ↓
Conservation après fermeture
```

---

# AccueilPage

## Rôle

Page temporaire servant uniquement aux tests.

Elle permet de vérifier :

- la connexion
- la navigation
- le profil
- le changement de thème
- la déconnexion

---

## Contenu

```text
Accueil
├── Catalogue (temporaire)
├── Portefeuille (temporaire)
└── Bouton Profil
```

---

# Bouton Profil

## Rôle

Permet d'ouvrir la page Profil.

Commande :

```csharp
AfficherProfilCommand
```

Action :

```csharp
new ProfilTemporairePage()
```

---

# ProfilTemporairePage

## Rôle

Page de paramètres temporaire.

Contient :

```text
Profil
├── Changer thème
└── Déconnexion
```

---

# Thème clair / sombre

## Fonctionnement

Lorsque l'utilisateur clique :

```text
Changer thème
```

Le code suivant est exécuté :

```csharp
Application.Current.UserAppTheme =
    Application.Current.UserAppTheme ==
    AppTheme.Dark
    ? AppTheme.Light
    : AppTheme.Dark;
```

---

## Explication

Si le thème est sombre :

```text
Dark
```

Il devient :

```text
Light
```

Sinon :

```text
Dark
```

---

# Déconnexion

## Rôle

Permet de supprimer complètement la session.

---

## Méthode

```csharp
public void Deconnexion()
{
    SecureStorage.Default.Remove("accessToken");

    client.DefaultRequestHeaders.Authorization = null;
}
```

---

## Explications

### Suppression du token

```csharp
SecureStorage.Default.Remove("accessToken");
```

Supprime le token enregistré.

Avant :

```text
accessToken = abc123
```

Après :

```text
accessToken = null
```

---

### Suppression de l'autorisation

```csharp
client.DefaultRequestHeaders.Authorization = null;
```

Le HttpClient n'est plus authentifié.

Il ne peut plus accéder aux routes protégées.

---

# Retour à la connexion

Après déconnexion :

```csharp
Application.Current.MainPage =
    new NavigationPage(
        new ConnexionPage());
```

---

## Pourquoi MainPage ?

Si on faisait :

```csharp
Navigation.PushAsync(...)
```

l'utilisateur pourrait revenir sur les pages précédentes avec le bouton Retour.

Exemple :

```text
Connexion
↓
Accueil
↓
Profil
↓
Déconnexion
↓
Connexion
```

Bouton retour :

```text
Profil
```

Ce serait une erreur.

---

## Avantage de MainPage

```csharp
Application.Current.MainPage =
    new NavigationPage(
        new ConnexionPage());
```

reconstruit toute l'application.

Résultat :

```text
Connexion
```

et uniquement :

```text
Connexion
```

Aucune page précédente n'est accessible.

---

# État actuel

## Terminé

✅ Connexion

✅ Inscription

✅ Réponse API

✅ Sauvegarde du token

✅ Accueil temporaire

✅ Profil temporaire

✅ Changement de thème

✅ Déconnexion

---

## À faire plus tard

⬜ Restauration automatique de session

⬜ Diagramme de séquence UML

⬜ Catalogue

⬜ Portefeuille

⬜ Historique

⬜ Réservations

⬜ Cadeaux

⬜ Temps réel