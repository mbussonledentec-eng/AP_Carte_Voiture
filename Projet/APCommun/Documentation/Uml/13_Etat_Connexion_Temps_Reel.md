# Diagramme d'états — Connexion temps réel

Version du projet : 1.3 (version commune unique) — Exigences : §7.2, §8.2, EF023, ENF010, REC04. Fichier : `13_Etat_Connexion_Temps_Reel.drawio`. Chaque transition est notée « événement [garde] / résultat ».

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
| Connectée, Reconnexion | Arrêtée | arrêt demandé | déconnexion ou arrière-plan ; ou retour du réseau pendant une reconnexion (`App.ReseauChange`, DA-30) | `ArreterAsync`, abonnements libérés ; un message reçu avant l'arrêt et traité après est ignoré (DA-29) |
| Arrêtée | Connexion | reprise | retour au premier plan, ou réseau revenu (relance immédiate, sans attendre le palier de 30 s), session valide | `DemarrerAsync` |

Pendant l'état **Arrêtée**, la fiche d'une carte n'envoie aucune requête de secours (arrière-plan, ENF010, DA-30).
