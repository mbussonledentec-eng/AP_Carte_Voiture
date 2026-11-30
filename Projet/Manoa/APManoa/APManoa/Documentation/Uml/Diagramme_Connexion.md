# Diagramme de séquence - Connexion et restauration de session

## Objectif

Ce diagramme décrit le processus d'authentification de l'utilisateur ainsi que la restauration d'une session existante.

## Participants

- Utilisateur
- LoginPage
- LoginViewModel
- AuthService
- SecureStorage
- API REST

## Scénario principal

1. L'utilisateur saisit ses identifiants.
2. LoginPage transmet l'action au LoginViewModel.
3. LoginViewModel demande l'authentification à AuthService.
4. AuthService appelle l'API.
5. L'API valide l'utilisateur.
6. Les jetons sont retournés.
7. AuthService enregistre les jetons dans SecureStorage.
8. L'application ouvre l'écran d'accueil.

## Cas alternatifs

- Identifiants invalides.
- Jeton expiré.
- Session restaurée au démarrage.
- Déconnexion.