using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading;
using CEI.ReportGenerator.App.Services;
using CEI.ReportGenerator.Core;
using CEI.ReportGenerator.Core.Models;
using CEI.ReportGenerator.Core.Services;
using CEI.ReportGenerator.App.Views.Workbench.Frames;
using CEI.ReportGenerator.App.Views.Workbench.Models;
using CEI.ReportGenerator.App.Views.Workbench;
using Microsoft.Win32;

namespace CEI.ReportGenerator.App.Views;

public partial class MainWindow : Window
{
    private readonly RecentProjectsFrame _recentProjectsFrame = new();
    private readonly RecentReportsFrame _recentReportsFrame = new();
    private readonly QuickActionsFrame _quickActionsFrame = new();
    private readonly OverviewRefreshCoordinator _overviewRefreshCoordinator = new();
    private readonly WorkspaceNavigator _workspaceNavigator = new(WorkspaceRegistry.CreateDefault());
    private readonly LayoutEditSession _overviewLayoutEditSession = new(OverviewWorkspaceDefinition.Create());
    private List<RecentProjectEntry> _recentProjects = new();
    private List<OverviewReportItem> _recentReports = new();
    private bool _startupReopenAttempted;
    private bool _isClosing;
    private string _keyboardLayoutFrameId = OverviewWorkspaceDefinition.RecentProjectsFrameId;
    private bool _layoutPointerActive;
    private FramePlacement? _layoutPointerCandidate;
    private FramePlacement? _resizeStart;
    private bool _resizeActive;
    private double _resizeDeltaX;
    private double _resizeDeltaY;
    private IReadOnlyList<FramePlacement>? _resizeStartCandidate;

    public MainWindow()
    {
        InitializeComponent();
        ConfigureOverviewWorkbench();
        ConfigureWorkspaceNavigation();
    }

    private void ConfigureOverviewWorkbench()
    {
        _recentProjectsFrame.ProjectOpenRequested += (_, entry) => OpenProjectFolder(entry.FolderPath);
        _recentProjectsFrame.ProjectRemoveRequested += (_, entry) => RemoveRecentProject(entry);
        _recentReportsFrame.ReportOpenRequested += (_, item) => OpenReport(item);
        _quickActionsFrame.NewProjectRequested += (_, _) => CreateNewProject();
        _quickActionsFrame.OpenProjectRequested += (_, _) => OpenProject();
        _quickActionsFrame.SettingsRequested += (_, _) => OpenApplicationSettings();

        var workspace = OverviewWorkspaceDefinition.Create();
        OverviewWorkbench.FrameDragDelta += OverviewWorkbench_FrameDragDelta;
        OverviewWorkbench.FrameDragStarted += OverviewWorkbench_FrameDragStarted;
        OverviewWorkbench.FrameDragCompleted += OverviewWorkbench_FrameDragCompleted;
        OverviewWorkbench.FrameDragCancelled += OverviewWorkbench_FrameDragCancelled;
        OverviewWorkbench.ResizeStarted += OverviewWorkbench_ResizeStarted;
        OverviewWorkbench.ResizeDelta += OverviewWorkbench_ResizeDelta;
        OverviewWorkbench.ResizeCompleted += OverviewWorkbench_ResizeCompleted;
        OverviewWorkbench.ResizeCancelled += OverviewWorkbench_ResizeCancelled;
        OverviewWorkbench.ApplyLayout(workspace, new Dictionary<string, UIElement>
        {
            [OverviewWorkspaceDefinition.RecentProjectsFrameId] = _recentProjectsFrame,
            [OverviewWorkspaceDefinition.RecentReportsFrameId] = _recentReportsFrame,
            [OverviewWorkspaceDefinition.QuickActionsFrameId] = _quickActionsFrame
        });
    }

