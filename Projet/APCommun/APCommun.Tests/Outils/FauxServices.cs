using System.Collections.ObjectModel;

namespace APCommun.Tests.Outils
{
    // Doubles de test : ils remplacent les vrais services pour tester un ViewModel seul.
    // Chaque faux service renvoie ce qu'on lui a préparé et compte les appels reçus.

    /// <summary>Faux service de connexion : joueur « leo » avec un solde réglable.</summary>
    public class FauxAuthentification : IAuthentificationService
    {
        public bool EstAuthentifie => true;
        public Moi? Profil { get; set; } = new Moi { Id = "u1", Username = "leo", DisplayName = "Léo", Solde = 1000m };
        public event EventHandler? SessionExpiree;
        public void ExpirerSession() => SessionExpiree?.Invoke(this, EventArgs.Empty);

        public Task SeConnecterAsync(string identifiant, string motDePasse) => Task.CompletedTask;
        public Task InscriptionAsync(string username, string displayName, string password) => Task.CompletedTask;
        public Task<bool> RestaurerSessionAsync() => Task.FromResult(true);
        public Task<bool> AssurerAuthentificationAsync() => Task.FromResult(true);
        public void Deconnexion() { }
        public Task<Moi> RecupererMoiAsync() => Task.FromResult(Profil!);
        public Task ActualiserSoldeAsync() => Task.CompletedTask;
        public Task<string?> ObtenirJetonAsync() => Task.FromResult<string?>("jeton");
    }

    /// <summary>Faux catalogue : offres, détail et cours préparés par le test.</summary>
    public class FauxCatalogue : ICatalogueService
    {
        /// <summary>Listes d'offres renvoyées appel après appel (la dernière est réutilisée).</summary>
        public Queue<List<Offre>> OffresSuccessives { get; } = new();
        public DetailCarte Detail { get; set; } = new DetailCarte();
        public CoursCarte? Cours { get; set; }
        public int AppelsOffres { get; private set; }

        public Dictionary<Guid, Carte> CartesConnues { get; } = new();

        /// <summary>Pages du catalogue renvoyées par RecupererPageCartesAsync (page 1 = Pages[0]).</summary>
        public List<List<Carte>> Pages { get; } = new();
        /// <summary>Numéro de la page qui échoue (0 = aucune) : simule une coupure réseau (REC14).</summary>
        public int PageEnErreur { get; set; }
        public List<int> PagesDemandees { get; } = new();

        public Task<(List<Carte> Items, int TotalPages)> RecupererPageCartesAsync(int page, int taille = 20, CancellationToken annulation = default)
        {
            PagesDemandees.Add(page);
            if (page == PageEnErreur) throw new ApiException(0, "Impossible de joindre le serveur.");
            List<Carte> items = page <= Pages.Count ? Pages[page - 1] : new List<Carte>();
            return Task.FromResult((items, Math.Max(Pages.Count, 1)));
        }

        public Task<List<Carte>> RecupererCartesAsync(CancellationToken annulation = default) => Task.FromResult(Pages.SelectMany(p => p).ToList());
        public Task<DetailCarte> RecupererDetailAsync(Carte carte, CancellationToken annulation = default) => Task.FromResult(Detail);
        public Task<CoursCarte?> RecupererCoursAsync(Guid idCarte, CancellationToken annulation = default) => Task.FromResult(Cours);

        public Task<List<Offre>> RecupererOffresAsync(Carte carte, CancellationToken annulation = default)
        {
            AppelsOffres++;
            if (OffresSuccessives.Count == 0) return Task.FromResult(new List<Offre>());
            List<Offre> liste = OffresSuccessives.Count > 1 ? OffresSuccessives.Dequeue() : OffresSuccessives.Peek();
            // Copie : chaque appel renvoie de nouveaux objets, comme un vrai serveur
            return Task.FromResult(liste.Select(o => new Offre
            {
                Id = o.Id, Prix = o.Prix, Devise = o.Devise, Vendeur = o.Vendeur,
                VendeurUsername = o.VendeurUsername, ExpireLe = o.ExpireLe
            }).ToList());
        }
    }

    /// <summary>Faux service de transactions : achat, portefeuille et coûts préparés par le test.</summary>
    public class FauxTransactions : ITransactionService
    {
        /// <summary>Exceptions à lever aux prochains achats (vide = achat réussi).</summary>
        public Queue<Exception> ErreursAchat { get; } = new();
        public List<string> ClesRecues { get; } = new();

        public List<PositionPortefeuille> Portefeuille { get; set; } = new();
        public Dictionary<string, decimal> CoutsAchat { get; set; } = new();
        public int AppelsPortefeuille { get; private set; }

        public Task<Recu> AcheterAsync(Offre offre, Carte? carte, string cleIdempotence)
        {
            ClesRecues.Add(cleIdempotence);
            if (ErreursAchat.Count > 0) throw ErreursAchat.Dequeue();
            return Task.FromResult(new Recu { Reference = "T-1", Montant = offre.Prix, Devise = offre.Devise });
        }

