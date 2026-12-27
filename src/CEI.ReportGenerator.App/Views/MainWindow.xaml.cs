using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CEI.ReportGenerator.Core;
using CEI.ReportGenerator.Core.Models;
using CEI.ReportGenerator.Core.Services;
using Microsoft.Win32;

namespace CEI.ReportGenerator.App.Views;

public partial class MainWindow : Window
{
    private List<RecentProjectEntry> _recentProjects = new();
    private List<OverviewReportItem> _recentReports = new();
    private bool _startupReopenAttempted;

    public MainWindow()
    {
        InitializeComponent();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        RefreshRecentProjects();
        TryReopenLastProjectOnStartup();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.N)
        {
            CreateNewProject();
            e.Handled = true;
            return;
        }

        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.O)
        {
            OpenProject();
            e.Handled = true;
            return;
        }

        if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.OemComma)
        {
            OpenApplicationSettings();
            e.Handled = true;
        }
    }

    private void RefreshRecentProjects()
    {
        _recentProjects = RecentProjectStore.Load(App.CurrentApp.Settings.RecentProjectLimit);
        RecentList.ItemsSource = _recentProjects;
        RefreshOverviewWidgets();
        BuildRecentProjectsMenu();
        UpdateRecentSelectionState();
    }

    private void BuildRecentProjectsMenu()
    {
        RecentProjectsMenuItem.Items.Clear();

        if (_recentProjects.Count == 0)
        {
            RecentProjectsMenuItem.Items.Add(new MenuItem
            {
                Header = "(No Recent Projects)",
                IsEnabled = false
            });
            return;
        }

        foreach (var entry in _recentProjects)
        {
            var item = new MenuItem
            {
                Header = entry.Name,
                Tag = entry
            };
            item.Click += RecentProjectMenuItem_Click;
            RecentProjectsMenuItem.Items.Add(item);
        }
    }

    private void UpdateRecentSelectionState()
    {
        var hasSelection = RecentList.SelectedItem is RecentProjectEntry;
        OpenSelectedButton.IsEnabled = hasSelection;
        RemoveSelectedButton.IsEnabled = hasSelection;
    }

    private void RefreshOverviewWidgets()
    {
        ActiveProjectsList.ItemsSource = _recentProjects;
        NoActiveProjectsText.Visibility = _recentProjects.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        ActiveProjectsList.Visibility = _recentProjects.Count == 0 ? Visibility.Collapsed : Visibility.Visible;

        _recentReports = _recentProjects
            .SelectMany(entry => LoadOverviewReports(entry))
            .OrderByDescending(item => item.Date)
            .ThenByDescending(item => item.ReportNumber)
            .Take(5)
            .ToList();
        RecentReportsList.ItemsSource = _recentReports;
        NoRecentReportsText.Visibility = _recentReports.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        RecentReportsList.Visibility = _recentReports.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private static IEnumerable<OverviewReportItem> LoadOverviewReports(RecentProjectEntry entry)
    {
        var project = ProjectStore.Load(entry.FolderPath);
        if (project is null)
        {
            return Array.Empty<OverviewReportItem>();
        }

        var reports = ReportStore.LoadAllReports(project).Reports;
        return reports.Select(report => new OverviewReportItem(
            project.Name,
            project.FolderPath,
            report.Number,
            report.Date,
            $"Report {ProjectLayout.FormatReportNumber(report.Number)} · {report.Date:MMMM d, yyyy} · {(report.Status == ReportStatus.Final ? "Final" : "Draft")}"));
    }

    private void RecentList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateRecentSelectionState();
    }

    private void RecentList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        OpenSelectedRecentProject();
    }

    private void ActiveProjectsList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ActiveProjectsList.SelectedItem is RecentProjectEntry entry)
        {
            OpenProjectFolder(entry.FolderPath);
        }
    }

    private void RecentReportsList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (RecentReportsList.SelectedItem is OverviewReportItem item)
        {
            var project = ProjectStore.Load(item.ProjectFolderPath);
            if (project is null)
            {
                return;
            }

            var report = ReportStore.LoadReport(project, item.ReportNumber);
            if (report is null)
            {
                return;
            }

            var window = new ReportEditorWindow(project, report, isNew: false)
            {
                Owner = this
            };
            window.ShowDialog();
            RefreshOverviewWidgets();
        }
    }

    private void OpenSelectedButton_Click(object sender, RoutedEventArgs e)
    {
        OpenSelectedRecentProject();
    }

    private void RemoveSelectedButton_Click(object sender, RoutedEventArgs e)
    {
        if (RecentList.SelectedItem is RecentProjectEntry entry)
        {
            RemoveRecentProject(entry);
        }
    }

    private void RemoveRecentItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: RecentProjectEntry entry })
        {
            RemoveRecentProject(entry);
        }
    }

    private void NewProjectButton_Click(object sender, RoutedEventArgs e)
    {
        CreateNewProject();
    }

    private void OpenProjectButton_Click(object sender, RoutedEventArgs e)
    {
        OpenProject();
    }

    private void NewProjectMenuItem_Click(object sender, RoutedEventArgs e)
    {
        CreateNewProject();
    }

    private void OpenProjectMenuItem_Click(object sender, RoutedEventArgs e)
    {
        OpenProject();
    }

    private void ApplicationSettingsMenuItem_Click(object sender, RoutedEventArgs e)
    {
        OpenApplicationSettings();
    }

    private void RecentProjectMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: RecentProjectEntry entry })
        {
            OpenProjectFolder(entry.FolderPath);
        }
    }

    private void ExitMenuItem_Click(object sender, RoutedEventArgs e)
    {
        Application.Current.Shutdown();
    }

    private void AboutMenuItem_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(
            this,
            AppInfo.GetAboutText(),
            "About",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void CreateNewProject()
    {
        var setup = new ProjectSetupWindow
        {
            Owner = this
        };

        if (setup.ShowDialog() == true && setup.CreatedProject is not null)
        {
            OpenProject(setup.CreatedProject);
        }
    }

    private void OpenProject()
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Select the project folder (contains project.json)"
        };
        if (dialog.ShowDialog(this) == true)
        {
            OpenProjectFolder(dialog.FolderName);
        }
    }

    private void OpenSelectedRecentProject()
    {
        if (RecentList.SelectedItem is RecentProjectEntry entry)
        {
            OpenProjectFolder(entry.FolderPath);
        }
    }

    private void RemoveRecentProject(RecentProjectEntry entry)
    {
        RecentProjectStore.Remove(entry.FolderPath);
        RefreshRecentProjects();
    }

    private void OpenProjectFolder(string folderPath)
    {
        var project = ProjectStore.Load(folderPath);
        if (project is null)
        {
            MessageBox.Show(
                this,
                "No project.json was found in the selected folder.",
                "Open Project",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            RefreshRecentProjects();
            return;
        }

        OpenProject(project);
    }

    private void OpenProject(Project project)
    {
        var app = App.CurrentApp;
        RecentProjectStore.Record(project.Name, project.FolderPath, app.Settings.RecentProjectLimit);
        app.Settings.LastOpenedProjectPath = project.FolderPath;
        app.SettingsStore.Save(app.Settings);

        var window = new ProjectWindow(project)
        {
            Owner = this
        };
        window.ShowDialog();
        RefreshRecentProjects();
    }

    private void OpenApplicationSettings()
    {
        var app = App.CurrentApp;
        var window = new ApplicationSettingsWindow(app.Settings)
        {
            Owner = this
        };
        if (window.ShowDialog() == true && window.SavedSettings is not null)
        {
            app.ApplySettings(window.SavedSettings);
            RefreshRecentProjects();
        }
    }

    private void TryReopenLastProjectOnStartup()
    {
        if (_startupReopenAttempted)
        {
            return;
        }

        _startupReopenAttempted = true;
        var app = App.CurrentApp;
        var projectPath = ApplicationSettingsBehavior.GetStartupReopenProjectPath(app.Settings, app.SettingsStore);
        if (string.IsNullOrWhiteSpace(projectPath))
        {
            return;
        }

        var project = ProjectStore.Load(projectPath);
        if (project is not null)
        {
            OpenProject(project);
        }
    }

    private sealed record OverviewReportItem(
        string ProjectName,
        string ProjectFolderPath,
        int ReportNumber,
        DateTime Date,
        string Summary);
}
