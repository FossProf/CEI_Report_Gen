using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Forms = System.Windows.Forms;
using WpfApplication = System.Windows.Application;
using WpfMessageBox = System.Windows.MessageBox;
using WpfMessageBoxButton = System.Windows.MessageBoxButton;
using WpfMessageBoxImage = System.Windows.MessageBoxImage;
using WpfOrientation = System.Windows.Controls.Orientation;
using WpfHorizontalAlignment = System.Windows.HorizontalAlignment;
using WpfLabel = System.Windows.Controls.Label;
using TextBox = System.Windows.Controls.TextBox;
using CheckBox = System.Windows.Controls.CheckBox;
using Button = System.Windows.Controls.Button;
using ProgressBar = System.Windows.Controls.ProgressBar;

namespace SPINgen.ReportPhotoFixer;

internal static class GuiApplication
{
    public static int Run()
    {
        var application = new WpfApplication();
        application.Run(new MainWindow());
        return 0;
    }
}

public sealed class MainWindow : Window
{
    public TextBox SourcePathBox { get; } = new();
    public TextBox DestinationPathBox { get; } = new();
    public CheckBox RecursiveCheckBox { get; } = new() { Content = "Include subdirectories" };
    public Button ScanButton { get; } = new() { Content = "Scan", MinWidth = 96, Margin = new Thickness(4, 0, 4, 0) };
    public Button RunButton { get; } = new() { Content = "Run", MinWidth = 96, Margin = new Thickness(4, 0, 4, 0) };
    public ProgressBar ProgressIndicator { get; } = new() { Height = 16, IsIndeterminate = false };
    public TextBlock StatusText { get; } = new() { Text = "Ready.", Margin = new Thickness(0, 8, 0, 0) };

    private bool _busy;

    public MainWindow()
    {
        Title = "SPINgen Historical Report Photo Fixer";
        Width = 720;
        Height = 300;
        MinWidth = 560;
        MinHeight = 250;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Content = BuildContent();
        ScanButton.Click += async (_, _) => await ExecuteAsync(scanOnly: true);
        RunButton.Click += async (_, _) => await ExecuteAsync(scanOnly: false);
        Closing += (_, eventArgs) =>
        {
            if (_busy)
            {
                eventArgs.Cancel = true;
                WpfMessageBox.Show(this, "Processing is still in progress. Wait for the results before closing.", "Processing", WpfMessageBoxButton.OK, WpfMessageBoxImage.Information);
            }
        };
    }

    private UIElement BuildContent()
    {
        var root = new Grid { Margin = new Thickness(18) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var title = new TextBlock
        {
            Text = "Convert legacy SPINgen Word reports to the accepted LM1.1 photograph layout.",
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 16)
        };
        root.Children.Add(title);

        AddPathRow(root, 1, "Source", SourcePathBox, "Select the report file or directory to scan.", BrowseSource);
        AddPathRow(root, 2, "Destination", DestinationPathBox, "Converted copies are written here; source files are never changed.", BrowseDestination);

        Grid.SetRow(RecursiveCheckBox, 3);
        RecursiveCheckBox.Margin = new Thickness(82, 8, 0, 8);
        root.Children.Add(RecursiveCheckBox);

        var buttons = new StackPanel { Orientation = WpfOrientation.Horizontal, HorizontalAlignment = WpfHorizontalAlignment.Left };
        buttons.Children.Add(ScanButton);
        buttons.Children.Add(RunButton);
        Grid.SetRow(buttons, 4);
        root.Children.Add(buttons);

        var statusPanel = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
        statusPanel.Children.Add(ProgressIndicator);
        statusPanel.Children.Add(StatusText);
        Grid.SetRow(statusPanel, 5);
        root.Children.Add(statusPanel);
        return root;
    }

