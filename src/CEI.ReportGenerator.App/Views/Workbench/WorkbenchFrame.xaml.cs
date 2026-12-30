using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows;
using System.Windows.Media;

namespace CEI.ReportGenerator.App.Views.Workbench;

public partial class WorkbenchFrame : UserControl
{
    private readonly Brush? _normalBorderBrush;
    public WorkbenchFrame(string frameId, string displayTitle, UIElement? content)
    {
        InitializeComponent();
        _normalBorderBrush = FrameBorder.BorderBrush;
        FrameId = frameId;
        TitleText.Text = displayTitle;
        ContentPresenter.Content = content;
        HeaderThumb.DragStarted += (_, _) => HeaderDragStarted?.Invoke(this, EventArgs.Empty);
        HeaderThumb.DragDelta += (_, args) => HeaderDragDelta?.Invoke(this, new FrameDragDeltaEventArgs(FrameId, args.HorizontalChange, args.VerticalChange));
        HeaderThumb.DragCompleted += (_, args) =>
        {
            if (args.Canceled) HeaderDragCancelled?.Invoke(this, EventArgs.Empty);
            else HeaderDragCompleted?.Invoke(this, EventArgs.Empty);
        };
        ResizeThumb.DragStarted += (_, _) => ResizeStarted?.Invoke(this, EventArgs.Empty);
        ResizeThumb.DragDelta += (_, args) => ResizeDelta?.Invoke(this, new FrameResizeEventArgs(FrameId, args.HorizontalChange, args.VerticalChange));
        ResizeThumb.DragCompleted += (_, args) =>
        {
            if (args.Canceled) ResizeCancelled?.Invoke(this, EventArgs.Empty);
            else ResizeCompleted?.Invoke(this, EventArgs.Empty);
        };
    }

    public string FrameId { get; }
    public string VisibleTitle => TitleText.Text;
    public bool IsStoreControlVisible => RemoveButton.Visibility == Visibility.Visible;

    public UIElement? ContentInstance => ContentPresenter.Content as UIElement;

    public event EventHandler<FrameDragDeltaEventArgs>? HeaderDragDelta;
    public event EventHandler? HeaderDragStarted;
    public event EventHandler? HeaderDragCompleted;
    public event EventHandler? HeaderDragCancelled;
    public event EventHandler? ResizeStarted;
    public event EventHandler<FrameResizeEventArgs>? ResizeDelta;
    public event EventHandler? ResizeCompleted;
    public event EventHandler? ResizeCancelled;
    public event EventHandler? RemoveRequested;

    public void SetEditVisuals(bool editing, bool canStore = true)
    {
        DragGrip.Visibility = editing ? Visibility.Visible : Visibility.Collapsed;
        RemoveButton.Visibility = editing && canStore ? Visibility.Visible : Visibility.Collapsed;
        HeaderThumb.IsHitTestVisible = editing;
        ResizeThumb.Visibility = editing ? Visibility.Visible : Visibility.Collapsed;
        FrameBorder.BorderBrush = editing ? (Brush)FindResource("EditFrameBorderBrush") : _normalBorderBrush;
        FrameBorder.BorderThickness = editing ? new Thickness(2) : new Thickness(1);
    }

    public void SetSelected(bool selected)
    {
        if (!selected) { SetEditVisuals(ResizeThumb.Visibility == Visibility.Visible); return; }
        FrameBorder.BorderBrush = (Brush)FindResource("EditSelectedBorderBrush");
        FrameBorder.BorderThickness = new Thickness(3);
    }

    public void UpdateContent(UIElement? content)
    {
        ContentPresenter.Content = content;
    }

    private void RemoveButton_Click(object sender, RoutedEventArgs e)
        => RemoveRequested?.Invoke(this, EventArgs.Empty);
}

public sealed class FrameDragDeltaEventArgs(string frameId, double horizontalChange, double verticalChange) : EventArgs
{
    public string FrameId { get; } = frameId;
    public double HorizontalChange { get; } = horizontalChange;
    public double VerticalChange { get; } = verticalChange;
}

public sealed class FrameDragLifecycleEventArgs(string frameId) : EventArgs
{
    public string FrameId { get; } = frameId;
}

public sealed class FrameResizeEventArgs(string frameId, double horizontalChange, double verticalChange) : EventArgs
{
    public string FrameId { get; } = frameId;
    public double HorizontalChange { get; } = horizontalChange;
    public double VerticalChange { get; } = verticalChange;
}
