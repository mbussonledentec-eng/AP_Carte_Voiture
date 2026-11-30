using APManoa.Services;
using APManoa.Vue;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace APManoa.VueModel;

public partial class InscriptionVueModel : ObservableObject
{
    private readonly AuthService service;
    public InscriptionVueModel(AuthService service)
    {
        this.service = service ?? throw new ArgumentNullException(nameof(service));
    }

    [ObservableProperty]
    private string username = "";

    [ObservableProperty]
    private string displayName = "";

    [ObservableProperty]
    private string password = "";

    [ObservableProperty]
    private string message = "";

    [RelayCommand]
    private async Task Inscription()
    {
        try
        {
            await service.InscriptionAsync(
                Username,
                DisplayName,
                Password);

            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            Message = ex.Message;
        }
    }
}
    