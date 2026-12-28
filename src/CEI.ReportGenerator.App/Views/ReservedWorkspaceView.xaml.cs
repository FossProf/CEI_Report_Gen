using System.Windows.Controls;

namespace CEI.ReportGenerator.App.Views;

public partial class ReservedWorkspaceView : UserControl
{
    public ReservedWorkspaceView(string displayName)
    {
        InitializeComponent();
        WorkspaceTitle.Text = displayName;
    }
}
