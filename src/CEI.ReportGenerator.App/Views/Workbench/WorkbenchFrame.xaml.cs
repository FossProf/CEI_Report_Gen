using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows;

namespace CEI.ReportGenerator.App.Views.Workbench;

public partial class WorkbenchFrame : UserControl
{
    public WorkbenchFrame(string frameId, string displayTitle, UIElement? content)
    {
        InitializeComponent();
        FrameId = frameId;
        TitleText.Text = displayTitle;
        ContentPresenter.Content = content;
        HeaderThumb.DragDelta += (_, args) => HeaderDragDelta?.Invoke(this, new FrameDragDeltaEventArgs(FrameId, args.HorizontalChange, args.VerticalChange));
    }

    public string FrameId { get; }

    public UIElement? ContentInstance => ContentPresenter.Content as UIElement;

    public event EventHandler<FrameDragDeltaEventArgs>? HeaderDragDelta;

    public void UpdateContent(UIElement? content)
    {
        ContentPresenter.Content = content;
    }
}

public sealed class FrameDragDeltaEventArgs(string frameId, double horizontalChange, double verticalChange) : EventArgs
{
    public string FrameId { get; } = frameId;
    public double HorizontalChange { get; } = horizontalChange;
    public double VerticalChange { get; } = verticalChange;
}
