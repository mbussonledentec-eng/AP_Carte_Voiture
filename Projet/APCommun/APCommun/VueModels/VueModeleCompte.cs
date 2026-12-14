using APCommun.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace APCommun.VueModels
{
    /// <summary>
    /// Base des ViewModels d'onglet (Marché, Garage, Vendre, Réservations, Ordres).
    /// Les pages des onglets restent en mémoire dans le Shell : sans effacement, le compte suivant
    /// verrait les données du précédent (surtout hors ligne, quand rien ne les remplace).
    /// À la déconnexion, Session.Vider() envoie l'événement Videe et chaque écran se remet à zéro (DA-29).
    /// </summary>
    public abstract class VueModeleCompte : ObservableObject
    {
        protected VueModeleCompte(ISession session)
        {
            // Les onglets vivent aussi longtemps que le Shell : l'abonnement n'a pas besoin d'être retiré.
            session.Videe += (_, _) => ViderDonnees();
        }

        /// <summary>Remet l'écran dans son état de départ : listes vides, formulaire et messages effacés.</summary>
        protected abstract void ViderDonnees();
    }
}
