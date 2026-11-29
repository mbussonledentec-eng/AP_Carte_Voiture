using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace APCommun.VueModeles;

/// <summary>Connexion et création de compte (EF001). Aucun détail sensible dans les messages d'erreur ; le mot de passe n'est jamais journalisé.</summary>
public sealed partial class LoginViewModel : ObservableObject
{
    private readonly IAuthService _auth;
    private readonly INavigationService _navigation;

    public LoginViewModel(IAuthService auth, INavigationService navigation)
    {
        _auth = auth; _navigation = navigation;
    }

    [ObservableProperty] private string _username = "";
    [ObservableProperty] private string _password = "";
    [ObservableProperty] private string _displayName = "";
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(SubmitText), nameof(ToggleText))] private bool _isRegisterMode;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(HasError))] private string _errorMessage = "";
    [ObservableProperty] private bool _isBusy;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);
    public string SubmitText => IsRegisterMode ? Strings.Get("Login.Register") : Strings.Get("Login.Submit");
    public string ToggleText => IsRegisterMode ? Strings.Get("Login.Title") : Strings.Get("Login.Register");

    [RelayCommand]
    private void ToggleMode()
    {
        IsRegisterMode = !IsRegisterMode;
        ErrorMessage = "";
    }

    /// <summary>La commande est désactivée pendant l'exécution : pas de double soumission (EF035).</summary>
    [RelayCommand]
    private async Task SubmitAsync()
    {
        ErrorMessage = "";
        if (string.IsNullOrWhiteSpace(Username) || string.IsNullOrEmpty(Password))
        {
            ErrorMessage = Strings.Get("Login.MissingFields");
            return;
        }
        if (IsRegisterMode && string.IsNullOrWhiteSpace(DisplayName))
        {
            ErrorMessage = Strings.Get("Login.MissingDisplayName");
            return;
        }

        IsBusy = true;
        try
        {
            if (IsRegisterMode) await _auth.RegisterAsync(Username, DisplayName, Password);
            else await _auth.LoginAsync(Username, Password);
            Password = "";
            await _navigation.SwitchToMainAsync();
        }
        catch (ApiException ex) when (!IsRegisterMode && ex.Kind is ApiErrorKind.Unauthorized or ApiErrorKind.Validation or ApiErrorKind.NotFound or ApiErrorKind.Forbidden)
        {
            // Message volontairement générique : ne révèle pas si l'identifiant existe (EF001).
            ErrorMessage = Strings.Get("Login.Invalid");
        }
        catch (Exception ex)
        {
            var info = ErrorCatalog.Describe(ex);
            ErrorMessage = $"{info.Message} {info.RecoveryAction}.";
        }
        finally { IsBusy = false; }
    }
}
