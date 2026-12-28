using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CEI.ReportGenerator.Core;
using CEI.ReportGenerator.Core.Models;
using CEI.ReportGenerator.Core.Services;
using CEI.ReportGenerator.App.Views.Workbench.Frames;
using CEI.ReportGenerator.App.Views.Workbench.Models;
using Microsoft.Win32;

namespace CEI.ReportGenerator.App.Views;

public partial class MainWindow : Window
{
    private readonly RecentProjectsFrame _recentProjectsFrame = new();
    private readonly RecentReportsFrame _recentReportsFrame = new();
    private readonly QuickActionsFrame _quickActionsFrame = new();
    private List<RecentProjectEntry> _recentProjects = new();
    private List<OverviewReportItem> _recentReports = new();
    private bool _startupReopenAttempted;

    public MainWindow()
    {
        InitializeComponent();
        ConfigureOverviewWorkbench();
    }

    private void ConfigureOverviewWorkbench()
    {
        _recentProjectsFrame.ProjectOpenRequested += (_, entry) => OpenProjectFolder(entry.FolderPath);
        _recentProjectsFrame.ProjectRemoveRequested += (_, entry) => RemoveRecentProject(entry);
        _recentReportsFrame.ReportOpenRequested += (_, item) => OpenReport(item);
        _quickActionsFrame.NewProjectRequested += (_, _) => CreateNewProject();
        _quickActionsFrame.OpenProjectRequested += (_, _) => OpenProject();
        _quickActionsFrame.SettingsRequested += (_, _) => OpenApplicationSettings();

        var definitions = new[]
        {
            new FrameDefinition("overview.recentProjects", "Recent Projects", 6, 1, new FramePlacement("overview.recentProjects", 0, 0, 6, 1)),
            new FrameDefinition("overview.recentReports", "Recent Reports", 6, 1, new FramePlacement("overview.recentReports", 6, 0, 6, 1)),
            new FrameDefinition("overview.quickActions", "Quick Actions", 12, 1, new FramePlacement("overview.quickActions", 0, 1, 12, 1))
        };
        var workspace = new WorkspaceDefinition(
            "overview",
            definitions,
            definitions.Select(frame => frame.DefaultPlacement).ToArray());
        OverviewWorkbench.ApplyLayout(workspace, new Dictionary<string, UIElement>
        {
            ["overview.recentProjects"] = _recentProjectsFrame,
            ["overview.recentReports"] = _recentReportsFrame,
            ["overview.quickActions"] = _quickActionsFrame
        });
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
        _recentProjectsFrame.SetItems(_recentProjects);
        RefreshOverviewWidgets();
        BuildRecentProjectsMenu();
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

    private void RefreshOverviewWidgets()
    {
        _recentReports = _recentProjects
            .SelectMany(entry => LoadOverviewReports(entry))
            .OrderByDescending(item => item.Date)
            .ThenByDescending(item => item.ReportNumber)
            .Take(5)
            .ToList();
        _recentReportsFrame.SetItems(_recentReports);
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

    private void OpenReport(OverviewReportItem item)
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

        var window = new ReportEditorWindow(project, report, isNew: false) { Owner = this };
        window.ShowDialog();
        RefreshOverviewWidgets();
    }

    private void RemoveRecentItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: RecentProjectEntry entry })
        {
            RemoveRecentProject(entry);
        }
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

}
