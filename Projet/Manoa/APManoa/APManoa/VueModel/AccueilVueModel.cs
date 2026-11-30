using APManoa.Vue;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace APManoa.VueModel;

public partial class AccueilVueModel : ObservableObject
{
    [RelayCommand]
    private async Task AfficherProfil()
    {
        await Application.Current!.Windows[0]
            .Page!.Navigation
            .PushAsync(new ProfilPage());
    }
}