using RestLock.UI.ViewModels;
using System.Windows;
using Wpf.Ui.Controls;

namespace RestLock.UI.Views;

public partial class OnboardingWindow : FluentWindow
{
    public OnboardingWindow(OnboardingViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
