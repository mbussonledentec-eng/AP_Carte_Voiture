using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace APCommun.Models
{
    public class Garage
    {
        #region Attributs

        private ObservableCollection<CartePossedee> cartesPossedees = new ObservableCollection<CartePossedee>();

        #endregion

        #region Constructeurs

        #endregion

        #region Getter/Setter

        [JsonProperty("positions")]
        public ObservableCollection<CartePossedee> CartesPossedees
        {
            get { return cartesPossedees; }
            set { cartesPossedees = value; }
        }

        #endregion

        #region Methodes

        #endregion
    }
}
