namespace APCommun.Services
{
    /// <summary>Navigation abstraite : les ViewModels ne dépendent plus de Shell.Current (testabilité).</summary>
    public interface INavigationService
    {
        Task AllerAsync(string route);
        Task AllerAsync(string route, IDictionary<string, object> parametres);
        Task RetourAsync();
    }

    public sealed class NavigationShell : INavigationService
    {
        public Task AllerAsync(string route) => Shell.Current.GoToAsync(route);

        public Task AllerAsync(string route, IDictionary<string, object> parametres) =>
            Shell.Current.GoToAsync(route, new ShellNavigationQueryParameters(parametres));

        public Task RetourAsync() => Shell.Current.GoToAsync("..");
    }
}
