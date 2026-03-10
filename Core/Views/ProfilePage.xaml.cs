using MarketAnalyzer.Core.ML;
using MarketAnalyzer.Core.Models;
using MarketAnalyzer.Core.Services;
using MarketAnalyzer.Core.ViewsModels;
using System.ComponentModel;

namespace MarketAnalyzer.Core.Views;

public partial class ProfilePage : ContentPage
{
    public ProfilePage(SettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}