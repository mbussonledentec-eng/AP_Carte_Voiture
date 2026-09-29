using Newtonsoft.Json;
namespace AP.Model;

public class Connexion
{
	private string id = "";
    private string nom= "";
	private string password = "";
    public Connexion()
	{
	}

    public Connexion(string nom, string password)
    {
        this.nom = nom;
        this.password = password;
    }
    [JsonProperty("id")]
    public string Id { get => id; set => id = value; }
    [JsonProperty("username")]
    public string Nom { get => nom; set => nom = value; }
    [JsonProperty("password")]
    public string Password { get => password; set => password = value; }
}