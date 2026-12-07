namespace APCommun.Tests.Modeles
{
    /// <summary>Garage (EF051 à EF053) : quantité, valeur, gain ou perte.</summary>
    public class LigneGarageTests
    {
        [Fact]
        public void Gain_et_performance_quand_le_cout_est_connu()
        {
            LigneGarage l = new LigneGarage
            {
                Carte = new Carte { Devise = "EUR" },
                Quantite = 2,
                ValeurActuelle = 150m,
                CoutAcquisition = 100m
            };

            Assert.Equal(50m, l.Gain);
            Assert.Equal(50m, l.GainPourcent);
            Assert.Equal("+50 € (+50,0 %)", l.GainAffiche);
            Assert.Equal("× 2 exemplaires", l.QuantiteAffichee);
        }

        [Fact]
        public void Perte_affichee_avec_le_signe_moins()
        {
            LigneGarage l = new LigneGarage { Carte = new Carte { Devise = "EUR" }, Quantite = 1, ValeurActuelle = 80m, CoutAcquisition = 100m };

            Assert.Equal(-20m, l.Gain);
            Assert.StartsWith("−20 €", l.GainAffiche);
        }

        [Fact]
        public void Cout_inconnu_pas_de_gain_invente()
        {
            LigneGarage l = new LigneGarage { Carte = new Carte(), Quantite = 1, ValeurActuelle = 80m, CoutAcquisition = null };

            Assert.Null(l.Gain);
            Assert.Equal("—", l.GainAffiche);
            Assert.Equal("Coût inconnu", l.CoutAffiche);
        }

        [Fact]
        public void Cout_nul_pas_de_division_par_zero()
        {
            LigneGarage l = new LigneGarage { Carte = new Carte(), Quantite = 1, ValeurActuelle = 10m, CoutAcquisition = 0m };

            Assert.Equal(10m, l.Gain);
            Assert.Null(l.GainPourcent);
        }
    }

    /// <summary>Ordres automatiques (EF042, RM007) et réservations (EF033, EF034, RM004).</summary>
    public class OrdreEtReservationTests
    {
        [Theory]
        [InlineData("active", "Actif", true)]
        [InlineData("executing", "En cours d'exécution", false)]
        [InlineData("executed", "Exécuté", false)]
        [InlineData("cancelled", "Annulé", false)]
        [InlineData("expired", "Expiré", false)]
        [InlineData("rejected", "Rejeté", false)]
        public void EF042_les_six_etats_d_un_ordre_sont_distingues(string statutApi, string libelle, bool modifiable)
        {
            OrdreAuto o = new OrdreAuto { Statut = statutApi };

            Assert.Equal(libelle, o.StatutLibelle);
            Assert.Equal(modifiable, o.PeutEtreModifie);   // RM007
        }

        [Fact]
        public void La_condition_d_un_ordre_est_lisible()
        {
            OrdreAuto achat = new OrdreAuto { EstAchat = true, Seuil = 40m, Devise = "EUR" };
            OrdreAuto vente = new OrdreAuto { EstAchat = false, Seuil = 60m, Devise = "EUR" };

            Assert.Equal("Achète si le cours ≤ 40 €", achat.Condition);
            Assert.Equal("Vend si le cours ≥ 60 €", vente.Condition);
        }

        [Fact]
        public void Une_reservation_depassee_est_expiree()
        {
            Reservation r = new Reservation { StatutBrut = "active", ExpireLe = DateTime.Now.AddSeconds(-1) };

            Assert.False(r.EstActive);
            Assert.Equal("Expirée", r.StatutLibelle);
            Assert.Equal("—", r.TempsRestantTexte);
        }

        [Fact]
        public void Une_reservation_en_cours_affiche_le_temps_restant()
        {
            Reservation r = new Reservation { StatutBrut = "active", ExpireLe = DateTime.Now.AddMinutes(4).AddSeconds(30) };

            Assert.True(r.EstActive);
            Assert.Equal("Active", r.StatutLibelle);
            Assert.Matches(@"^0[34]:\d\d$", r.TempsRestantTexte);
        }

        [Fact]
        public void Une_reservation_annulee_n_est_plus_active()
        {
            Reservation r = new Reservation { StatutBrut = "cancelled", ExpireLe = DateTime.Now.AddMinutes(5) };

            Assert.False(r.EstActive);
            Assert.Equal("Annulée", r.StatutLibelle);
        }
    }

    /// <summary>Messages d'erreur compréhensibles (EF036, §7.1).</summary>
    public class ApiExceptionTests
    {
        [Fact]
        public void Les_codes_HTTP_sont_traduits()
        {
            Assert.Equal(Textes.Erreur_SoldeInsuffisant, ApiException.Traduire(402, null));
            Assert.Equal(Textes.Erreur_OffreExpiree, ApiException.Traduire(410, null));
            Assert.Equal(Textes.Erreur_OffreIndisponible, ApiException.Traduire(409, null));
            Assert.Equal(Textes.Erreur_ConnexionImpossible, ApiException.Traduire(0, null));
            Assert.Equal(Textes.Erreur_SessionExpiree, ApiException.Traduire(401, null));
            Assert.Equal(Textes.Erreur_Serveur, ApiException.Traduire(503, null));
        }

        [Fact]
        public void Le_message_du_serveur_est_reconnu_meme_avec_un_autre_code()
        {
            Assert.Equal(Textes.Erreur_SoldeInsuffisant, ApiException.Traduire(400, "Insufficient balance"));
            Assert.Equal(Textes.Erreur_OffreIndisponible, ApiException.Traduire(400, "Offer already reserved"));
        }

        [Fact]
        public void Le_detail_de_l_API_est_garde_dans_le_message()
        {
            ApiException e = new ApiException(402, "Il vous manque 5 €");

            Assert.Equal(402, e.Statut);
            Assert.Equal(Textes.Erreur_SoldeInsuffisant, e.Titre);
            Assert.Equal("Il vous manque 5 €", e.Message);
        }
    }

    /// <summary>On ne peut pas acheter sa propre offre (règle d'interface de l'écran d'achat).</summary>
    public class MoiTests
    {
        [Fact]
        public void Le_vendeur_est_reconnu_par_id_ou_par_nom()
        {
            Moi moi = new Moi { Id = "u1", Username = "leo", DisplayName = "Léo" };

            Assert.True(moi.EstVendeur(new Offre { VendeurId = "U1" }));
            Assert.True(moi.EstVendeur(new Offre { VendeurUsername = "leo" }));
            Assert.True(moi.EstVendeur(new Offre { Vendeur = "Léo" }));
            Assert.False(moi.EstVendeur(new Offre { VendeurId = "u2", Vendeur = "Bob" }));
        }
    }

    /// <summary>Historique (EF062) : type et statut en toutes lettres (UX003).</summary>
    public class LigneHistoriqueTests
    {
        [Theory]
        [InlineData("buy", "Achat")]
        [InlineData("sell", "Vente")]
        [InlineData("gift_received", "Cadeau")]
        [InlineData("reservation", "Réservation")]
        [InlineData("", "Opération")]
        public void Le_type_est_traduit(string type, string libelle)
        {
            Assert.Equal(libelle, new LigneHistorique { TypeBrut = type }.TypeLibelle);
        }

        [Theory]
        [InlineData("completed", "Réussie")]
        [InlineData("failed", "Échouée")]
        [InlineData("cancelled", "Annulée")]
        [InlineData("pending", "En traitement")]
        public void Le_statut_est_traduit(string statut, string libelle)
        {
            Assert.Equal(libelle, new LigneHistorique { StatutBrut = statut }.StatutLibelle);
        }
    }
}
