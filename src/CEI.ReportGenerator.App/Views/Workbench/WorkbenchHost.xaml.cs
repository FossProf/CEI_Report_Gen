using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Shapes;
using CEI.ReportGenerator.App.Views.Workbench.Models;

namespace CEI.ReportGenerator.App.Views.Workbench;

public partial class WorkbenchHost : UserControl
{
    private const double WorkbenchMinimumRowHeight = 140;
    private Dictionary<string, WorkbenchFrame> _frames = new(StringComparer.Ordinal);
    private readonly Dictionary<string, WorkbenchFrame> _retiredFrames = new(StringComparer.Ordinal);
    private WorkspaceDefinition? _workspace;
    private IReadOnlyDictionary<string, UIElement> _contentByFrameId = new Dictionary<string, UIElement>(StringComparer.Ordinal);
    private string? _activeDragFrameId;
    private IReadOnlyList<FramePlacement>? _dragStartPlacements;
    private Point _pointerAnchor;
    private bool _hasPointerAnchor;
    private Brush ValidGuideBrush => (Brush)FindResource("EditValidGuideBrush");
    private Brush InvalidGuideBrush => (Brush)FindResource("EditInvalidGuideBrush");
    private Brush GridGuideBrush => (Brush)FindResource("EditGridGuideBrush");
    private Border? _previewBorder;
    private string? _selectedFrameId;
    private Point _resizeFrameOrigin;
    private bool _hasResizeAnchor;
    private double _resizeRightOffset;
    private double _resizeBottomOffset;
    private string? _guideSignature;

    public bool IsLayoutEditMode { get; set; }
    public event EventHandler<FrameDragDeltaEventArgs>? FrameDragDelta;
    public event EventHandler<FrameDragLifecycleEventArgs>? FrameDragStarted;
    public event EventHandler<FrameDragLifecycleEventArgs>? FrameDragCompleted;
    public event EventHandler<FrameDragLifecycleEventArgs>? FrameDragCancelled;
    public event EventHandler<FrameResizeEventArgs>? ResizeDelta;
    public event EventHandler<FrameDragLifecycleEventArgs>? ResizeStarted;
    public event EventHandler<FrameDragLifecycleEventArgs>? ResizeCompleted;
    public event EventHandler<FrameDragLifecycleEventArgs>? ResizeCancelled;
    public event EventHandler<FrameDragLifecycleEventArgs>? FrameRemoveRequested;
    public event EventHandler<WidgetDropEventArgs>? WidgetDragOver;
    public event EventHandler<WidgetDropEventArgs>? WidgetDropRequested;
    public const string WidgetDragFormat = "SPINgen.WidgetFrame";

    public WorkbenchHost()
    {
        InitializeComponent();
        LayoutGrid.SizeChanged += (_, _) => { if (IsLayoutEditMode) DrawEditGrid(); };
        LayoutGrid.LayoutUpdated += (_, _) => { if (IsLayoutEditMode) RecalculateGuides(); };
        DragOver += (_, args) =>
        {
            if (IsLayoutEditMode && args.Data.GetDataPresent(WidgetDragFormat) && args.Data.GetData(WidgetDragFormat) is string frameId && !string.IsNullOrWhiteSpace(frameId))
            {
                var drop = new WidgetDropEventArgs(frameId, args.GetPosition(this));
                WidgetDragOver?.Invoke(this, drop);
                args.Effects = drop.IsValid ? DragDropEffects.Copy : DragDropEffects.None;
                args.Handled = true;
            }
        };
        Drop += (_, args) =>
        {
            if (IsLayoutEditMode && args.Data.GetDataPresent(WidgetDragFormat) && args.Data.GetData(WidgetDragFormat) is string frameId && !string.IsNullOrWhiteSpace(frameId))
            {
                WidgetDropRequested?.Invoke(this, new WidgetDropEventArgs(frameId, args.GetPosition(this)));
                args.Handled = true;
            }
        };
        DragLeave += (_, _) => ClearPlacementPreview();
    }

    public string LastDiagnostic { get; private set; } = string.Empty;

