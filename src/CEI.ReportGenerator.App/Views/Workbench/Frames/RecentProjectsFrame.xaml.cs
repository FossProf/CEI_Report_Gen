using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CEI.ReportGenerator.Core.Models;
using CEI.ReportGenerator.Core.Services;

namespace CEI.ReportGenerator.App.Views.Workbench.Frames;

public partial class RecentProjectsFrame : UserControl
{
    public RecentProjectsFrame()
    {
        InitializeComponent();
    }

    public event EventHandler<RecentProjectEntry>? ProjectOpenRequested;
    public event EventHandler<RecentProjectEntry>? ProjectRemoveRequested;

    public void SetItems(IEnumerable<RecentProjectEntry> items)
    {
        var values = items.ToList();
        ProjectList.ItemsSource = values;
        ProjectList.Visibility = values.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        EmptyText.Visibility = values.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ProjectList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ProjectList.SelectedItem is RecentProjectEntry entry)
        {
            ProjectOpenRequested?.Invoke(this, entry);
        }
    }

    private void RemoveRecentItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: RecentProjectEntry entry })
        {
            ProjectRemoveRequested?.Invoke(this, entry);
        }
    }
}
