using CommunityToolkit.Mvvm.ComponentModel;

namespace APCommun.VueModeles;

/// <summary>
/// Offre affichée sur la fiche d'une carte. Les actions autorisées découlent de l'état serveur (EF032, RM003, RM004) :
/// le client masque ou désactive une action que le serveur n'autoriserait pas, mais ne la décide jamais seul.
/// </summary>
public sealed partial class OfferItemViewModel : ObservableObject
{
    private readonly IClock _clock;
    private readonly UserProfile? _me;
    private readonly Reservation? _knownReservation;
    private Offer _offer;

    public OfferItemViewModel(Offer offer, UserProfile? me, Reservation? knownReservation, IClock clock)
    {
        _offer = offer; _me = me; _knownReservation = knownReservation; _clock = clock;
        Tick();
    }

    public Guid Id => _offer.Id;
    public Guid? CopyId => _offer.CopyId;
    public long? Version => _offer.Version;
    public decimal Price => _offer.Price;
    public string Currency => _offer.Currency;
    public OfferStatus Status => _offer.Status;
    public string PriceText => Formatters.Money(_offer.Price, _offer.Currency);
    public string SellerText => _offer.SellerName ?? "—";
    public string StatusText => Status == OfferStatus.Unknown && !string.IsNullOrWhiteSpace(_offer.RawStatus) ? _offer.RawStatus : Formatters.OfferStatus(Status);

    public bool IsMine => _me is not null &&
        ((!string.IsNullOrEmpty(_offer.SellerId) && string.Equals(_offer.SellerId, _me.Id, StringComparison.OrdinalIgnoreCase)) ||
         (!string.IsNullOrEmpty(_offer.SellerName) && string.Equals(_offer.SellerName, _me.Username, StringComparison.OrdinalIgnoreCase)));

    public Guid? ReservationId => _offer.ReservationId ?? _knownReservation?.Id;
    public DateTimeOffset? ReservationExpiresAt => _offer.ReservationExpiresAt ?? _knownReservation?.ExpiresAt;

    public bool IsReservedByMe =>
        Status == OfferStatus.Reserved &&
        (_knownReservation is not null ||
         (_me is not null && !string.IsNullOrEmpty(_offer.ReservedBy) &&
          (string.Equals(_offer.ReservedBy, _me.Id, StringComparison.OrdinalIgnoreCase) ||
           string.Equals(_offer.ReservedBy, _me.Username, StringComparison.OrdinalIgnoreCase))));

    public bool IsReservedByOther => Status == OfferStatus.Reserved && !IsReservedByMe;

    [ObservableProperty] private string _remainingText = "";

    /// <summary>Vrai quand la réservation a dépassé son échéance : aucune confirmation avant d'avoir relu l'état serveur (RM004).</summary>
    public bool IsReservationExpired =>
        Status == OfferStatus.Reserved && ReservationExpiresAt is { } end && end <= _clock.UtcNow;

    public bool CanBuy => !IsMine && !IsReservationExpired &&
        (Status == OfferStatus.Active || (Status == OfferStatus.Reserved && IsReservedByMe));
    public bool CanReserve => !IsMine && Status == OfferStatus.Active;
    public bool CanCancelReservation => IsReservedByMe && ReservationId is not null && !IsReservationExpired;
    public bool CanEdit => IsMine && Status == OfferStatus.Active;
    public bool CanWithdraw => IsMine && Status is OfferStatus.Active or OfferStatus.Reserved;
    public bool ShowRemaining => Status == OfferStatus.Reserved && ReservationExpiresAt is not null && !IsReservationExpired;
    public bool IsUnavailable => Status is OfferStatus.Sold or OfferStatus.Withdrawn or OfferStatus.Expired || IsReservationExpired;

    public string ReservationText => IsReservedByMe
        ? $"{Strings.Get("Card.ReservedByYou")} · {Strings.Get("Card.ReservationLeft", RemainingText)}"
        : IsReservedByOther ? Strings.Get("Card.ReservedBy") : "";

    public string AccessibleDescription =>
        $"{PriceText}, {SellerText}, {StatusText}" + (ShowRemaining ? $", {Strings.Get("Card.ReservationLeft", RemainingText)}" : "");

    /// <summary>Mise à jour par événement : une version plus ancienne que celle déjà affichée est ignorée (événements désordonnés).</summary>
    public bool ApplyUpdate(OfferUpdate update)
    {
        if (update.Version is { } v && _offer.Version is { } current && v < current) return false;
        _offer = _offer with
        {
            Price = update.Price ?? _offer.Price,
            Status = update.Status is null ? _offer.Status : StatusParser.Offer(update.Status),
            RawStatus = update.Status ?? _offer.RawStatus,
            Version = update.Version ?? _offer.Version
        };
        RaiseAll();
        return true;
    }

    public void ApplyReservation(ReservationUpdate update)
    {
        _offer = _offer with { ReservationId = update.ReservationId, ReservationExpiresAt = update.ExpiresAt ?? _offer.ReservationExpiresAt };
        RaiseAll();
    }

    /// <summary>Appelé chaque seconde pendant l'affichage : met à jour le compte à rebours (EF033).</summary>
    public void Tick()
    {
        var left = ReservationExpiresAt is { } end ? end - _clock.UtcNow : (TimeSpan?)null;
        RemainingText = left is { } l ? Formatters.Remaining(l) : "";
        OnPropertyChanged(nameof(IsReservationExpired));
        OnPropertyChanged(nameof(CanBuy));
        OnPropertyChanged(nameof(CanCancelReservation));
        OnPropertyChanged(nameof(ShowRemaining));
        OnPropertyChanged(nameof(ReservationText));
        OnPropertyChanged(nameof(IsUnavailable));
    }

    private void RaiseAll()
    {
        OnPropertyChanged(string.Empty);
        Tick();
    }
}