    public IReadOnlyDictionary<string, WorkbenchFrame> FrameInstances => _frames;
    public bool HasPlacementPreview => _previewBorder is not null && GuideCanvas.Children.Contains(_previewBorder);
    public int VisibleRowCount => LayoutGrid.RowDefinitions.Count;
    public void SelectFrame(string frameId)
    {
        _selectedFrameId = frameId;
        foreach (var pair in _frames) pair.Value.SetSelected(IsLayoutEditMode && pair.Key == frameId);
    }

    public IReadOnlyList<FramePlacement> CurrentPlacements => _workspace?.Placements ?? Array.Empty<FramePlacement>();
    public double ColumnWidth => LayoutGrid.ColumnDefinitions.Count == 0 ? 0 : LayoutGrid.ActualWidth / LayoutGrid.ColumnDefinitions.Count;
    public double GetRowHeight(int row) => row >= 0 && row < LayoutGrid.RowDefinitions.Count ? LayoutGrid.RowDefinitions[row].ActualHeight : 0;

    public bool TryMapResize(FramePlacement start, double horizontalChange, double verticalChange, out FramePlacement proposed)
    {
        proposed = start;
        if (!IsLayoutEditMode || ColumnWidth <= 0 || LayoutGrid.RowDefinitions.Count == 0 || start.Column < 0 || start.Row < 0 || start.ColumnSpan <= 0 || start.RowSpan <= 0 || start.Column + start.ColumnSpan > LayoutGrid.ColumnDefinitions.Count || start.Row + start.RowSpan > LayoutGrid.RowDefinitions.Count) return false;
        var right = (start.Column + start.ColumnSpan) * ColumnWidth + horizontalChange;
        var bottom = 0d;
        for (var i = 0; i < start.Row + start.RowSpan && i < LayoutGrid.RowDefinitions.Count; i++) bottom += LayoutGrid.RowDefinitions[i].ActualHeight;
        bottom += verticalChange;
        if (right <= 0 || right > LayoutGrid.ActualWidth || bottom <= 0 || bottom > LayoutGrid.ActualHeight) return false;
        var rightColumn = (int)Math.Round(right / ColumnWidth);
        var y = 0d;
        var bottomRow = -1;
        for (var i = 0; i < LayoutGrid.RowDefinitions.Count; i++)
        {
            y += LayoutGrid.RowDefinitions[i].ActualHeight;
            if (bottom <= y) { bottomRow = i + 1; break; }
        }
        if (bottomRow < 0) return false;
        proposed = start with { ColumnSpan = rightColumn - start.Column, RowSpan = bottomRow - start.Row };
        return proposed.ColumnSpan > 0 && proposed.RowSpan > 0 && proposed.Column + proposed.ColumnSpan <= LayoutGrid.ColumnDefinitions.Count && proposed.Row + proposed.RowSpan <= LayoutGrid.RowDefinitions.Count;
    }

    public bool TryMapResizePointer(FramePlacement start, Point hostPointer, out FramePlacement proposed)
    {
        proposed = start;
        if (!_hasResizeAnchor || !IsLayoutEditMode || start.Column < 0 || start.Row < 0 || start.ColumnSpan <= 0 || start.RowSpan <= 0)
            return false;
        var gridPointer = TranslatePoint(hostPointer, LayoutGrid);
        if (!double.IsFinite(gridPointer.X) || !double.IsFinite(gridPointer.Y) || gridPointer.X < 0 || gridPointer.Y < 0 || gridPointer.X > LayoutGrid.ActualWidth || gridPointer.Y > LayoutGrid.ActualHeight)
            return false;
        var right = gridPointer.X + _resizeRightOffset;
        var bottom = gridPointer.Y + _resizeBottomOffset;
        if (!double.IsFinite(_resizeFrameOrigin.X) || !double.IsFinite(_resizeFrameOrigin.Y) || right <= _resizeFrameOrigin.X || bottom <= _resizeFrameOrigin.Y)
            return false;
        var columnWidth = ColumnWidth;
        var rightColumn = (int)Math.Round(right / columnWidth, MidpointRounding.AwayFromZero);
        var y = 0d;
        var bottomRow = -1;
        for (var i = 0; i < LayoutGrid.RowDefinitions.Count; i++)
        {
            y += LayoutGrid.RowDefinitions[i].ActualHeight;
            if (bottom <= y) { bottomRow = i + 1; break; }
        }
        if (rightColumn <= start.Column || rightColumn > LayoutGrid.ColumnDefinitions.Count || bottomRow <= start.Row || bottomRow > LayoutGrid.RowDefinitions.Count)
            return false;
        proposed = start with { ColumnSpan = rightColumn - start.Column, RowSpan = bottomRow - start.Row };
        return proposed.ColumnSpan > 0 && proposed.RowSpan > 0;
    }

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

