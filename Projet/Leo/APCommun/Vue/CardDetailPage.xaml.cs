using System.ComponentModel;
using APCommun.Vue.Controles;

namespace APCommun.Vue;

public partial class CardDetailPage : ScreenPage
{
    private readonly PriceChartDrawable _drawable = new();
    private readonly CardDetailViewModel _viewModel;

    public CardDetailPage(CardDetailViewModel viewModel) : base(viewModel)
    {
        _viewModel = viewModel;
        InitializeComponent();
        Chart.Drawable = _drawable;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(CardDetailViewModel.HistoryPoints)) return;
        _drawable.Points = _viewModel.HistoryPoints;
        Chart.Invalidate();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _drawable.Points = _viewModel.HistoryPoints;
        Chart.Invalidate();
    }
}
