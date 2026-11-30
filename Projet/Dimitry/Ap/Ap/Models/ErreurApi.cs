using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Text;

namespace APCommun.Models
{
    public class ErreurApi
    {
        #region Attributs

        private string message = "La demande a échoué.";

        #endregion

        #region Constructeurs

        #endregion

        #region Getter/Setter

        [JsonProperty("message")]
        public string Message
        {
            get { return message; }
            set { message = value; }
        }

        #endregion

        #region Methodes

        #endregion
    }
}
