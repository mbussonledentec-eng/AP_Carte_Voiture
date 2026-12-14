using APCommun.Tests.Outils;
using APCommun.VueModels;

namespace APCommun.Tests.Integration
{
    /// <summary>
    /// DA-27 / RM006 : achat dont la réponse est perdue. L'écran d'achat et le vrai ServiceApi travaillent
    /// ensemble face à un faux serveur qui respecte l'idempotence : il exécute chaque clé une seule fois
    /// et renvoie ensuite le même résultat. Validation demandée : deux offres semblables achetées à quelques
    /// secondes d'intervalle ne sont jamais confondues.
    /// </summary>
    public class AchatRejeuTests
    {
        private const string IdOffre1 = "11111111-1111-1111-1111-111111111111";
        private const string IdOffre2 = "22222222-2222-2222-2222-222222222222";

        private readonly FauxGestionnaireHttp serveur = new();
        private readonly Carte carte = Fabrique.Carte("Alpine", "A110");

        // Mémoire du faux serveur : clé d'idempotence → réponse de l'achat exécuté
        private readonly Dictionary<string, string> resultatParCle = new();
        private readonly List<string> offresVendues = new();

        public AchatRejeuTests()
        {
            // Deux offres identiques pour l'utilisateur : même carte, même prix, même vendeur.
            serveur.Repondre("GET", $"cards/{carte.Id}/offers", 200,
                "[{\"id\":\"" + IdOffre1 + "\",\"price\":50,\"seller\":{\"username\":\"bob\",\"displayName\":\"Bob\"}}," +
                " {\"id\":\"" + IdOffre2 + "\",\"price\":50,\"seller\":{\"username\":\"bob\",\"displayName\":\"Bob\"}}]");

            serveur.RepondreSelon("POST", "orders/buy", requete =>
            {
                string cle = requete.CleIdempotence!;
                if (resultatParCle.TryGetValue(cle, out string? dejaExecute))
                    return FauxGestionnaireHttp.Reponse(200, dejaExecute);   // même clé : même résultat (RM006)

                // Première demande : l'achat est exécuté… mais la réponse se perd en route.
                string offre = requete.Corps!.Contains(IdOffre1) ? IdOffre1 : IdOffre2;
                offresVendues.Add(offre);
                resultatParCle[cle] = "{\"status\":\"completed\",\"transactionId\":\"T-" + offresVendues.Count +
                                      "\",\"price\":50}";
                throw new HttpRequestException("Réponse perdue (test)");
            });
        }

        private AchatViewModel NouvelEcran(ServiceApi service) =>
            new AchatViewModel(service, service, service, new FauxNavigation())
            {
                Carte = carte,
                DelaiRejeu = TimeSpan.Zero
            };

        private static async Task AcheterAsync(AchatViewModel ecran, string idOffre)
        {
            await ecran.ChargerCommand.ExecuteAsync(null);
            ecran.Choisir(ecran.Offres.First(o => o.Id == idOffre));
            await ecran.ConfirmerAchatCommand.ExecuteAsync(null);
        }

        [Fact]
        public async Task DA27_deux_offres_semblables_achetees_coup_sur_coup_ne_sont_jamais_confondues()
        {
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            AchatViewModel premier = NouvelEcran(service);
            AchatViewModel second = NouvelEcran(service);

            await AcheterAsync(premier, IdOffre1);
            await AcheterAsync(second, IdOffre2);

            // Chaque écran affiche le reçu exact de SON offre, renvoyé par le serveur
            Assert.True(premier.EtapeRecu);
            Assert.True(second.EtapeRecu);
            Assert.Equal("T-1", premier.Recu!.Reference);
            Assert.Equal("T-2", second.Recu!.Reference);

            // Le serveur n'a exécuté que deux achats, un par offre (aucun doublon malgré les rejeux)
            Assert.Equal(new[] { IdOffre1, IdOffre2 }, offresVendues);

            // Quatre envois : chaque clé a servi deux fois, toujours pour la même offre
            List<RequeteRecue> achats = serveur.Requetes.Where(r => r.Chemin == "orders/buy").ToList();
            Assert.Equal(4, achats.Count);
            foreach (IGrouping<string?, RequeteRecue> parCle in achats.GroupBy(r => r.CleIdempotence))
            {
                Assert.Equal(2, parCle.Count());
                Assert.Single(parCle.Select(r => r.Corps).Distinct());
            }
            Assert.Equal(2, achats.Select(r => r.CleIdempotence).Distinct().Count());
        }

        [Fact]
        public async Task DA27_aucune_lecture_de_l_historique_pour_deviner_un_achat()
        {
            ServiceApi service = await Fabrique.ServiceConnecteAsync(serveur);
            AchatViewModel ecran = NouvelEcran(service);

            await AcheterAsync(ecran, IdOffre1);

            Assert.Equal("T-1", ecran.Recu!.Reference);
            Assert.DoesNotContain(serveur.Requetes, r => r.Chemin.StartsWith("transactions"));
        }
    }
}
