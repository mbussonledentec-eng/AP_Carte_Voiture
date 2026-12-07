using APCommun.Services;
using Microsoft.Extensions.DependencyInjection;

namespace APCommun.Vues;

/// <summary>
/// Les composants XAML (barre de titre, bandeaux) sont créés par le XAML et non par l'injection :
/// dès qu'ils sont attachés à l'application, ils récupèrent la session unique auprès du conteneur.
/// </summary>
internal static class LiaisonSession
{
    public static void Appliquer(VisualElement vue)
    {
        if (vue.Handler?.MauiContext?.Services.GetService<Session>() is Session session)
            vue.BindingContext = session;
    }
}
