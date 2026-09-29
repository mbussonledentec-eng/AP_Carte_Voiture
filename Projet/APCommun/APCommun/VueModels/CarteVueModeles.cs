using APCommun.Models;
using APCommun.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace APCommun.VueModels
{
    public partial class CarteVueModeles : ObservableObject
    {
        #region Instances
        private ServiceApi serviceApi = ServiceApi.Instance;

        [ObservableProperty]
        private ObservableCollection<CartePossedee> cartesPossedees
            = new ObservableCollection<CartePossedee>();

        [ObservableProperty]
        private CartePossedee? carteSelectionnee;

        [ObservableProperty]
        private string message = "";

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(EstDisponible))]
        private bool estOccupe;

        #endregion

        #region Proprietes

        public bool EstDisponible => !EstOccupe;

        #endregion
        
    }
}