    private void AddPathRow(Grid root, int row, string label, TextBox box, string tooltip, Action browse)
    {
        var grid = new Grid { Margin = new Thickness(0, 3, 0, 3) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(78) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var labelControl = new WpfLabel { Content = label, VerticalContentAlignment = VerticalAlignment.Center };
        Grid.SetColumn(labelControl, 0);
        grid.Children.Add(labelControl);
        box.MinHeight = 26;
        box.ToolTip = tooltip;
        Grid.SetColumn(box, 1);
        grid.Children.Add(box);
        var browseButton = new Button { Content = "Browse…", MinWidth = 86, Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(8, 2, 8, 2) };
        browseButton.Click += (_, _) => browse();
        Grid.SetColumn(browseButton, 2);
        grid.Children.Add(browseButton);
        Grid.SetRow(grid, row);
        root.Children.Add(grid);
    }

    private void BrowseSource()
    {
        if (_busy) return;
        using var dialog = new Forms.FolderBrowserDialog { Description = "Choose a source directory (or type an individual .docx path)." };
        if (Directory.Exists(SourcePathBox.Text)) dialog.SelectedPath = SourcePathBox.Text;
        if (dialog.ShowDialog() == Forms.DialogResult.OK) SourcePathBox.Text = dialog.SelectedPath;
    }

    private void BrowseDestination()
    {
        if (_busy) return;
        using var dialog = new Forms.FolderBrowserDialog { Description = "Choose a separate destination directory for converted copies." };
        if (Directory.Exists(DestinationPathBox.Text)) dialog.SelectedPath = DestinationPathBox.Text;
        if (dialog.ShowDialog() == Forms.DialogResult.OK) DestinationPathBox.Text = dialog.SelectedPath;
    }

    private async Task ExecuteAsync(bool scanOnly)
    {
        if (_busy) return;
        if (!TryValidatePaths(scanOnly, out var source, out var destination, out var error))
        {
            WpfMessageBox.Show(this, error, "Check the paths", WpfMessageBoxButton.OK, WpfMessageBoxImage.Warning);
            return;
        }

        SetBusy(true, scanOnly ? "Scanning reports…" : "Converting reports…");
        try
        {
            var recursive = RecursiveCheckBox.IsChecked == true;
            ProcessingSummary summary;
            if (scanOnly)
            {
                summary = await Task.Run(() => FixerEngine.Scan(source, recursive, path => SetStatusFromWorker("Assessing " + Path.GetFileName(path))));
                summary.LogPath = FixerEngine.WriteCsv(summary, Path.Combine(Path.GetTempPath(), "SPINgen.ReportPhotoFixer"));
            }
            else
            {
                summary = await Task.Run(() => FixerEngine.Convert(source, destination!, recursive, path => SetStatusFromWorker("Converting " + Path.GetFileName(path))));
            }

            SetStatus("Finished.");
            var results = new ResultsWindow(summary, scanOnly ? null : destination) { Owner = this };
            results.ShowDialog();
        }
        catch (Exception exception)
        {
            WpfMessageBox.Show(this, exception.Message, "Processing error", WpfMessageBoxButton.OK, WpfMessageBoxImage.Error);
            SetStatus("Ready.");
        }
        finally
        {
            SetBusy(false, "Ready.");
        }
    }

    private bool TryValidatePaths(bool scanOnly, out string source, out string? destination, out string error)
    {
        source = SourcePathBox.Text.Trim();
        destination = scanOnly ? null : DestinationPathBox.Text.Trim();
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(source) || (!File.Exists(source) && !Directory.Exists(source)))
        {
            error = "Choose an existing source directory or enter an existing .docx file path.";
            return false;
        }
        source = Path.GetFullPath(source);
        if (File.Exists(source) && !Path.GetExtension(source).Equals(".docx", StringComparison.OrdinalIgnoreCase))
        {
            error = "The source file must be a .docx document.";
            return false;
        }
        if (scanOnly) return true;
        if (string.IsNullOrWhiteSpace(destination))
        {
            error = "Choose a separate destination directory.";
            return false;
        }
        destination = Path.GetFullPath(destination);
        var sourceDirectory = File.Exists(source) ? Path.GetDirectoryName(source)! : source;
        if (string.Equals(sourceDirectory.TrimEnd('\\'), destination.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
        {
            error = "Source and destination directories must be different.";
            return false;
        }
        if (RecursiveCheckBox.IsChecked == true && Directory.Exists(source) && destination.StartsWith(source.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase))
        {
            error = "For recursive processing, the destination cannot be inside the source directory.";
            return false;
        }
        return true;
    }

    private void SetBusy(bool busy, string status)
    {
        _busy = busy;
        ScanButton.IsEnabled = !busy;
        RunButton.IsEnabled = !busy;
        ProgressIndicator.IsIndeterminate = busy;
        SetStatus(status);
    }

    private void SetStatus(string status) => StatusText.Text = status;

    private void SetStatusFromWorker(string status)
    {
        if (Dispatcher.CheckAccess()) SetStatus(status);
        else Dispatcher.BeginInvoke(() => SetStatus(status));
    }
}

public sealed class ResultsWindow : Window
{
    public ResultsWindow(ProcessingSummary summary, string? outputDirectory)
    {
        Title = "Photo conversion results";
        Width = 420;
        Height = 330;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var root = new Grid { Margin = new Thickness(18) };
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var details = new StackPanel();
        details.Children.Add(new TextBlock { Text = "Processing complete", FontSize = 16, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 12) });
        details.Children.Add(new TextBlock { Text = $"Documents discovered: {summary.Discovered}" });
        details.Children.Add(new TextBlock { Text = $"Documents converted: {summary.Converted}" });
        details.Children.Add(new TextBlock { Text = $"Compliant total: {summary.Compliant}" });
        details.Children.Add(new TextBlock { Text = $"Heading removed only: {summary.HeadingRemovedOnly}" });
        details.Children.Add(new TextBlock { Text = $"Already compliant: {summary.AlreadyCompliant}" });
        details.Children.Add(new TextBlock { Text = $"Compliant — no photos: {summary.CompliantNoPhotos}" });
        details.Children.Add(new TextBlock { Text = $"Skipped: {summary.Skipped}" });
        details.Children.Add(new TextBlock { Text = $"Failed: {summary.Failed}" });
        Grid.SetRow(details, 0);
        root.Children.Add(details);
        var buttons = new StackPanel { Orientation = WpfOrientation.Horizontal, HorizontalAlignment = WpfHorizontalAlignment.Right };
        var viewLog = new Button { Content = "View Log", MinWidth = 82, Margin = new Thickness(4) };
        viewLog.IsEnabled = !string.IsNullOrWhiteSpace(summary.LogPath) && File.Exists(summary.LogPath);
        viewLog.Click += (_, _) => OpenPath(summary.LogPath!);
        var openOutput = new Button { Content = "Open Output Folder", MinWidth = 120, Margin = new Thickness(4) };
        openOutput.IsEnabled = !string.IsNullOrWhiteSpace(outputDirectory) && Directory.Exists(outputDirectory);
        openOutput.Click += (_, _) => OpenPath(outputDirectory!);
        var close = new Button { Content = "Close", MinWidth = 70, Margin = new Thickness(4) };
        close.Click += (_, _) => Close();
        buttons.Children.Add(viewLog);
        buttons.Children.Add(openOutput);
        buttons.Children.Add(close);
        Grid.SetRow(buttons, 1);
        root.Children.Add(buttons);
        Content = root;
    }

    private static void OpenPath(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception exception)
        {
            WpfMessageBox.Show("Could not open the requested path: " + exception.Message, "Open failed", WpfMessageBoxButton.OK, WpfMessageBoxImage.Warning);
        }
    }
}
