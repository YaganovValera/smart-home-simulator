using System.Windows;
using System.Windows.Input;
using SmartHomeSimulator.App.Views;

namespace SmartHomeSimulator.App;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        PreviewMouseDown += OnPreviewMouseDown;
        Closing += (_, _) => DelayedSliderBinding.CommitPendingValues(this);
    }

    private void OnPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        DelayedSliderBinding.CommitPendingValues(this);
    }
}
