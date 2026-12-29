using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Controls.Primitives;
using CEI.ReportGenerator.App.Views.Workbench.Models;

namespace CEI.ReportGenerator.App.Views.Workbench;

public partial class WorkbenchHost : UserControl
{
    private Dictionary<string, WorkbenchFrame> _frames = new(StringComparer.Ordinal);
    private WorkspaceDefinition? _workspace;
    private IReadOnlyDictionary<string, UIElement> _contentByFrameId = new Dictionary<string, UIElement>(StringComparer.Ordinal);

    public bool IsLayoutEditMode { get; set; }
    public event EventHandler<FrameDragDeltaEventArgs>? FrameDragDelta;

    public WorkbenchHost()
    {
        InitializeComponent();
    }

    public string LastDiagnostic { get; private set; } = string.Empty;

    public IReadOnlyDictionary<string, WorkbenchFrame> FrameInstances => _frames;

    public IReadOnlyList<FramePlacement> CurrentPlacements => _workspace?.Placements ?? Array.Empty<FramePlacement>();

    public bool ApplyLayout(WorkspaceDefinition workspace, IReadOnlyDictionary<string, UIElement> contentByFrameId)
    {
        var resolution = WorkbenchLayoutValidator.Resolve(workspace);
        if (!resolution.IsSuccess)
        {
            LastDiagnostic = resolution.Diagnostic;
            return false;
        }

        var definitions = workspace.Frames.ToDictionary(frame => frame.FrameId, StringComparer.Ordinal);
        var candidateIds = resolution.Placements.Select(placement => placement.FrameId).ToHashSet(StringComparer.Ordinal);
        var requiredContents = resolution.Placements.Select(placement => contentByFrameId.TryGetValue(placement.FrameId, out var content) ? content : null).ToArray();
        if (requiredContents.Any(content => content is null))
        {
            LastDiagnostic = "A required frame content instance was not supplied.";
            return false;
        }

        if (requiredContents.Distinct(ReferenceEqualityComparer.Instance).Count() != requiredContents.Length)
        {
            LastDiagnostic = "A content instance cannot be owned by multiple frame identities.";
            return false;
        }

        foreach (var placement in resolution.Placements)
        {
            var content = contentByFrameId[placement.FrameId];
            if (!CanOwnContent(placement.FrameId, content, candidateIds))
            {
                LastDiagnostic = $"Content for frame '{placement.FrameId}' is already parented or owned by another frame.";
                return false;
            }
        }

        var candidateFrames = new Dictionary<string, WorkbenchFrame>(StringComparer.Ordinal);
        try
        {
            foreach (var placement in resolution.Placements)
            {
                var definition = definitions[placement.FrameId];
                if (_frames.TryGetValue(placement.FrameId, out var existing))
                {
                    candidateFrames[placement.FrameId] = existing;
                }
                else
                {
                    var created = new WorkbenchFrame(definition.FrameId, definition.DisplayTitle, null);
                    created.HeaderDragDelta += OnFrameHeaderDragDelta;
                    candidateFrames[placement.FrameId] = created;
                }
            }

            var rowCount = resolution.Placements.Count == 0 ? 1 : resolution.Placements.Max(placement => placement.Row + placement.RowSpan);
            if (rowCount > WorkbenchLayoutValidator.MaximumRowCount)
            {
                LastDiagnostic = "Resolved layout exceeds the maximum row extent.";
                return false;
            }

            var oldFrames = _frames;
            var oldChildren = LayoutGrid.Children.Cast<UIElement>().ToArray();
            var oldColumns = LayoutGrid.ColumnDefinitions.Cast<ColumnDefinition>().ToArray();
            var oldRows = LayoutGrid.RowDefinitions.Cast<RowDefinition>().ToArray();
            var oldStates = oldFrames.ToDictionary(pair => pair.Key, pair => FrameState.Capture(pair.Value), StringComparer.Ordinal);
            var membershipChanged = oldChildren.Length != candidateFrames.Count || oldChildren.Any(child => !candidateFrames.Values.Contains(child));
            var dimensionsChanged = LayoutGrid.ColumnDefinitions.Count != workspace.ColumnCount || LayoutGrid.RowDefinitions.Count != rowCount;

            try
            {
                foreach (var removed in oldFrames.Where(pair => !candidateFrames.ContainsKey(pair.Key)).Select(pair => pair.Value))
                {
                    removed.UpdateContent(null);
                }

                foreach (var placement in resolution.Placements)
                {
                    var frame = candidateFrames[placement.FrameId];
                    var content = contentByFrameId[placement.FrameId];
                    if (!ReferenceEquals(frame.ContentInstance, content))
                        frame.UpdateContent(content);
                    Grid.SetColumn(frame, placement.Column);
                    Grid.SetRow(frame, placement.Row);
                    Grid.SetColumnSpan(frame, placement.ColumnSpan);
                    Grid.SetRowSpan(frame, placement.RowSpan);
                    frame.Margin = new Thickness(placement.Column == 0 ? 0 : 6, 0, 6, 12);
                }

                if (dimensionsChanged)
                {
                    LayoutGrid.ColumnDefinitions.Clear();
                    LayoutGrid.RowDefinitions.Clear();
                    for (var column = 0; column < workspace.ColumnCount; column++)
                        LayoutGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    for (var row = 0; row < rowCount; row++)
                        LayoutGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                }

                if (membershipChanged)
                {
                    LayoutGrid.Children.Clear();
                    foreach (var placement in resolution.Placements)
                        LayoutGrid.Children.Add(candidateFrames[placement.FrameId]);
                }

                _frames = candidateFrames;
                _workspace = workspace;
                _contentByFrameId = contentByFrameId;
                LastDiagnostic = resolution.Diagnostic;
                return true;
            }
            catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
            {
                foreach (var pair in oldStates)
                    pair.Value.Restore(pair.Value.Frame);

                foreach (var frame in candidateFrames.Values.Where(frame => !oldFrames.Values.Contains(frame)))
                    frame.UpdateContent(null);

                LayoutGrid.Children.Clear();
                LayoutGrid.ColumnDefinitions.Clear();
                LayoutGrid.RowDefinitions.Clear();
                foreach (var column in oldColumns) LayoutGrid.ColumnDefinitions.Add(column);
                foreach (var row in oldRows) LayoutGrid.RowDefinitions.Add(row);
                foreach (var child in oldChildren) LayoutGrid.Children.Add(child);
                _frames = oldFrames;
                LastDiagnostic = $"Layout application failed and was rolled back: {exception.Message}";
                return false;
            }
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
        {
            LastDiagnostic = $"Layout staging failed without changing the existing layout: {exception.Message}";
            return false;
        }
    }

    public bool ApplyPlacements(IReadOnlyList<FramePlacement> placements)
    {
        if (_workspace is null) return false;
        return ApplyLayout(new WorkspaceDefinition(_workspace.WorkspaceId, _workspace.Frames, placements, _workspace.ColumnCount), _contentByFrameId);
    }

    public bool TryMapDrag(string frameId, double horizontalChange, double verticalChange, out int column, out int row)
    {
        column = row = 0;
        if (_workspace is null || !_frames.TryGetValue(frameId, out var frame) || LayoutGrid.ColumnDefinitions.Count == 0) return false;
        var point = frame.TranslatePoint(new Point(horizontalChange, verticalChange), LayoutGrid);
        var columnWidth = LayoutGrid.ActualWidth / LayoutGrid.ColumnDefinitions.Count;
        if (columnWidth <= 0) return false;
        column = Math.Max(0, (int)(point.X / columnWidth));
        var y = 0d;
        for (var index = 0; index < LayoutGrid.RowDefinitions.Count; index++)
        {
            var height = LayoutGrid.RowDefinitions[index].ActualHeight;
            if (point.Y <= y + height) { row = index; return true; }
            y += height;
        }
        row = LayoutGrid.RowDefinitions.Count - 1;
        return true;
    }

    private void OnFrameHeaderDragDelta(object? sender, FrameDragDeltaEventArgs args)
    {
        if (IsLayoutEditMode) FrameDragDelta?.Invoke(this, args);
    }

    private bool CanOwnContent(string frameId, UIElement content, IReadOnlySet<string> candidateIds)
    {
        var currentOwner = _frames.FirstOrDefault(pair => ReferenceEquals(pair.Value.ContentInstance, content));
        if (string.Equals(currentOwner.Key, frameId, StringComparison.Ordinal))
            return true;
        if (!string.IsNullOrEmpty(currentOwner.Key) && !string.Equals(currentOwner.Key, frameId, StringComparison.Ordinal) && candidateIds.Contains(currentOwner.Key))
            return false;

        var parent = content is FrameworkElement element ? element.Parent : null;
        var visualParent = VisualTreeHelper.GetParent(content);
        return string.IsNullOrEmpty(currentOwner.Key) ? parent is null && visualParent is null : !candidateIds.Contains(currentOwner.Key);
    }

    private sealed record FrameState(WorkbenchFrame Frame, UIElement? Content, int Column, int Row, int ColumnSpan, int RowSpan, Thickness Margin)
    {
        public static FrameState Capture(WorkbenchFrame frame) => new(frame, frame.ContentInstance, Grid.GetColumn(frame), Grid.GetRow(frame), Grid.GetColumnSpan(frame), Grid.GetRowSpan(frame), frame.Margin);
        public void Restore(WorkbenchFrame frame)
        {
            frame.UpdateContent(Content);
            Grid.SetColumn(frame, Column); Grid.SetRow(frame, Row); Grid.SetColumnSpan(frame, ColumnSpan); Grid.SetRowSpan(frame, RowSpan); frame.Margin = Margin;
        }
    }

    private sealed class ReferenceEqualityComparer : IEqualityComparer<UIElement?>
    {
        public static ReferenceEqualityComparer Instance { get; } = new();
        public bool Equals(UIElement? x, UIElement? y) => ReferenceEquals(x, y);
        public int GetHashCode(UIElement? obj) => obj is null ? 0 : RuntimeHelpers.GetHashCode(obj);
    }
}