    private void OverviewWorkbench_FrameDragDelta(object? sender, FrameDragDeltaEventArgs e)
    {
        if (!_layoutPointerActive || !_overviewLayoutEditSession.IsEditing) return;
        var frame = OverviewWorkbench.FrameInstances.GetValueOrDefault(e.FrameId);
        if (frame is null) return;
        var pointer = Mouse.GetPosition(OverviewWorkbench);
        if (!OverviewWorkbench.TryMapPointer(e.FrameId, pointer, out var column, out var row))
        {
            WorkspaceStatus.Text = "Layout edit: destination is outside the available grid.";
            return;
        }
        var current = _overviewLayoutEditSession.CandidatePlacements.Single(item => item.FrameId == e.FrameId);
        var candidate = current with { Column = column, Row = row };
        var validation = WorkbenchLayoutValidator.Validate(new CEI.ReportGenerator.App.Views.Workbench.Models.WorkspaceDefinition(OverviewWorkspaceDefinition.WorkspaceId,
            OverviewWorkspaceDefinition.Create().Frames, _overviewLayoutEditSession.CandidatePlacements.Select(item => item.FrameId == e.FrameId ? candidate : item).ToArray()));
        _layoutPointerCandidate = validation.IsValid ? candidate : null;
        OverviewWorkbench.ShowPlacementPreview(candidate, validation.IsValid, string.Join(" ", validation.Errors));
        WorkspaceStatus.Text = validation.IsValid
            ? $"Layout preview: {e.FrameId} at column {column}, row {row}. Release to apply."
            : $"Layout preview rejected: {string.Join(" ", validation.Errors)}";
    }

    private void OverviewWorkbench_FrameDragStarted(object? sender, FrameDragLifecycleEventArgs e)
    {
        if (!_overviewLayoutEditSession.IsEditing) return;
        _layoutPointerActive = true;
        _layoutPointerCandidate = null;
        OverviewWorkbench.ClearPlacementPreview();
        _keyboardLayoutFrameId = e.FrameId;
        OverviewWorkbench.BeginPointerDrag(e.FrameId);
        LayoutFrameSelector.SelectedValue = e.FrameId;
    }

    private void OverviewWorkbench_FrameDragCompleted(object? sender, FrameDragLifecycleEventArgs e)
    {
        if (!_layoutPointerActive) return;
        _layoutPointerActive = false;
        var pointer = Mouse.GetPosition(OverviewWorkbench);
        var finalValid = OverviewWorkbench.TryMapPointer(e.FrameId, pointer, out var finalColumn, out var finalRow);
        var priorCandidate = _overviewLayoutEditSession.CandidatePlacements.ToArray();
        var proposed = finalValid ? _overviewLayoutEditSession.CandidatePlacements.Single(item => item.FrameId == e.FrameId) with { Column = finalColumn, Row = finalRow } : null;
        if (proposed is not null && _overviewLayoutEditSession.TryMove(e.FrameId, proposed.Column, proposed.Row) && OverviewWorkbench.ApplyPlacements(_overviewLayoutEditSession.CandidatePlacements))
            WorkspaceStatus.Text = $"Layout edit: moved {e.FrameId}.";
        else
        {
            _overviewLayoutEditSession.RestoreCandidate(priorCandidate);
            WorkspaceStatus.Text = "Layout edit: drag cancelled or destination rejected.";
        }
        _layoutPointerCandidate = null;
    }

    private void OverviewWorkbench_FrameDragCancelled(object? sender, FrameDragLifecycleEventArgs e)
    {
        _layoutPointerActive = false;
        _layoutPointerCandidate = null;
        OverviewWorkbench.ClearPlacementPreview();
        WorkspaceStatus.Text = "Layout edit: drag cancelled; previous candidate preserved.";
    }

