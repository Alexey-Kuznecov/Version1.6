using System.Windows;
using System.Windows.Input;
using UnityCommander.Diagnostics.Workbench.ViewModels;

namespace UnityCommander.Diagnostics.Workbench;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void SessionOverlay_MouseLeftButtonDown(
        object sender,
        MouseButtonEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.IsSessionPanelOpen = false;
        }
    }
}
