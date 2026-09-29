using System;
using System.Collections.Generic;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AP.VueModel
{
    public partial class FaussePageaccueilVueModel : ObservableObject , IQueryAttributable
    {
        [ObservableProperty]
        private string nom;
        [ObservableProperty]
        private string password;
        public FaussePageaccueilVueModel()
        {
            nom = string.Empty;
            password = string.Empty;
        }
        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            Nom = query.TryGetValue("user", out object? value)
                ? value?.ToString() ?? string.Empty
                : string.Empty;
            Nom = string.Equals(Nom, "User", StringComparison.Ordinal)
                ? $"Bienvenue {Nom}"
                : "Vous n'êtes pas authentifié";
            Password = query.TryGetValue("pass", out object? value1)
                ? value1?.ToString() ?? string.Empty
                : string.Empty;
            Password = string.Equals(Password, "Pass", StringComparison.Ordinal)
                ? $"Bienvenue {Password}"
                : "Vous n'êtes pas authentifié";
        }

        [RelayCommand]
        private async Task Retour()
        {
            await Shell.Current.GoToAsync("..");
        }
    }
}
