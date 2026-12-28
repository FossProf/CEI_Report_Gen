using System.Windows;
using System.Windows.Controls;
using CEI.ReportGenerator.App.Views.Workbench.Models;

namespace CEI.ReportGenerator.App.Views.Workbench;

public partial class WorkbenchHost : UserControl
{
    public WorkbenchHost()
    {
        InitializeComponent();
    }

    public void ApplyLayout(WorkspaceDefinition workspace, IReadOnlyDictionary<string, UIElement> contentByFrameId)
    {
        LayoutGrid.Children.Clear();
        LayoutGrid.ColumnDefinitions.Clear();
        LayoutGrid.RowDefinitions.Clear();

        var definitions = workspace.Frames
            .GroupBy(frame => frame.FrameId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        var placements = WorkbenchLayoutValidator.ResolveOrDefault(workspace);
        var rowCount = placements.Count == 0 ? 1 : placements.Max(placement => placement.Row + placement.RowSpan);

        for (var column = 0; column < workspace.ColumnCount; column++)
        {
            LayoutGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }

        for (var row = 0; row < rowCount; row++)
        {
            LayoutGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        }

        foreach (var placement in placements)
        {
            if (!definitions.TryGetValue(placement.FrameId, out var definition) ||
                !contentByFrameId.TryGetValue(placement.FrameId, out var content))
            {
                continue;
            }

            var frame = new WorkbenchFrame(definition.FrameId, definition.DisplayTitle, content)
            {
                Margin = new Thickness(placement.Column == 0 ? 0 : 6, 0, 6, 12)
            };
            Grid.SetColumn(frame, placement.Column);
            Grid.SetRow(frame, placement.Row);
            Grid.SetColumnSpan(frame, placement.ColumnSpan);
            Grid.SetRowSpan(frame, placement.RowSpan);
            LayoutGrid.Children.Add(frame);
        }
    }
}
