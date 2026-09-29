using System;
using System.Collections.Generic;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
namespace AP.VueModel
{
    public partial class ConnexionVueModel : ObservableObject
    {
        [ObservableProperty]
        private string nom;
        [ObservableProperty]
        private string password;
        public ConnexionVueModel()
        {
            nom = string.Empty;
            password = string.Empty;
        }
        [RelayCommand]
        private async Task Valider(string nom,string password)
        {
            Dictionary<string, object> parametre = new Dictionary<string, object>();
            parametre.Add("user", nom);
            parametre.Add("pass", password);
            await Shell.Current.GoToAsync("FaussePageaccueil", parametre);
        }
    }
}