    private void OverviewWorkbench_ResizeStarted(object? sender, FrameDragLifecycleEventArgs e)
    {
        if (!_overviewLayoutEditSession.IsEditing) return;
        _resizeActive = true;
        _resizeDeltaX = _resizeDeltaY = 0;
        _resizeStart = _overviewLayoutEditSession.CandidatePlacements.SingleOrDefault(item => item.FrameId == e.FrameId);
        _resizeStartCandidate = _overviewLayoutEditSession.CandidatePlacements.ToArray();
        _keyboardLayoutFrameId = e.FrameId;
        LayoutFrameSelector.SelectedValue = e.FrameId;
    }

    private void OverviewWorkbench_ResizeDelta(object? sender, FrameResizeEventArgs e)
    {
        if (!_resizeActive || _resizeStart is null) return;
        _resizeDeltaX += e.HorizontalChange;
        _resizeDeltaY += e.VerticalChange;
        var columnWidth = OverviewWorkbench.ColumnWidth;
        var rowHeight = OverviewWorkbench.GetRowHeight(_resizeStart.Row);
        if (columnWidth <= 0 || rowHeight <= 0) return;
        var proposedColumns = _resizeStart.ColumnSpan + (int)Math.Round(_resizeDeltaX / columnWidth);
        var proposedRows = _resizeStart.RowSpan + (int)Math.Round(_resizeDeltaY / rowHeight);
        _overviewLayoutEditSession.RestoreCandidate(_resizeStartCandidate!);
        if (_overviewLayoutEditSession.TryResize(e.FrameId, proposedColumns, proposedRows))
        {
            OverviewWorkbench.ShowPlacementPreview(_overviewLayoutEditSession.CandidatePlacements.Single(item => item.FrameId == e.FrameId), true);
            WorkspaceStatus.Text = $"Layout preview: resized {e.FrameId} to {proposedColumns}×{proposedRows}. Release to apply.";
        }
        else
        {
            OverviewWorkbench.ShowPlacementPreview(_resizeStart, false, _overviewLayoutEditSession.LastDiagnostic);
            WorkspaceStatus.Text = $"Resize rejected: {_overviewLayoutEditSession.LastDiagnostic}";
        }
    }

    private void OverviewWorkbench_ResizeCompleted(object? sender, FrameDragLifecycleEventArgs e)
    {
        if (!_resizeActive) return;
        _resizeActive = false;
        var startCandidate = _resizeStartCandidate ?? _overviewLayoutEditSession.CandidatePlacements.ToArray();
        _overviewLayoutEditSession.RestoreCandidate(startCandidate);
        var final = _resizeStart is null ? null : _resizeStart with
        {
            ColumnSpan = _resizeStart.ColumnSpan + (int)Math.Round(_resizeDeltaX / Math.Max(1, OverviewWorkbench.ColumnWidth)),
            RowSpan = _resizeStart.RowSpan + (int)Math.Round(_resizeDeltaY / Math.Max(1, OverviewWorkbench.GetRowHeight(_resizeStart.Row)))
        };
        if (final is not null && _overviewLayoutEditSession.TryResize(e.FrameId, final.ColumnSpan, final.RowSpan) && OverviewWorkbench.ApplyPlacements(_overviewLayoutEditSession.CandidatePlacements))
        {
            OverviewWorkbench.ClearPlacementPreview();
            WorkspaceStatus.Text = $"Layout edit: resized {e.FrameId}.";
        }
        else
        {
            _overviewLayoutEditSession.RestoreCandidate(startCandidate);
            OverviewWorkbench.ClearPlacementPreview();
            WorkspaceStatus.Text = $"Resize host update failed: {OverviewWorkbench.LastDiagnostic}";
        }
        _resizeStart = null;
        _resizeStartCandidate = null;
    }

    private void OverviewWorkbench_ResizeCancelled(object? sender, FrameDragLifecycleEventArgs e)
    {
        _resizeActive = false;
        if (_resizeStartCandidate is not null) _overviewLayoutEditSession.RestoreCandidate(_resizeStartCandidate);
        OverviewWorkbench.ClearPlacementPreview();
        _resizeStart = null;
        _resizeStartCandidate = null;
        WorkspaceStatus.Text = "Layout edit: resize cancelled; previous candidate preserved.";
    }

