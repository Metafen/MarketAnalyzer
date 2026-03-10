using MarketAnalyzer.Core.ViewsModels;

namespace MarketAnalyzer.Core.Views;

public partial class AnalysisPage : ContentPage
{
    public AnalysisPage(AnalysisViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await Task.Delay(200);
        if (BindingContext is AnalysisViewModel vm)
        {
            await vm.RunAnalysisCommand.ExecuteAsync(vm.CurrentSymbol);
        }
    }
}