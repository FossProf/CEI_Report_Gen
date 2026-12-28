using System.Windows;
using System.Windows.Controls;

namespace CEI.ReportGenerator.App.Views.Workbench.Frames;

public partial class QuickActionsFrame : UserControl
{
    public QuickActionsFrame()
    {
        InitializeComponent();
    }

    public event EventHandler? NewProjectRequested;
    public event EventHandler? OpenProjectRequested;
    public event EventHandler? SettingsRequested;

    private void NewProjectButton_Click(object sender, RoutedEventArgs e) => NewProjectRequested?.Invoke(this, EventArgs.Empty);
    private void OpenProjectButton_Click(object sender, RoutedEventArgs e) => OpenProjectRequested?.Invoke(this, EventArgs.Empty);
    private void ApplicationSettingsButton_Click(object sender, RoutedEventArgs e) => SettingsRequested?.Invoke(this, EventArgs.Empty);
}
