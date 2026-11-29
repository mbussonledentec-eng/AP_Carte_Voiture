namespace APCommun.Vue.Controles;

/// <summary>Extension XAML de texte centralisé : <c>{loc:T Catalog.Search}</c> lit Strings (ENF009, aucun texte en dur dans les écrans).</summary>
[ContentProperty(nameof(Key))]
public sealed class TExtension : IMarkupExtension<string>
{
    public string Key { get; set; } = "";
    public string ProvideValue(IServiceProvider serviceProvider) => Strings.Get(Key);
    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}
