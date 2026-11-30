using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;

namespace APManoa.Model;
public class DemandeRegistre
{
    #region Attribut
    private string username = "";
    private string displayName = "";
    private string password = "";
    #endregion
    #region Constructeurs
    #endregion
    #region Get/Set
    [JsonProperty("username")]
    public string Username
    {
        get { return username; }
        set { username = value; }
    }

    [JsonProperty("displayName")]
    public string DisplayName
    {
        get { return displayName; }
        set { displayName = value; }
    }

    [JsonProperty("password")]
    public string Password
    {
        get { return password; }
        set { password = value; }
    }
    #endregion
    #region Methodes
    #endregion

}

