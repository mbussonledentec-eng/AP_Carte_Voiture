using System.Windows.Input;

namespace APCommun.Vue.Controles;

public partial class StateOverlay : ContentView
{
    public static readonly BindableProperty EmptyTextProperty = BindableProperty.Create(nameof(EmptyText), typeof(string), typeof(StateOverlay), "");
    public static readonly BindableProperty EmptyActionTextProperty = BindableProperty.Create(nameof(EmptyActionText), typeof(string), typeof(StateOverlay), "");
    public static readonly BindableProperty EmptyActionCommandProperty = BindableProperty.Create(nameof(EmptyActionCommand), typeof(ICommand), typeof(StateOverlay));

    public StateOverlay() { InitializeComponent(); }

    public string EmptyText { get => (string)GetValue(EmptyTextProperty); set => SetValue(EmptyTextProperty, value); }
    public string EmptyActionText { get => (string)GetValue(EmptyActionTextProperty); set => SetValue(EmptyActionTextProperty, value); }
    public ICommand? EmptyActionCommand { get => (ICommand?)GetValue(EmptyActionCommandProperty); set => SetValue(EmptyActionCommandProperty, value); }
}