    private void ConfigureWorkspaceNavigation()
    {
        var definitions = _workspaceNavigator.Definitions.ToArray();
        if (WorkspaceTabs.Items.Count != definitions.Length)
        {
            throw new InvalidOperationException("Workspace registration does not match the shell navigation region.");
        }

        for (var index = 0; index < definitions.Length; index++)
        {
            if (WorkspaceTabs.Items[index] is not TabItem tab || !string.Equals(tab.Tag as string, definitions[index].Id, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Workspace tab identity does not match its registered workspace.");
            }

            tab.Header = definitions[index].DisplayName;
            if (definitions[index].IsReserved)
            {
                tab.Content = new ReservedWorkspaceView(definitions[index].DisplayName);
            }
        }

        WorkspaceTabs.SelectedIndex = 0;
        UpdateWorkspaceStatus();
    }

    private void WorkspaceTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.Source != WorkspaceTabs || WorkspaceTabs.SelectedItem is not TabItem tab || tab.Tag is not string workspaceId)
        {
            return;
        }

        if (_overviewLayoutEditSession.IsEditing && !string.Equals(workspaceId, "overview", StringComparison.Ordinal))
        {
            WorkspaceTabs.SelectedItem = OverviewTab;
            WorkspaceStatus.Text = "Finish Layout Edit mode with Apply or Cancel before switching workspaces.";
            return;
        }

        if (!_workspaceNavigator.Activate(workspaceId))
        {
            WorkspaceTabs.SelectedItem = OverviewTab;
            return;
        }

