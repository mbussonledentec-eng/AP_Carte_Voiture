using System;
using System.Collections.Generic;
using System.Text;

namespace APCommun.Services
{
    public class ServiceApi
    {
        #region Attributs

        private static ServiceApi instance = new ServiceApi();
        private HttpClient client;

        #endregion
        private ServiceApi()
        {
            client = new HttpClient();
            client.BaseAddress = new Uri(
                "https://api-cartes-g4.fldsio.com/");
            client.Timeout = TimeSpan.FromSeconds(15);
        }
        public static ServiceApi Instance
        {
            get { return instance; }
        }

    }
}