        /// <summary>Reçu renvoyé par VerifierAchatAsync (null = aucun achat retrouvé dans l'historique).</summary>
        public Recu? AchatRetrouve { get; set; }
        public int AppelsVerification { get; private set; }

        public Task<Recu?> VerifierAchatAsync(Offre offre, Carte? carte, DateTime depuis)
        {
            AppelsVerification++;
            return Task.FromResult(AchatRetrouve);
        }

        public Task<Reservation> ReserverAsync(Offre offre) =>
            Task.FromResult(new Reservation { Id = "r1", OffreId = offre.Id, ExpireLe = DateTime.Now.AddMinutes(5) });

        public Task<List<Reservation>> RecupererReservationsAsync() => Task.FromResult(new List<Reservation>());
        public Task AnnulerReservationAsync(Reservation r) => Task.CompletedTask;

        public Task<List<PositionPortefeuille>> RecupererPortefeuilleAsync()
        {
            AppelsPortefeuille++;
            return Task.FromResult(Portefeuille);
        }

        public Task<Dictionary<string, decimal>> RecupererCoutsAchatAsync() => Task.FromResult(CoutsAchat);
        public Task<ObservableCollection<CartePossedee>> RecupererCartesPossedeesAsync() =>
            Task.FromResult(new ObservableCollection<CartePossedee>());
        public Task<List<Offre>> RecupererMesOffresAsync(IEnumerable<Carte> cartes) => Task.FromResult(new List<Offre>());
        /// <summary>Offres publiées ou modifiées (carte ou offre, prix).</summary>
        public List<(string Nom, decimal Prix)> OffresEnvoyees { get; } = new();

        public Task CreerOffreAsync(PositionPortefeuille position, decimal prix)
        {
            OffresEnvoyees.Add((position.Carte.NomComplet, prix));
            return Task.CompletedTask;
        }

        public Task ModifierOffreAsync(Offre offre, decimal prix)
        {
            OffresEnvoyees.Add((offre.NomCarte, prix));
            return Task.CompletedTask;
        }
        public Task SupprimerOffreAsync(Offre offre) => Task.CompletedTask;
    }

    /// <summary>Faux historique (EF054, EF062).</summary>
    public class FauxActivite : IActiviteService
    {
        public List<LigneHistorique> Historique { get; set; } = new();

        public Task<List<LigneHistorique>> RecupererHistoriqueAsync() => Task.FromResult(Historique);
        public List<NotificationApi> Notifications { get; set; } = new();
        public int AppelsNotifications { get; private set; }
        public List<string> NotificationsMarquees { get; } = new();

        public Task<List<NotificationApi>> RecupererNotificationsAsync()
        {
            AppelsNotifications++;
            return Task.FromResult(Notifications);
        }

        public Task MarquerNotificationLueAsync(NotificationApi notification)
        {
            NotificationsMarquees.Add(notification.Id);
            return Task.CompletedTask;
        }
        /// <summary>Exceptions à lever aux prochains cadeaux (vide = transfert réussi).</summary>
        public Queue<Exception> ErreursCadeau { get; } = new();
        public List<(string Destinataire, string Cle)> Cadeaux { get; } = new();

        public Task OffrirCarteAsync(PositionPortefeuille position, string destinataire, string cleIdempotence)
        {
            Cadeaux.Add((destinataire, cleIdempotence));
            if (ErreursCadeau.Count > 0) throw ErreursCadeau.Dequeue();
            return Task.CompletedTask;
        }
    }

    /// <summary>Faux service d'ordres automatiques (EF040 à EF043).</summary>
    public class FauxOrdres : IOrdreService
    {
        public List<OrdreAuto> Ordres { get; set; } = new();
        public List<(Carte Carte, bool Achat, decimal Seuil, int Quantite)> Crees { get; } = new();
        public int AppelsAnnulation { get; private set; }
        public Exception? ErreurAnnulation { get; set; }
        public int AppelsLecture { get; private set; }

        public Task<List<OrdreAuto>> RecupererOrdresAsync()
        {
            AppelsLecture++;
            return Task.FromResult(Ordres.ToList());
        }

        public Task CreerOrdreAsync(Carte carte, PositionPortefeuille? copie, bool achat, decimal seuil, DateTime expiration, int quantite = 1)
        {
            Crees.Add((carte, achat, seuil, quantite));
            return Task.CompletedTask;
        }

        public Task ModifierOrdreAsync(OrdreAuto ordre, decimal seuil, DateTime expiration) => Task.CompletedTask;

