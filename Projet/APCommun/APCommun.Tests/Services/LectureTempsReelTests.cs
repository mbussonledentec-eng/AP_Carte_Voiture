using System.Text.Json;

namespace APCommun.Tests.Services
{
    /// <summary>
    /// Lecture des messages SignalR (section 7.2, annexe A) : quote.updated, offer.updated,
    /// reservation.updated, order.executed, gift.received. Montants en decimal (RM012), dates en UTC (RM011).
    /// </summary>
    public class LectureTempsReelTests
    {
        private static JsonElement Json(string texte) => JsonDocument.Parse(texte).RootElement;

        [Fact]
        public void Quote_updated()
        {
            Guid id = Guid.NewGuid();

            CoursRecu c = ServiceTempsReel.LireCours(Json(
                "{\"cardId\":\"" + id + "\",\"price\":17.68,\"change\":-0.5,\"currency\":\"CRD\"," +
                "\"timestamp\":\"2026-11-30T10:00:00Z\",\"version\":598810}"));

            Assert.Equal(id, c.CarteId);
            Assert.Equal(17.68m, c.Prix);
            Assert.Equal(-0.5m, c.Variation);
            Assert.Equal(598810, c.Version);
            Assert.Equal(TimeSpan.Zero, c.Horodatage!.Value.Offset);
            Assert.Equal(new DateTime(2026, 11, 30, 10, 0, 0), c.Horodatage.Value.UtcDateTime);
        }

        [Fact]
        public void Quote_updated_prix_en_texte_et_noms_en_majuscules()
        {
            CoursRecu c = ServiceTempsReel.LireCours(Json("{\"CardId\":\"x\",\"Price\":\"12.5\"}"));

            Assert.Equal(12.5m, c.Prix);
            Assert.Equal(Guid.Empty, c.CarteId);   // identifiant invalide : ignoré par les écrans
        }

        [Fact]
        public void Offer_updated()
        {
            OffreModifiee o = ServiceTempsReel.LireOffre(Json("{\"offerId\":\"o7\",\"status\":\"sold\",\"price\":40}"));

            Assert.Equal("o7", o.OffreId);
            Assert.Equal("sold", o.Statut);
            Assert.Equal(40m, o.Prix);
        }

        [Fact]
        public void Reservation_updated()
        {
            ReservationModifiee r = ServiceTempsReel.LireReservation(Json(
                "{\"reservationId\":\"r1\",\"status\":\"expired\",\"expiresAt\":\"2026-11-30T10:05:00Z\"}"));

            Assert.Equal("r1", r.ReservationId);
            Assert.Equal("expired", r.Statut);
            Assert.NotNull(r.ExpireLe);
        }

        [Fact]
        public void Order_executed()
        {
            OrdreExecute o = ServiceTempsReel.LireOrdre(Json(
                "{\"orderId\":\"c9\",\"transactionId\":\"T-5\",\"status\":\"executed\"}"));

            Assert.Equal("c9", o.OrdreId);
            Assert.Equal("T-5", o.TransactionId);
        }

        [Fact]
        public void Gift_received_expediteur_texte_ou_objet()
        {
            CadeauRecu texte = ServiceTempsReel.LireCadeau(Json("{\"giftId\":\"g1\",\"sender\":\"bob\"}"));
            CadeauRecu objet = ServiceTempsReel.LireCadeau(Json("{\"giftId\":\"g2\",\"sender\":{\"username\":\"bob\",\"displayName\":\"Bob\"}}"));

            Assert.Equal("bob", texte.Expediteur);
            Assert.Equal("Bob", objet.Expediteur);
        }

        [Fact]
        public void Message_vide_ne_fait_pas_planter()
        {
            CoursRecu c = ServiceTempsReel.LireCours(Json("{}"));

            Assert.Equal(0m, c.Prix);
            Assert.Null(c.Horodatage);
        }

        [Fact]
        public void Reconnexion_progressive_0_2_5_10_puis_30_secondes()
        {
            int[] attendus = { 0, 2, 5, 10, 30, 30 };
            for (int essai = 0; essai < attendus.Length; essai++)
                Assert.Equal(TimeSpan.FromSeconds(attendus[essai]), ServiceTempsReel.TemporisationProgressive.Delai(essai));
        }
    }
}
