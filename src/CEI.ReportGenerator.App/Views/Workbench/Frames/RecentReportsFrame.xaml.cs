using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CEI.ReportGenerator.App.Views.Workbench.Models;

namespace CEI.ReportGenerator.App.Views.Workbench.Frames;

public partial class RecentReportsFrame : UserControl
{
    public RecentReportsFrame()
    {
        InitializeComponent();
    }

    public event EventHandler<OverviewReportItem>? ReportOpenRequested;

    public void SetItems(IEnumerable<OverviewReportItem> items)
    {
        var values = items.ToList();
        ReportList.ItemsSource = values;
        ReportList.Visibility = values.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        EmptyText.Visibility = values.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ReportList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ReportList.SelectedItem is OverviewReportItem item)
        {
            ReportOpenRequested?.Invoke(this, item);
        }
    }
}