        public Task AnnulerOrdreAsync(OrdreAuto ordre)
        {
            AppelsAnnulation++;
            if (ErreurAnnulation != null) throw ErreurAnnulation;
            ordre.Statut = "cancelled";
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Faux canal temps réel : le test « envoie » lui-même les événements (Envoyer…),
    /// comme si le serveur SignalR les avait poussés.
    /// </summary>
    public class FauxTempsReel : ITempsReel
    {
        public EtatTempsReel Etat { get; set; } = EtatTempsReel.Connecte;
        public DateTime DernierEvenement { get; set; } = DateTime.Now;

        public event EventHandler<EtatTempsReel>? EtatChange;
        public event EventHandler<CoursRecu>? CoursMisAJour;
        public event EventHandler<OffreModifiee>? OffreMiseAJour;
        public event EventHandler<ReservationModifiee>? ReservationMiseAJour;
        public event EventHandler<OrdreExecute>? OrdreExecuteRecu;
        public event EventHandler<CadeauRecu>? CadeauArrive;
        public event EventHandler? Resynchronisation;

        public Task DemarrerAsync() => Task.CompletedTask;
        public Task ArreterAsync() => Task.CompletedTask;

        /// <summary>Nombre d'abonnés au cours (sert à vérifier qu'il n'y a pas de fuite d'abonnement).</summary>
        public int AbonnesCours => CoursMisAJour?.GetInvocationList().Length ?? 0;

        public void EnvoyerCours(CoursRecu c) => CoursMisAJour?.Invoke(this, c);
        public void EnvoyerEtat(EtatTempsReel e) { Etat = e; EtatChange?.Invoke(this, e); }
        public void EnvoyerOrdreExecute(OrdreExecute o) => OrdreExecuteRecu?.Invoke(this, o);
        public void EnvoyerCadeau(CadeauRecu c) => CadeauArrive?.Invoke(this, c);
        public void EnvoyerOffre(OffreModifiee o) => OffreMiseAJour?.Invoke(this, o);
        public void EnvoyerReservation(ReservationModifiee r) => ReservationMiseAJour?.Invoke(this, r);
        public void EnvoyerResynchronisation() => Resynchronisation?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Faux service de navigation : enregistre les routes demandées.</summary>
    public class FauxNavigation : INavigationService
    {
        public List<string> Routes { get; } = new();

        public Task AllerAsync(string route) { Routes.Add(route); return Task.CompletedTask; }
        public Task AllerAsync(string route, IDictionary<string, object> parametres) { Routes.Add(route); return Task.CompletedTask; }
        public Task RetourAsync() { Routes.Add(".."); return Task.CompletedTask; }
    }

    /// <summary>Faux service de dialogue : répond « oui » ou « non » sans fenêtre, et garde les textes affichés.</summary>
    public class FauxDialogue : IDialogueService
    {
        public bool Reponse { get; set; } = true;
        public List<string> Messages { get; } = new();

        public Task<bool> ConfirmerAsync(string titre, string message, string accepter, string refuser)
        {
            Messages.Add(message);
            return Task.FromResult(Reponse);
        }

        public Task InformerAsync(string titre, string message, string ok)
        {
            Messages.Add(message);
            return Task.CompletedTask;
        }
    }

    /// <summary>Faux cache du catalogue, en mémoire, isolé par compte comme le vrai.</summary>
    public class FauxCache : ICacheCatalogue
    {
        private readonly Dictionary<string, List<Carte>> parCompte = new();

        public Task SauvegarderAsync(string compte, IReadOnlyCollection<Carte> cartes)
        {
            parCompte[compte] = cartes.ToList();
            return Task.CompletedTask;
        }

        public Task<List<Carte>?> ChargerAsync(string compte) =>
            Task.FromResult(parCompte.TryGetValue(compte, out List<Carte>? l) ? l.ToList() : null);

        public void EffacerTout() => parCompte.Clear();

        public int NombreDeComptes => parCompte.Count;
    }

    /// <summary>Faux stockage sécurisé (jetons) : un simple dictionnaire.</summary>
    public class FauxStockageSecurise : Microsoft.Maui.Storage.ISecureStorage
    {
        public Dictionary<string, string> Valeurs { get; } = new();

        public Task<string?> GetAsync(string key) => Task.FromResult(Valeurs.TryGetValue(key, out string? v) ? v : null);
        public Task SetAsync(string key, string value) { Valeurs[key] = value; return Task.CompletedTask; }
        public bool Remove(string key) => Valeurs.Remove(key);
        public void RemoveAll() => Valeurs.Clear();
    }

    /// <summary>Fausses préférences (réservations locales) : un simple dictionnaire.</summary>
    public class FauxPreferences : Microsoft.Maui.Storage.IPreferences
    {
        public Dictionary<string, object?> Valeurs { get; } = new();

        public bool ContainsKey(string key, string? sharedName = null) => Valeurs.ContainsKey(key);
        public void Remove(string key, string? sharedName = null) => Valeurs.Remove(key);
        public void Clear(string? sharedName = null) => Valeurs.Clear();
        public void Set<T>(string key, T value, string? sharedName = null) => Valeurs[key] = value;
        public T Get<T>(string key, T defaultValue, string? sharedName = null) =>
            Valeurs.TryGetValue(key, out object? v) && v is T t ? t : defaultValue;
    }
}
