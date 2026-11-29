using APCommun.Services.Infrastructure;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace APCommun.VueModeles;

/// <summary>Offrir un exemplaire : bénéficiaire identifié par son pseudonyme, confirmation nommant la carte et le bénéficiaire (EF060, RM009).</summary>
public sealed partial class GiftViewModel : ViewModelBase, IParameterReceiver
{
    private readonly IGiftService _gifts;
    private readonly IdempotencyKeys _keys;

    public GiftViewModel(ScreenServices services, IGiftService gifts, IdempotencyKeys keys) : base(services)
    {
        _gifts = gifts; _keys = keys;
        SetContent();
    }

    public Guid CopyId { get; private set; }

    [ObservableProperty] private string _cardName = "";
    [ObservableProperty] private string _recipient = "";
    [ObservableProperty] private string _validationMessage = "";

    public bool HasValidationMessage => !string.IsNullOrEmpty(ValidationMessage);
    public string Title => Strings.Get("Gift.Title", CardName);

    partial void OnValidationMessageChanged(string value) => OnPropertyChanged(nameof(HasValidationMessage));
    partial void OnCardNameChanged(string value) => OnPropertyChanged(nameof(Title));

    public void ApplyParameters(IDictionary<string, object> parameters)
    {
        if (parameters.TryGetValue("copyId", out var id) && Guid.TryParse(id?.ToString(), out var copyId)) CopyId = copyId;
        if (parameters.TryGetValue("cardName", out var name)) CardName = name?.ToString() ?? "";
        Recipient = "";
        ValidationMessage = "";
    }

    /// <summary>Désactivée pendant l'envoi (EF035). La clé d'idempotence couvre les relances après un résultat inconnu.</summary>
    [RelayCommand]
    private async Task SubmitAsync()
    {
        var name = Recipient?.Trim() ?? "";
        if (name.Length == 0) { ValidationMessage = Strings.Get("Gift.MissingRecipient"); return; }
        if (string.Equals(name, Services.Session.CurrentUser?.Username, StringComparison.OrdinalIgnoreCase))
        { ValidationMessage = Strings.Get("Gift.SelfRecipient"); return; }
        if (CopyId == Guid.Empty) { ValidationMessage = Strings.Get("Card.NoCopies"); return; }
        ValidationMessage = "";

        if (!await Services.Dialogs.ConfirmAsync(Strings.Get("Gift.ConfirmTitle"), Strings.Get("Gift.ConfirmMessage", CardName, name),
                Strings.Get("Gift.Accept"), Strings.Get("Common.Cancel"))) return;

        IsBusy = true;
        var intent = $"gift:{CopyId}:{name.ToLowerInvariant()}";
        try
        {
            var receipt = await _gifts.GiftAsync(CopyId, name, _keys.GetOrCreate(intent));
            if (receipt.Status == TransactionStatus.Failed)
            {
                _keys.Release(intent);
                await Services.Dialogs.AlertAsync(Strings.Get("Gift.ConfirmTitle"), Strings.Get("Buy.NotConfirmed", receipt.RawStatus));
                return;
            }
            _keys.Release(intent);
            await Services.Dialogs.AlertAsync(Strings.Get("Gift.ConfirmTitle"), Strings.Get("Gift.Success", name));
            await Services.Navigation.GoBackAsync();
        }
        catch (ApiException ex) when (ex.IsOutcomeUnknown)
        {
            await ShowActionErrorAsync(ex);
        }
        catch (ApiException ex)
        {
            _keys.Release(intent);
            await ShowActionErrorAsync(ex);
        }
        finally { IsBusy = false; }
    }
}
