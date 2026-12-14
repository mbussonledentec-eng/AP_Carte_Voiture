using System.Globalization;
using System.Resources;

namespace APCommun.Services
{
    /// <summary>
    /// ENF009 : accès typé aux textes de Resources/Textes/Textes.resx.
    /// Dans le C# : Textes.Nav_Marche. Dans le XAML : Text="{x:Static services:Textes.Nav_Marche}".
    /// Les textes avec {0} se complètent avec string.Format(Textes.Format, valeur).
    /// </summary>
    public static class Textes
    {
        private static readonly ResourceManager Gestionnaire =
            new("APCommun.Resources.Textes.Textes", typeof(Textes).Assembly);

        // Si une clé manque, on affiche la clé plutôt que de faire planter l'application
        private static string Lire(string cle) =>
            Gestionnaire.GetString(cle, CultureInfo.CurrentUICulture) ?? cle;

        public static string Nav_Marche => Lire(nameof(Nav_Marche));
        public static string Nav_Garage => Lire(nameof(Nav_Garage));
        public static string Nav_Echanges => Lire(nameof(Nav_Echanges));
        public static string Nav_Plus => Lire(nameof(Nav_Plus));
        public static string Titre_Marche => Lire(nameof(Titre_Marche));
        public static string Titre_Garage => Lire(nameof(Titre_Garage));
        public static string Titre_Plus => Lire(nameof(Titre_Plus));
        public static string Titre_Parametres => Lire(nameof(Titre_Parametres));
        public static string Titre_Historique => Lire(nameof(Titre_Historique));
        public static string Titre_HistoriqueCarte => Lire(nameof(Titre_HistoriqueCarte));
        public static string SousTitre_Historique => Lire(nameof(SousTitre_Historique));
        public static string SousTitre_HistoriqueCarte => Lire(nameof(SousTitre_HistoriqueCarte));
        public static string Erreur_SoldeInsuffisant => Lire(nameof(Erreur_SoldeInsuffisant));
        public static string Erreur_OffreExpiree => Lire(nameof(Erreur_OffreExpiree));
        public static string Erreur_OffreIndisponible => Lire(nameof(Erreur_OffreIndisponible));
        public static string Erreur_ConnexionImpossible => Lire(nameof(Erreur_ConnexionImpossible));
        public static string Erreur_SessionExpiree => Lire(nameof(Erreur_SessionExpiree));
        public static string Message_Reconnexion => Lire(nameof(Message_Reconnexion));
        public static string Erreur_NonAutorise => Lire(nameof(Erreur_NonAutorise));
        public static string Erreur_Introuvable => Lire(nameof(Erreur_Introuvable));
        public static string Erreur_DemandeInvalide => Lire(nameof(Erreur_DemandeInvalide));
        public static string Erreur_Serveur => Lire(nameof(Erreur_Serveur));
        public static string Erreur_OperationImpossible => Lire(nameof(Erreur_OperationImpossible));
        public static string Message_ServeurNeRepondPas => Lire(nameof(Message_ServeurNeRepondPas));
        public static string Message_ServeurInjoignable => Lire(nameof(Message_ServeurInjoignable));
        public static string Message_IdentifiantsIncorrects => Lire(nameof(Message_IdentifiantsIncorrects));
        public static string Message_PortefeuilleAbsent => Lire(nameof(Message_PortefeuilleAbsent));
        public static string Bandeau_HorsLigne => Lire(nameof(Bandeau_HorsLigne));
        public static string Bandeau_TempsReelInterrompu => Lire(nameof(Bandeau_TempsReelInterrompu));
        public static string Alerte_OrdreExecute => Lire(nameof(Alerte_OrdreExecute));
        public static string Alerte_OrdreRejete => Lire(nameof(Alerte_OrdreRejete));
        public static string Alerte_CadeauRecu => Lire(nameof(Alerte_CadeauRecu));
        public static string Alerte_UnJoueur => Lire(nameof(Alerte_UnJoueur));
        public static string Alerte_ReservationExpiree => Lire(nameof(Alerte_ReservationExpiree));
        public static string Cours_Perime => Lire(nameof(Cours_Perime));
        public static string Catalogue_HorsLigneCache => Lire(nameof(Catalogue_HorsLigneCache));
        public static string Catalogue_Reprise => Lire(nameof(Catalogue_Reprise));
        public static string Cours_PerimeCourt => Lire(nameof(Cours_PerimeCourt));
        public static string Achat_CoursPerime => Lire(nameof(Achat_CoursPerime));
        public static string Achat_OffreDisparue => Lire(nameof(Achat_OffreDisparue));
        public static string Achat_PrixChange => Lire(nameof(Achat_PrixChange));
        public static string Achat_NonConfirme => Lire(nameof(Achat_NonConfirme));
        public static string Achat_ResultatInconnu => Lire(nameof(Achat_ResultatInconnu));
        public static string Achat_PeutEtreDejaAchete => Lire(nameof(Achat_PeutEtreDejaAchete));
        public static string Cours_EnDirect => Lire(nameof(Cours_EnDirect));
        public static string Cours_Secours => Lire(nameof(Cours_Secours));
        public static string Cours_MisAJour => Lire(nameof(Cours_MisAJour));
        public static string Cours_HeureIndisponible => Lire(nameof(Cours_HeureIndisponible));
        public static string Theme_Clair => Lire(nameof(Theme_Clair));
        public static string Theme_Sombre => Lire(nameof(Theme_Sombre));
        public static string Reseau_Connecte => Lire(nameof(Reseau_Connecte));
        public static string Reseau_HorsLigne => Lire(nameof(Reseau_HorsLigne));
        public static string TempsReel_Connecte => Lire(nameof(TempsReel_Connecte));
        public static string TempsReel_Connexion => Lire(nameof(TempsReel_Connexion));
        public static string TempsReel_Reconnexion => Lire(nameof(TempsReel_Reconnexion));
        public static string TempsReel_Arrete => Lire(nameof(TempsReel_Arrete));
        public static string Deconnexion_Titre => Lire(nameof(Deconnexion_Titre));
        public static string Deconnexion_Question => Lire(nameof(Deconnexion_Question));
        public static string Deconnexion_Oui => Lire(nameof(Deconnexion_Oui));
        public static string Bouton_Annuler => Lire(nameof(Bouton_Annuler));
        public static string Bouton_Ok => Lire(nameof(Bouton_Ok));
        public static string Periode_1h => Lire(nameof(Periode_1h));
        public static string Periode_24h => Lire(nameof(Periode_24h));
        public static string Periode_7j => Lire(nameof(Periode_7j));
        public static string Periode_30j => Lire(nameof(Periode_30j));
        public static string Periode_Tout => Lire(nameof(Periode_Tout));
        public static string Graphique_Periode => Lire(nameof(Graphique_Periode));
        public static string Graphique_Indisponible => Lire(nameof(Graphique_Indisponible));
        public static string Graphique_PasAssezDePoints => Lire(nameof(Graphique_PasAssezDePoints));
        public static string Graphique_Bornes => Lire(nameof(Graphique_Bornes));
        public static string Bouton_Confirmer => Lire(nameof(Bouton_Confirmer));
        public static string Confirmation_Titre => Lire(nameof(Confirmation_Titre));
        public static string Vente_RecapPublication => Lire(nameof(Vente_RecapPublication));
        public static string Vente_RecapModification => Lire(nameof(Vente_RecapModification));
        public static string Ordre_RecapAnnulation => Lire(nameof(Ordre_RecapAnnulation));
    }
}
