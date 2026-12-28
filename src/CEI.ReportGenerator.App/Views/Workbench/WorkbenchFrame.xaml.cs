using System.Windows;
using System.Windows.Controls;

namespace CEI.ReportGenerator.App.Views.Workbench;

public partial class WorkbenchFrame : UserControl
{
    public WorkbenchFrame(string frameId, string displayTitle, UIElement? content)
    {
        InitializeComponent();
        FrameId = frameId;
        TitleText.Text = displayTitle;
        ContentPresenter.Content = content;
    }

    public string FrameId { get; }

    public UIElement? ContentInstance => ContentPresenter.Content as UIElement;

    public void UpdateContent(UIElement? content)
    {
        ContentPresenter.Content = content;
    }
}