        var oldRetiredFrames = new Dictionary<string, WorkbenchFrame>(_retiredFrames, StringComparer.Ordinal);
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
                    var reused = _retiredFrames.Remove(definition.FrameId, out var retired) && retired is not null;
                    var created = reused
                        ? retired!
                        : new WorkbenchFrame(definition.FrameId, definition.DisplayTitle, null);
                    if (!reused)
                    {
                        created.HeaderDragStarted += OnFrameHeaderDragStarted;
                        created.HeaderDragDelta += OnFrameHeaderDragDelta;
                        created.HeaderDragCompleted += OnFrameHeaderDragCompleted;
                        created.HeaderDragCancelled += OnFrameHeaderDragCancelled;
                        created.ResizeStarted += OnFrameResizeStarted;
                        created.ResizeDelta += OnFrameResizeDelta;
                        created.ResizeCompleted += OnFrameResizeCompleted;
                        created.ResizeCancelled += OnFrameResizeCancelled;
                        created.RemoveRequested += OnFrameRemoveRequested;
                    }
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
                    _retiredFrames[removed.FrameId] = removed;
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
                        LayoutGrid.RowDefinitions.Add(CreateWorkbenchRowDefinition());
                }

                if (membershipChanged)
                {
                    foreach (var child in LayoutGrid.Children.Cast<UIElement>().Where(child => !candidateFrames.Values.Contains(child)).ToArray())
                        LayoutGrid.Children.Remove(child);
                    foreach (var frame in candidateFrames.Values.Where(frame => !LayoutGrid.Children.Contains(frame)))
                        LayoutGrid.Children.Add(frame);
                }

                _frames = candidateFrames;
                foreach (var placement in resolution.Placements)
                    candidateFrames[placement.FrameId].SetEditVisuals(IsLayoutEditMode, definitions[placement.FrameId].IsRequired is false);
                if (IsLayoutEditMode && _selectedFrameId is not null && candidateFrames.TryGetValue(_selectedFrameId, out var selected)) selected.SetSelected(true);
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

                foreach (var child in LayoutGrid.Children.Cast<UIElement>().ToArray()) LayoutGrid.Children.Remove(child);
                LayoutGrid.ColumnDefinitions.Clear();
                LayoutGrid.RowDefinitions.Clear();
                foreach (var column in oldColumns) LayoutGrid.ColumnDefinitions.Add(column);
                foreach (var row in oldRows) LayoutGrid.RowDefinitions.Add(row);
                foreach (var child in oldChildren) LayoutGrid.Children.Add(child);
                _frames = oldFrames;
                _retiredFrames.Clear();
                foreach (var pair in oldRetiredFrames) _retiredFrames[pair.Key] = pair.Value;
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
        var candidate = new WorkspaceDefinition(_workspace.WorkspaceId, _workspace.Frames, placements, _workspace.ColumnCount);
        var validation = WorkbenchLayoutValidator.Validate(candidate);
        if (!validation.IsValid)
        {
            LastDiagnostic = string.Join(" ", validation.Errors);
            return false;
        }
        var applied = ApplyLayout(candidate, _contentByFrameId);
        if (applied)
        {
            EnsureEditDestinationRow();
            if (IsLayoutEditMode) ConfigureEditRows(true);
        }
        return applied;
    }

    public void BeginPointerDrag(string frameId)
    {
        _hasPointerAnchor = false;
        if (_frames.TryGetValue(frameId, out var frame))
        {
            var frameOrigin = frame.TranslatePoint(new Point(0, 0), LayoutGrid);
            var pointer = Mouse.GetPosition(LayoutGrid);
            _pointerAnchor = new Point(pointer.X - frameOrigin.X, pointer.Y - frameOrigin.Y);
            _hasPointerAnchor = true;
        }
    }

    public void BeginPointerResize(string frameId)
    {
        _hasResizeAnchor = false;
        if (_frames.TryGetValue(frameId, out var frame))
        {
            _resizeFrameOrigin = frame.TranslatePoint(new Point(0, 0), LayoutGrid);
            var pointer = Mouse.GetPosition(LayoutGrid);
            _resizeRightOffset = frame.ActualWidth - (pointer.X - _resizeFrameOrigin.X);
            _resizeBottomOffset = frame.ActualHeight - (pointer.Y - _resizeFrameOrigin.Y);
            if (!double.IsFinite(_resizeRightOffset) || !double.IsFinite(_resizeBottomOffset)) return;
            _hasResizeAnchor = true;
        }
    }

    public void EndPointerResize() => _hasResizeAnchor = false;

    public bool TryMapPointer(string frameId, Point pointer, out int column, out int row)
    {
        var adjusted = _hasPointerAnchor ? new Point(pointer.X - _pointerAnchor.X, pointer.Y - _pointerAnchor.Y) : pointer;
        return TryMapHostPoint(adjusted, out column, out row);
    }

    public void SetLayoutEditSurface(bool enabled)
    {
        if (enabled == IsLayoutEditMode) return;
        IsLayoutEditMode = enabled;
        foreach (var frame in _frames.Values)
        {
            var definition = _workspace?.Frames.FirstOrDefault(item => item.FrameId == frame.FrameId);
            frame.SetEditVisuals(enabled, definition is null || !definition.IsRequired);
        }
        GuideCanvas.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
        if (enabled) DrawEditGrid(); else ClearPlacementPreview();
        if (_workspace is null) return;
        var current = _workspace.Placements.ToArray();
        ApplyLayout(new WorkspaceDefinition(_workspace.WorkspaceId, _workspace.Frames, current, _workspace.ColumnCount), _contentByFrameId);
        var occupiedExtent = current.Length == 0 ? 0 : current.Max(p => p.Row + p.RowSpan);
        if (enabled && LayoutGrid.RowDefinitions.Count <= occupiedExtent)
            LayoutGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(120) });
        else if (!enabled && LayoutGrid.RowDefinitions.Count > occupiedExtent && occupiedExtent > 0)
            LayoutGrid.RowDefinitions.RemoveAt(LayoutGrid.RowDefinitions.Count - 1);
        ConfigureEditRows(enabled);
        if (enabled) DrawEditGrid();
    }

    public void ShowPlacementPreview(FramePlacement? placement, bool valid, string? diagnostic = null)
    {
        if (!IsLayoutEditMode || placement is null)
        {
            ClearPlacementPreview();
            return;
        }

        var geometry = GetPlacementGeometry(placement);
        if (geometry is null)
        {
            ClearPlacementPreview();
            return;
        }

        _previewBorder ??= new Border { IsHitTestVisible = false, BorderThickness = new Thickness(2), Padding = new Thickness(4) };
        _previewBorder.BorderBrush = valid ? ValidGuideBrush : InvalidGuideBrush;
        _previewBorder.Background = new SolidColorBrush(Color.FromArgb(25, valid ? (byte)34 : (byte)220, valid ? (byte)197 : (byte)38, valid ? (byte)94 : (byte)38));
        _previewBorder.Child = new TextBlock { Text = valid ? "Valid destination" : $"Invalid destination: {diagnostic ?? "rejected"}", Foreground = valid ? Brushes.DarkGreen : Brushes.DarkRed, FontSize = 11 };
        if (!GuideCanvas.Children.Contains(_previewBorder)) GuideCanvas.Children.Add(_previewBorder);
        Canvas.SetLeft(_previewBorder, geometry.Value.Left);
        Canvas.SetTop(_previewBorder, geometry.Value.Top);
        _previewBorder.Width = geometry.Value.Width;
        _previewBorder.Height = geometry.Value.Height;
    }

    public void ClearPlacementPreview()
    {
        if (_previewBorder is not null) GuideCanvas.Children.Remove(_previewBorder);
        _previewBorder = null;
    }

    private void DrawEditGrid()
    {
        GuideCanvas.Children.Clear();
        _previewBorder = null;
        var width = LayoutGrid.ActualWidth;
        var height = LayoutGrid.ActualHeight;
        if (width <= 0 || height <= 0) { _guideSignature = null; return; }
        _guideSignature = BuildGuideSignature();
        var columnWidth = width / Math.Max(1, LayoutGrid.ColumnDefinitions.Count);
        for (var i = 1; i < LayoutGrid.ColumnDefinitions.Count; i++)
            GuideCanvas.Children.Add(new Line { X1 = i * columnWidth, X2 = i * columnWidth, Y1 = 0, Y2 = height, Stroke = GridGuideBrush, StrokeDashArray = new DoubleCollection { 2, 4 }, StrokeThickness = 1 });
        var y = 0d;
        foreach (var row in LayoutGrid.RowDefinitions)
        {
            y += row.ActualHeight;
            GuideCanvas.Children.Add(new Line { X1 = 0, X2 = width, Y1 = y, Y2 = y, Stroke = GridGuideBrush, StrokeDashArray = new DoubleCollection { 2, 4 }, StrokeThickness = 1 });
        }
    }

    private void RecalculateGuides()
    {
        if (!IsLayoutEditMode) return;
        var signature = BuildGuideSignature();
        if (!string.Equals(signature, _guideSignature, StringComparison.Ordinal)) DrawEditGrid();
    }

    private string BuildGuideSignature()
    {
        return string.Join("|", LayoutGrid.ActualWidth.ToString("R", System.Globalization.CultureInfo.InvariantCulture), LayoutGrid.ActualHeight.ToString("R", System.Globalization.CultureInfo.InvariantCulture), string.Join(",", LayoutGrid.RowDefinitions.Select(row => row.ActualHeight.ToString("R", System.Globalization.CultureInfo.InvariantCulture))));
    }

    private Rect? GetPlacementGeometry(FramePlacement placement)
    {
        if (LayoutGrid.ActualWidth <= 0 || LayoutGrid.ColumnDefinitions.Count == 0 || LayoutGrid.RowDefinitions.Count == 0 || placement.Column < 0 || placement.Row < 0 || placement.ColumnSpan <= 0 || placement.RowSpan <= 0 || placement.Column >= LayoutGrid.ColumnDefinitions.Count || placement.Row >= LayoutGrid.RowDefinitions.Count || placement.Column + placement.ColumnSpan > LayoutGrid.ColumnDefinitions.Count || placement.Row + placement.RowSpan > LayoutGrid.RowDefinitions.Count) return null;
        var columnWidth = LayoutGrid.ActualWidth / LayoutGrid.ColumnDefinitions.Count;
        var x = placement.Column * columnWidth;
        var y = 0d;
        for (var i = 0; i < placement.Row && i < LayoutGrid.RowDefinitions.Count; i++) y += LayoutGrid.RowDefinitions[i].ActualHeight;
        var h = 0d;
        for (var i = placement.Row; i < placement.Row + placement.RowSpan && i < LayoutGrid.RowDefinitions.Count; i++) h += LayoutGrid.RowDefinitions[i].ActualHeight;
        var width = columnWidth * placement.ColumnSpan;
        if (!double.IsFinite(x) || !double.IsFinite(y) || !double.IsFinite(width) || !double.IsFinite(h) || width <= 0 || h <= 0) return null;
        return new Rect(x, y, width, h);
    }

    private void EnsureEditDestinationRow()
    {
        if (!IsLayoutEditMode || _workspace is null) return;
        var occupiedExtent = _workspace.Placements.Count == 0 ? 0 : _workspace.Placements.Max(p => p.Row + p.RowSpan);
        if (occupiedExtent < WorkbenchLayoutValidator.MaximumRowCount && LayoutGrid.RowDefinitions.Count <= occupiedExtent)
            LayoutGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(120) });
    }

    private void ConfigureEditRows(bool enabled)
    {
        foreach (var row in LayoutGrid.RowDefinitions)
        {
            // Editing and locked mode intentionally share the same row policy.  A
            // minimum preserves vacant destination rows, while Auto lets the
            // largest frame content remain usable and the outer ScrollViewer
            // handle a taller workbench when necessary.
            row.Height = GridLength.Auto;
            row.MinHeight = WorkbenchMinimumRowHeight;
        }
    }

    private static RowDefinition CreateWorkbenchRowDefinition()
        => new() { Height = GridLength.Auto, MinHeight = WorkbenchMinimumRowHeight };

    public bool TryMapDrag(string frameId, double horizontalChange, double verticalChange, out int column, out int row)
    {
        if (!_frames.TryGetValue(frameId, out var frame)) { column = row = -1; return false; }
        var point = frame.TranslatePoint(new Point(horizontalChange, verticalChange), LayoutGrid);
        return TryMapHostPoint(point, out column, out row);
    }

    public bool TryMapHostPoint(Point point, out int column, out int row)
    {
        column = row = -1;
        if (_workspace is null || LayoutGrid.ColumnDefinitions.Count == 0 || LayoutGrid.ActualWidth <= 0 || LayoutGrid.ActualHeight <= 0) return false;
        if (point.X < 0 || point.Y < 0 || point.X >= LayoutGrid.ActualWidth || point.Y >= LayoutGrid.ActualHeight) return false;
        var columnWidth = LayoutGrid.ActualWidth / LayoutGrid.ColumnDefinitions.Count;
        if (columnWidth <= 0) return false;
        column = (int)(point.X / columnWidth);
        var y = 0d;
        for (var index = 0; index < LayoutGrid.RowDefinitions.Count; index++)
        {
            var height = LayoutGrid.RowDefinitions[index].ActualHeight;
            if (height > 0 && point.Y < y + height) { row = index; return true; }
            y += height;
        }
        column = row = -1;
        return false;
    }

    private void OnFrameHeaderDragDelta(object? sender, FrameDragDeltaEventArgs args)
    {
        if (IsLayoutEditMode) FrameDragDelta?.Invoke(this, args);
    }

    private void OnFrameHeaderDragStarted(object? sender, EventArgs args)
    {
        if (!IsLayoutEditMode || sender is not WorkbenchFrame frame || _workspace is null) return;
        _activeDragFrameId = frame.FrameId;
        _dragStartPlacements = _workspace.Placements.ToArray();
        FrameDragStarted?.Invoke(this, new FrameDragLifecycleEventArgs(frame.FrameId));
    }

    private void OnFrameHeaderDragCompleted(object? sender, EventArgs args)
    {
        if (_activeDragFrameId is null) return;
        var id = _activeDragFrameId;
        _activeDragFrameId = null;
        FrameDragCompleted?.Invoke(this, new FrameDragLifecycleEventArgs(id));
    }

    private void OnFrameHeaderDragCancelled(object? sender, EventArgs args)
    {
        if (_activeDragFrameId is null) return;
        var id = _activeDragFrameId;
        _activeDragFrameId = null;
        FrameDragCancelled?.Invoke(this, new FrameDragLifecycleEventArgs(id));
    }

    private void OnFrameResizeStarted(object? sender, EventArgs args)
    {
        if (!IsLayoutEditMode || sender is not WorkbenchFrame frame) return;
        BeginPointerResize(frame.FrameId);
        ResizeStarted?.Invoke(this, new FrameDragLifecycleEventArgs(frame.FrameId));
    }

    private void OnFrameResizeDelta(object? sender, FrameResizeEventArgs args)
    {
        if (IsLayoutEditMode) ResizeDelta?.Invoke(this, args);
    }

    private void OnFrameResizeCompleted(object? sender, EventArgs args)
    {
        if (sender is WorkbenchFrame frame) { ResizeCompleted?.Invoke(this, new FrameDragLifecycleEventArgs(frame.FrameId)); EndPointerResize(); }
    }

    private void OnFrameResizeCancelled(object? sender, EventArgs args)
    {
        if (sender is WorkbenchFrame frame) { ResizeCancelled?.Invoke(this, new FrameDragLifecycleEventArgs(frame.FrameId)); EndPointerResize(); }
    }

    private void OnFrameRemoveRequested(object? sender, EventArgs args)
    {
        if (sender is WorkbenchFrame frame && IsLayoutEditMode)
            FrameRemoveRequested?.Invoke(this, new FrameDragLifecycleEventArgs(frame.FrameId));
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

public sealed class WidgetDropEventArgs(string frameId, Point pointer) : EventArgs
{
    public string FrameId { get; } = frameId;
    public Point Pointer { get; } = pointer;
    public bool IsValid { get; set; }
}