        UpdateWorkspaceStatus();
    }

    private void UpdateWorkspaceStatus()
        => WorkspaceStatus.Text = $"Workspace: {_workspaceNavigator.Definitions.First(definition => definition.Id == _workspaceNavigator.ActiveWorkspaceId).DisplayName}";

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        RefreshRecentProjects();
        TryReopenLastProjectOnStartup();
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _isClosing = true;
        _overviewRefreshCoordinator.Cancel();
        _overviewRefreshCoordinator.Dispose();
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
            return;
        }

        if (_overviewLayoutEditSession.IsEditing && Keyboard.Modifiers == ModifierKeys.Control &&
            e.Key is Key.Left or Key.Right or Key.Up or Key.Down)
        {
            var placement = _overviewLayoutEditSession.CandidatePlacements.Single(item => item.FrameId == _keyboardLayoutFrameId);
            var column = placement.Column + (e.Key == Key.Left ? -1 : e.Key == Key.Right ? 1 : 0);
            var row = placement.Row + (e.Key == Key.Up ? -1 : e.Key == Key.Down ? 1 : 0);
            if (_overviewLayoutEditSession.TryMove(_keyboardLayoutFrameId, column, row))
            {
                if (OverviewWorkbench.ApplyPlacements(_overviewLayoutEditSession.CandidatePlacements))
                    WorkspaceStatus.Text = $"Layout edit: moved {_keyboardLayoutFrameId} with Ctrl+Arrow.";
                else
                    WorkspaceStatus.Text = $"Layout edit host update failed: {OverviewWorkbench.LastDiagnostic}";
            }
            e.Handled = true;
        }

        if (_overviewLayoutEditSession.IsEditing && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) &&
            e.Key is Key.Left or Key.Right or Key.Up or Key.Down)
        {
            var placement = _overviewLayoutEditSession.CandidatePlacements.Single(item => item.FrameId == _keyboardLayoutFrameId);
            var columns = placement.ColumnSpan + (e.Key == Key.Left ? -1 : e.Key == Key.Right ? 1 : 0);
            var rows = placement.RowSpan + (e.Key == Key.Up ? -1 : e.Key == Key.Down ? 1 : 0);
            if (_overviewLayoutEditSession.TryResize(_keyboardLayoutFrameId, columns, rows) && OverviewWorkbench.ApplyPlacements(_overviewLayoutEditSession.CandidatePlacements))
                WorkspaceStatus.Text = $"Layout edit: resized {_keyboardLayoutFrameId} with Ctrl+Shift+Arrow.";
            else WorkspaceStatus.Text = $"Resize rejected: {_overviewLayoutEditSession.LastDiagnostic}";
            e.Handled = true;
        }
    }

    private void EditLayoutButton_Click(object sender, RoutedEventArgs e)
    {
        _overviewLayoutEditSession.Begin();
        OverviewWorkbench.SetLayoutEditSurface(true);
        LayoutFrameSelector.ItemsSource = OverviewWorkbench.FrameInstances.Values.Select(frame => new { frame.FrameId, Display = frame.FrameId switch
        {
            OverviewWorkspaceDefinition.RecentProjectsFrameId => "Recent Projects",
            OverviewWorkspaceDefinition.RecentReportsFrameId => "Recent Reports",
            OverviewWorkspaceDefinition.QuickActionsFrameId => "Quick Actions",
            _ => frame.FrameId
        }}).ToArray();
        LayoutFrameSelector.DisplayMemberPath = "Display";
        LayoutFrameSelector.SelectedValuePath = "FrameId";
        LayoutFrameSelector.SelectedValue = _keyboardLayoutFrameId;
        LayoutEditPanel.Visibility = Visibility.Visible;
        EditLayoutButton.Visibility = Visibility.Collapsed;
        WorkspaceStatus.Text = "Layout edit mode: use Apply, Cancel, Reset, or Ctrl+Arrow for Recent Projects.";
    }

    private void ApplyLayoutButton_Click(object sender, RoutedEventArgs e)
    {
        if (!OverviewWorkbench.ApplyPlacements(_overviewLayoutEditSession.CandidatePlacements))
        {
            WorkspaceStatus.Text = $"Layout could not be applied: {OverviewWorkbench.LastDiagnostic}";
            return;
        }
        _overviewLayoutEditSession.Apply();
        ExitLayoutEditMode("Layout applied for this session.");
    }

    private void CancelLayoutButton_Click(object sender, RoutedEventArgs e)
    {
        if (!OverviewWorkbench.ApplyPlacements(_overviewLayoutEditSession.AppliedPlacements))
        {
            WorkspaceStatus.Text = $"Layout could not be cancelled visually: {OverviewWorkbench.LastDiagnostic}";
            return;
        }
        _overviewLayoutEditSession.Cancel();
        ExitLayoutEditMode("Layout changes cancelled.");
    }

    private void ResetLayoutButton_Click(object sender, RoutedEventArgs e)
    {
        _overviewLayoutEditSession.Reset();
        if (!OverviewWorkbench.ApplyPlacements(_overviewLayoutEditSession.CandidatePlacements))
        {
            WorkspaceStatus.Text = $"Layout reset could not be previewed: {OverviewWorkbench.LastDiagnostic}";
            return;
        }
        WorkspaceStatus.Text = "Layout edit mode: default layout previewed; Apply or Cancel.";
    }

    private void ExitLayoutEditMode(string status)
    {
        LayoutEditPanel.Visibility = Visibility.Collapsed;
        EditLayoutButton.Visibility = Visibility.Visible;
        _layoutPointerActive = false;
        _layoutPointerCandidate = null;
        _resizeActive = false;
        _resizeStart = null;
        _resizeStartCandidate = null;
        OverviewWorkbench.ClearPlacementPreview();
        OverviewWorkbench.SetLayoutEditSurface(false);
        WorkspaceStatus.Text = status;
    }

    private void LayoutFrameSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LayoutFrameSelector.SelectedValue is string frameId)
            _keyboardLayoutFrameId = frameId;
    }

    private void RefreshRecentProjects()
    {
        try
        {
            _recentProjects = RecentProjectStore.Load(App.CurrentApp.Settings.RecentProjectLimit);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DirectoryNotFoundException or JsonException)
        {
            _recentProjects = new List<RecentProjectEntry>();
            Trace.WriteLine("Recent project preferences could not be read; continuing with an empty list.");
        }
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
        if (_isClosing) return;
        var entries = _recentProjects.ToArray();
        _recentReportsFrame.SetLoading();
        _overviewRefreshCoordinator.Enqueue((generation, cancellationToken) => RefreshOverviewWidgetsAsync(entries, generation, cancellationToken));
    }

    private async Task RefreshOverviewWidgetsAsync(IReadOnlyList<RecentProjectEntry> entries, long generation, CancellationToken cancellationToken)
    {
        try
        {
            var result = await Task.Run(() => LoadOverviewReports(entries, cancellationToken), cancellationToken);
            if (!_overviewRefreshCoordinator.IsCurrent(generation) || _isClosing) return;
            _recentReports = result.Items;
            _recentReportsFrame.SetResults(result.Items, result.HasPartialResults, result.IsUnavailable);
            if (!string.IsNullOrWhiteSpace(result.Diagnostic)) Trace.WriteLine($"Overview report refresh: {result.Diagnostic}");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            Trace.WriteLine("Overview report refresh cancelled or superseded.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DirectoryNotFoundException or JsonException)
        {
            if (_overviewRefreshCoordinator.IsCurrent(generation) && !_isClosing)
            {
                _recentReportsFrame.SetResults(Array.Empty<OverviewReportItem>(), false, true);
                Trace.WriteLine("Overview report refresh failed: storage was unavailable.");
            }
        }
        catch (Exception)
        {
            if (_overviewRefreshCoordinator.IsCurrent(generation) && !_isClosing)
            {
                _recentReportsFrame.SetResults(Array.Empty<OverviewReportItem>(), false, true);
            }

            Trace.WriteLine("Overview report refresh failed unexpectedly.");
        }
    }

    private static OverviewRefreshResult LoadOverviewReports(IReadOnlyList<RecentProjectEntry> entries, CancellationToken cancellationToken)
    {
        var items = new List<OverviewReportItem>();
        var diagnostics = new List<string>();
        foreach (var entry in entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var project = ProjectStore.Load(entry.FolderPath);
                if (project is null)
                {
                    diagnostics.Add("Some recent projects were unavailable.");
                    continue;
                }

                var summaries = ReportStore.LoadReportSummaries(project, cancellationToken);
                diagnostics.AddRange(summaries.Issues.Select(issue => issue.Message));
                items.AddRange(summaries.Reports.Select(summary => new OverviewReportItem(
                    project.Name,
                    project.FolderPath,
                    summary.Number,
                    summary.Date,
                    $"Report {ProjectLayout.FormatReportNumber(summary.Number)} · {summary.Date:MMMM d, yyyy} · {(summary.Status == ReportStatus.Final ? "Final" : "Draft")}")));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DirectoryNotFoundException or JsonException)
            {
                diagnostics.Add("Some recent projects were unavailable.");
            }
        }

        var ordered = items.OrderByDescending(item => item.Date)
            .ThenByDescending(item => item.ReportNumber)
            .ThenBy(item => item.ProjectFolderPath, StringComparer.OrdinalIgnoreCase)
            .Take(5)
            .ToList();
        return new OverviewRefreshResult(ordered, diagnostics.Count > 0, diagnostics.Count > 0 && ordered.Count == 0, string.Join(" ", diagnostics.Distinct(StringComparer.Ordinal)));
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

    private sealed record OverviewRefreshResult(
        List<OverviewReportItem> Items,
        bool HasPartialResults,
        bool IsUnavailable,
        string Diagnostic);

}
