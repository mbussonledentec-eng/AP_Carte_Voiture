# Diagramme d'états — Connexion temps réel

Version du projet : 1.2 (version remise) — Exigences : §7.2, §8.2, EF023, ENF010, REC04. Fichier : `13_Etat_Connexion_Temps_Reel.drawio`. Chaque transition est notée « événement [garde] / résultat ».

États : Déconnectée, Connexion, Connectée, Reconnexion, **Arrêtée** (ajoutée, cahier §8.2 et `EtatTempsReel.Arrete`).

| De | Vers | Événement | Garde | Résultat |
|---|---|---|---|---|
| (initial) | Déconnectée | démarrage de l'application | — | — |
| Déconnectée | Connexion | `DemarrerAsync` | session authentifiée | ouverture du canal |
| Connexion | Déconnectée | échec | réseau absent ou refus | bandeau « hors ligne » |
| Connexion | Connectée | connexion réussie | canal ouvert | relecture REST |
| Connectée | Reconnexion | perte de connexion | canal interrompu | cours marqué périmé |
| Reconnexion | Connectée | succès | reconnexion réussie | relecture REST |
| Reconnexion | Déconnectée | échec | reconnexion impossible | état déconnecté |
| Connectée, Reconnexion | Arrêtée | arrêt demandé | déconnexion ou arrière-plan | `ArreterAsync`, abonnements libérés |
| Arrêtée | Connexion | reprise | retour au premier plan, session valide | `DemarrerAsync` |
