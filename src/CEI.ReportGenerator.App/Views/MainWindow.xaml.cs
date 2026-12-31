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
    private readonly WorkbenchLayoutStore _workbenchLayoutStore = new();
    private readonly WorkbenchWidgetRegistry _overviewWidgetRegistry = OverviewWorkspaceDefinition.Registry;
    private List<RecentProjectEntry> _recentProjects = new();
    private List<OverviewReportItem> _recentReports = new();
    private bool _startupReopenAttempted;
    private bool _isClosing;
    private string _keyboardLayoutFrameId = OverviewWorkspaceDefinition.RecentProjectsFrameId;
    private bool _layoutPointerActive;
    private FramePlacement? _layoutPointerCandidate;
    private FramePlacement? _resizeStart;
    private bool _resizeActive;
    private IReadOnlyList<FramePlacement>? _resizeStartCandidate;
    private readonly Dictionary<Button, Point> _toolboxDragStarts = new();
    private string _layoutStartupStatus = string.Empty;

    public MainWindow()
    {
        InitializeComponent();
        var overviewWorkspace = OverviewWorkspaceDefinition.Create();
        if (_workbenchLayoutStore.TryLoad(overviewWorkspace, out var savedLayout, out var restoreDiagnostic))
        {
            if (_overviewLayoutEditSession.RestoreApplied(savedLayout))
                _layoutStartupStatus = restoreDiagnostic;
            else
                _layoutStartupStatus = $"Saved Overview layout was not restored: {_overviewLayoutEditSession.LastDiagnostic} The verified default layout is active.";
        }
        else if (!restoreDiagnostic.StartsWith("No saved Overview layout", StringComparison.Ordinal))
        {
            _layoutStartupStatus = restoreDiagnostic;
        }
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

        var defaultWorkspace = OverviewWorkspaceDefinition.Create();
        var workspace = new CEI.ReportGenerator.App.Views.Workbench.Models.WorkspaceDefinition(defaultWorkspace.WorkspaceId, defaultWorkspace.Frames,
            _overviewLayoutEditSession.AppliedPlacements, defaultWorkspace.ColumnCount);
        OverviewWorkbench.FrameDragDelta += OverviewWorkbench_FrameDragDelta;
        OverviewWorkbench.FrameDragStarted += OverviewWorkbench_FrameDragStarted;
        OverviewWorkbench.FrameDragCompleted += OverviewWorkbench_FrameDragCompleted;
        OverviewWorkbench.FrameDragCancelled += OverviewWorkbench_FrameDragCancelled;
        OverviewWorkbench.ResizeStarted += OverviewWorkbench_ResizeStarted;
        OverviewWorkbench.ResizeDelta += OverviewWorkbench_ResizeDelta;
        OverviewWorkbench.ResizeCompleted += OverviewWorkbench_ResizeCompleted;
        OverviewWorkbench.ResizeCancelled += OverviewWorkbench_ResizeCancelled;
        OverviewWorkbench.FrameRemoveRequested += OverviewWorkbench_FrameRemoveRequested;
        OverviewWorkbench.WidgetDragOver += OverviewWorkbench_WidgetDragOver;
        OverviewWorkbench.WidgetDropRequested += OverviewWorkbench_WidgetDropRequested;
        var contentByFrameId = new Dictionary<string, UIElement>
        {
            [OverviewWorkspaceDefinition.RecentProjectsFrameId] = _recentProjectsFrame,
            [OverviewWorkspaceDefinition.RecentReportsFrameId] = _recentReportsFrame,
            [OverviewWorkspaceDefinition.QuickActionsFrameId] = _quickActionsFrame
        };
        if (!OverviewWorkbench.ApplyLayout(workspace, contentByFrameId))
        {
            var defaultPlacements = defaultWorkspace.Frames.Select(frame => frame.DefaultPlacement).ToArray();
            var defaultSnapshot = new WorkbenchLayoutSnapshot(
                WorkbenchLayoutStore.CurrentSchemaVersion,
                defaultWorkspace.WorkspaceId,
                defaultPlacements,
                new Dictionary<string, FramePlacement>(StringComparer.Ordinal));
            _overviewLayoutEditSession.RestoreApplied(defaultSnapshot);
            _layoutStartupStatus = "Saved Overview layout could not be applied by the visual host. The verified default layout is active.";
            OverviewWorkbench.ApplyLayout(
                new CEI.ReportGenerator.App.Views.Workbench.Models.WorkspaceDefinition(defaultWorkspace.WorkspaceId, defaultWorkspace.Frames, defaultPlacements, defaultWorkspace.ColumnCount),
                contentByFrameId);
        }
    }

    private void OverviewWorkbench_FrameDragDelta(object? sender, FrameDragDeltaEventArgs e)
    {
        if (!_layoutPointerActive || !_overviewLayoutEditSession.IsEditing) return;
        var frame = OverviewWorkbench.FrameInstances.GetValueOrDefault(e.FrameId);
        if (frame is null) return;
        var pointer = Mouse.GetPosition(OverviewWorkbench);
        if (!OverviewWorkbench.TryMapPointer(e.FrameId, pointer, out var column, out var row))
        {
            _layoutPointerCandidate = null;
            OverviewWorkbench.ClearPlacementPreview();
            WorkspaceStatus.Text = "Layout edit: destination is outside the available grid.";
            return;
        }
        var current = _overviewLayoutEditSession.CandidatePlacements.Single(item => item.FrameId == e.FrameId);
        var candidate = current with { Column = column, Row = row };
        var valid = _overviewLayoutEditSession.TryPropose(candidate, out _);
        _layoutPointerCandidate = valid ? candidate : null;
        OverviewWorkbench.ShowPlacementPreview(candidate, valid, _overviewLayoutEditSession.LastDiagnostic);
        WorkspaceStatus.Text = valid
            ? $"Layout preview: {e.FrameId} at column {column}, row {row}. Release to apply."
            : $"Layout preview rejected: {_overviewLayoutEditSession.LastDiagnostic}";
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
        var proposed = finalValid ? _overviewLayoutEditSession.CandidatePlacements.Single(item => item.FrameId == e.FrameId) with { Column = finalColumn, Row = finalRow } : null;
        if (proposed is not null && _overviewLayoutEditSession.TryPropose(proposed, out var layout) && ApplyCandidate(layout))
            WorkspaceStatus.Text = $"Layout edit: moved {e.FrameId}.";
        else
        {
            WorkspaceStatus.Text = "Layout edit: drag cancelled or destination rejected.";
        }
        _layoutPointerCandidate = null;
        OverviewWorkbench.ClearPlacementPreview();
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
        _resizeStart = _overviewLayoutEditSession.CandidatePlacements.SingleOrDefault(item => item.FrameId == e.FrameId);
        _resizeStartCandidate = _overviewLayoutEditSession.CandidatePlacements.ToArray();
        _keyboardLayoutFrameId = e.FrameId;
        LayoutFrameSelector.SelectedValue = e.FrameId;
        OverviewWorkbench.BeginPointerResize(e.FrameId);
    }

    private void OverviewWorkbench_ResizeDelta(object? sender, FrameResizeEventArgs e)
    {
        if (!_resizeActive || _resizeStart is null) return;
        var pointer = Mouse.GetPosition(OverviewWorkbench);
        if (!OverviewWorkbench.TryMapResizePointer(_resizeStart, pointer, out var proposed))
        {
            OverviewWorkbench.ClearPlacementPreview();
            WorkspaceStatus.Text = "Resize rejected: pointer outside the editing grid.";
            return;
        }
        if (_overviewLayoutEditSession.TryPropose(proposed, out _))
        {
            OverviewWorkbench.ShowPlacementPreview(proposed, true);
            WorkspaceStatus.Text = $"Resize preview: {e.FrameId} to {proposed.ColumnSpan} by {proposed.RowSpan}. Release to apply.";
        }
        else
        {
            OverviewWorkbench.ShowPlacementPreview(proposed, false, _overviewLayoutEditSession.LastDiagnostic);
            WorkspaceStatus.Text = $"Resize rejected: {_overviewLayoutEditSession.LastDiagnostic}";
        }
    }

    private void OverviewWorkbench_ResizeCompleted(object? sender, FrameDragLifecycleEventArgs e)
    {
        if (!_resizeActive) return;
        _resizeActive = false;
        var releasePointer = Mouse.GetPosition(OverviewWorkbench);
        if (_resizeStart is not null && OverviewWorkbench.TryMapResizePointer(_resizeStart, releasePointer, out var final) && _overviewLayoutEditSession.TryPropose(final, out var layout) && ApplyCandidate(layout))
        {
            OverviewWorkbench.ClearPlacementPreview();
            WorkspaceStatus.Text = $"Layout edit: resized {e.FrameId}.";
        }
        else
        {
            OverviewWorkbench.ClearPlacementPreview();
            WorkspaceStatus.Text = $"Resize rejected: {_overviewLayoutEditSession.LastDiagnostic} {OverviewWorkbench.LastDiagnostic}";
        }
        _resizeStart = null;
        _resizeStartCandidate = null;
    }

    private void OverviewWorkbench_ResizeCancelled(object? sender, FrameDragLifecycleEventArgs e)
    {
        _resizeActive = false;
        OverviewWorkbench.ClearPlacementPreview();
        _resizeStart = null;
        _resizeStartCandidate = null;
        WorkspaceStatus.Text = "Layout edit: resize cancelled; previous candidate preserved.";
    }

    private void OverviewWorkbench_FrameRemoveRequested(object? sender, FrameDragLifecycleEventArgs e)
    {
        if (!_overviewLayoutEditSession.IsEditing || _layoutPointerActive || _resizeActive) return;
        if (_overviewLayoutEditSession.TryRemove(e.FrameId, out var layout) && ApplyCandidate(layout))
        {
            if (string.Equals(_keyboardLayoutFrameId, e.FrameId, StringComparison.Ordinal))
                _keyboardLayoutFrameId = _overviewLayoutEditSession.CandidatePlacements.FirstOrDefault()?.FrameId ?? string.Empty;
            RefreshEditControls();
            WorkspaceStatus.Text = _overviewWidgetRegistry.TryGet(e.FrameId, out var storedDefinition)
                ? $"Layout edit: stored {storedDefinition.DisplayTitle} in the toolbox."
                : "Layout edit: widget stored in the toolbox.";
        }
        else WorkspaceStatus.Text = $"Store rejected: {_overviewLayoutEditSession.LastDiagnostic} {OverviewWorkbench.LastDiagnostic}";
    }

    private void OverviewWorkbench_WidgetDragOver(object? sender, WidgetDropEventArgs e)
    {
        if (!_overviewLayoutEditSession.IsEditing || !_overviewWidgetRegistry.TryGet(e.FrameId, out var definition) || !OverviewWorkbench.TryMapHostPoint(e.Pointer, out var column, out var row) || !_overviewLayoutEditSession.TryGetRecallPlacement(e.FrameId, out var retained))
        {
            OverviewWorkbench.ClearPlacementPreview();
            e.IsValid = false;
            return;
        }
        var valid = _overviewLayoutEditSession.TryRecallAt(e.FrameId, column, row, out var proposedLayout);
        var candidate = valid ? proposedLayout.Single(item => item.FrameId == e.FrameId) : retained with { Column = column, Row = row };
        e.IsValid = valid;
        OverviewWorkbench.ShowPlacementPreview(candidate, valid, _overviewLayoutEditSession.LastDiagnostic);
        WorkspaceStatus.Text = valid ? $"Restore preview: {definition.DisplayTitle}. Release to add." : $"Restore rejected: {_overviewLayoutEditSession.LastDiagnostic}";
    }

    private void OverviewWorkbench_WidgetDropRequested(object? sender, WidgetDropEventArgs e)
    {
        if (!_overviewLayoutEditSession.IsEditing || !OverviewWorkbench.TryMapHostPoint(e.Pointer, out var column, out var row))
        {
            OverviewWorkbench.ClearPlacementPreview();
            WorkspaceStatus.Text = "Restore rejected: destination is outside the editing grid.";
            return;
        }
        if (_overviewLayoutEditSession.TryRecallAt(e.FrameId, column, row, out var layout) && ApplyCandidate(layout))
            WorkspaceStatus.Text = _overviewWidgetRegistry.TryGet(e.FrameId, out var definition)
                ? $"Layout edit: restored {definition.DisplayTitle}."
                : "Layout edit: widget restored.";
        else WorkspaceStatus.Text = $"Restore rejected: {_overviewLayoutEditSession.LastDiagnostic}";
        OverviewWorkbench.ClearPlacementPreview();
        RefreshEditControls();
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
        if (!string.IsNullOrWhiteSpace(_layoutStartupStatus)) WorkspaceStatus.Text = _layoutStartupStatus;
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

        if (_overviewLayoutEditSession.IsEditing && _overviewLayoutEditSession.CandidatePlacements.Count > 0 && !_layoutPointerActive && !_resizeActive && LayoutFrameSelector.IsKeyboardFocusWithin && Keyboard.Modifiers == ModifierKeys.Control &&
            e.Key is Key.Left or Key.Right or Key.Up or Key.Down)
        {
            var placement = _overviewLayoutEditSession.CandidatePlacements.Single(item => item.FrameId == _keyboardLayoutFrameId);
            var column = placement.Column + (e.Key == Key.Left ? -1 : e.Key == Key.Right ? 1 : 0);
            var row = placement.Row + (e.Key == Key.Up ? -1 : e.Key == Key.Down ? 1 : 0);
            var proposed = placement with { Column = column, Row = row };
            WorkspaceStatus.Text = _overviewLayoutEditSession.TryPropose(proposed, out var layout) && ApplyCandidate(layout)
                ? $"Layout edit: moved {_keyboardLayoutFrameId} with Ctrl+Arrow."
                : $"Move rejected: {_overviewLayoutEditSession.LastDiagnostic} {OverviewWorkbench.LastDiagnostic}";
            e.Handled = true;
        }

        if (_overviewLayoutEditSession.IsEditing && _overviewLayoutEditSession.CandidatePlacements.Count > 0 && !_layoutPointerActive && !_resizeActive && LayoutFrameSelector.IsKeyboardFocusWithin && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) &&
            e.Key is Key.Left or Key.Right or Key.Up or Key.Down)
        {
            var placement = _overviewLayoutEditSession.CandidatePlacements.Single(item => item.FrameId == _keyboardLayoutFrameId);
            var columns = placement.ColumnSpan + (e.Key == Key.Left ? -1 : e.Key == Key.Right ? 1 : 0);
            var rows = placement.RowSpan + (e.Key == Key.Up ? -1 : e.Key == Key.Down ? 1 : 0);
            if (_overviewLayoutEditSession.TryPropose(placement with { ColumnSpan = columns, RowSpan = rows }, out var layout) && ApplyCandidate(layout))
                WorkspaceStatus.Text = $"Layout edit: resized {_keyboardLayoutFrameId} with Ctrl+Shift+Arrow.";
            else WorkspaceStatus.Text = $"Resize rejected: {_overviewLayoutEditSession.LastDiagnostic}";
            e.Handled = true;
        }
    }

    private void EditLayoutButton_Click(object sender, RoutedEventArgs e)
    {
        _overviewLayoutEditSession.Begin();
        OverviewWorkbench.SetLayoutEditSurface(true);
        LayoutEditPanel.Visibility = Visibility.Visible;
        EditLayoutButton.Visibility = Visibility.Collapsed;
        WidgetToolboxPanel.Visibility = Visibility.Visible;
        WidgetToolboxColumn.Width = new GridLength(220);
        OverviewWorkbench.Margin = new Thickness(0, 0, 12, 0);
        RefreshEditControls();
        WorkspaceStatus.Text = "Layout edit: focus the frame selector; Ctrl+Arrow moves, Ctrl+Shift+Arrow resizes. Apply, Cancel or Reset.";
    }

    private void ApplyLayoutButton_Click(object sender, RoutedEventArgs e)
    {
        if (_layoutPointerActive || _resizeActive) return;
        if (!OverviewWorkbench.ApplyPlacements(_overviewLayoutEditSession.CandidatePlacements))
        {
            WorkspaceStatus.Text = $"Layout could not be applied: {OverviewWorkbench.LastDiagnostic}";
            return;
        }

        try
        {
            _workbenchLayoutStore.Save(_overviewLayoutEditSession.ExportCandidateSnapshot(), OverviewWorkspaceDefinition.Create());
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            WorkspaceStatus.Text = $"Layout applied for preview but could not be saved. Retry Apply or Cancel. {exception.Message}";
            return;
        }

        _overviewLayoutEditSession.Apply();
        ExitLayoutEditMode("Layout applied and saved for future sessions.");
    }

    private void CancelLayoutButton_Click(object sender, RoutedEventArgs e)
    {
        if (_layoutPointerActive || _resizeActive) return;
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
        if (_layoutPointerActive || _resizeActive) return;
        if (!ApplyCandidate(_overviewLayoutEditSession.DefaultPlacements))
        {
            WorkspaceStatus.Text = $"Layout reset could not be previewed: {OverviewWorkbench.LastDiagnostic}";
            return;
        }
        WorkspaceStatus.Text = "Layout edit mode: default layout previewed; Apply or Cancel.";
    }

    private bool ApplyCandidate(IReadOnlyList<FramePlacement> layout)
    {
        var applied = _overviewLayoutEditSession.TryApplyCandidate(layout, OverviewWorkbench.ApplyPlacements);
        if (applied && _overviewLayoutEditSession.IsEditing) RefreshEditControls();
        return applied;
    }

    private void RefreshEditControls()
    {
        var activeIds = _overviewLayoutEditSession.CandidatePlacements.Select(item => item.FrameId).ToHashSet(StringComparer.Ordinal);
        LayoutFrameSelector.ItemsSource = _overviewWidgetRegistry.Definitions.Where(item => activeIds.Contains(item.FrameId)).Select(item => new { item.FrameId, Display = item.DisplayTitle }).ToArray();
        LayoutFrameSelector.DisplayMemberPath = "Display";
        LayoutFrameSelector.SelectedValuePath = "FrameId";
        if (!activeIds.Contains(_keyboardLayoutFrameId)) _keyboardLayoutFrameId = activeIds.FirstOrDefault() ?? string.Empty;
        LayoutFrameSelector.SelectedValue = _keyboardLayoutFrameId;
        OverviewWorkbench.SelectFrame(_keyboardLayoutFrameId);
        WidgetToolboxItems.Children.Clear();
        foreach (var definition in _overviewWidgetRegistry.CompatibleWith(OverviewWorkspaceDefinition.WorkspaceId).Where(item => !activeIds.Contains(item.FrameId)))
        {
            var button = new Button { Content = $"Add {definition.DisplayTitle}", Tag = definition.FrameId, Margin = new Thickness(0, 3, 0, 3), Padding = new Thickness(6, 4, 6, 4), ToolTip = $"Restore {definition.DisplayTitle} to the workbench" };
            button.Click += (_, _) => RestoreWidget(definition.FrameId);
            button.PreviewMouseLeftButtonDown += (_, args) => _toolboxDragStarts[button] = args.GetPosition(button);
            button.PreviewMouseLeftButtonUp += (_, _) => _toolboxDragStarts.Remove(button);
            button.MouseMove += (_, args) =>
            {
                if (args.LeftButton != MouseButtonState.Pressed || !_toolboxDragStarts.TryGetValue(button, out var start)) return;
                var current = args.GetPosition(button);
                if (Math.Abs(current.X - start.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(current.Y - start.Y) < SystemParameters.MinimumVerticalDragDistance) return;
                _toolboxDragStarts.Remove(button);
                var data = new DataObject(WorkbenchHost.WidgetDragFormat, definition.FrameId);
                DragDrop.DoDragDrop(button, data, DragDropEffects.Copy);
            };
            WidgetToolboxItems.Children.Add(button);
        }
        if (WidgetToolboxItems.Children.Count == 0)
            WidgetToolboxItems.Children.Add(new TextBlock { Text = "All registered widgets are active. Store a widget from its header to make it available here.", Style = (Style)FindResource("SecondaryText"), TextWrapping = TextWrapping.Wrap });
    }

    private void RestoreWidget(string frameId)
    {
        if (_overviewLayoutEditSession.TryRecall(frameId, out var layout) && ApplyCandidate(layout))
        {
            _keyboardLayoutFrameId = frameId;
            RefreshEditControls();
            WorkspaceStatus.Text = _overviewWidgetRegistry.TryGet(frameId, out var definition)
                ? $"Layout edit: restored {definition.DisplayTitle}."
                : "Layout edit: widget restored.";
        }
        else WorkspaceStatus.Text = $"Restore rejected: {_overviewLayoutEditSession.LastDiagnostic}";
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
        WidgetToolboxPanel.Visibility = Visibility.Collapsed;
        WidgetToolboxColumn.Width = new GridLength(0);
        OverviewWorkbench.Margin = new Thickness(0);
        WorkspaceStatus.Text = status;
    }

    private void LayoutFrameSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LayoutFrameSelector.SelectedValue is string frameId)
        {
            _keyboardLayoutFrameId = frameId;
            OverviewWorkbench.SelectFrame(frameId);
        }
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
