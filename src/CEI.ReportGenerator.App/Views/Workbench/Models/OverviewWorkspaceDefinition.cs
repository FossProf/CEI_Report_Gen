namespace CEI.ReportGenerator.App.Views.Workbench.Models;

public static class OverviewWorkspaceDefinition
{
    public const string WorkspaceId = "overview";
    public const string RecentProjectsFrameId = "overview.recentProjects";
    public const string RecentReportsFrameId = "overview.recentReports";
    public const string QuickActionsFrameId = "overview.quickActions";

    public static WorkbenchWidgetRegistry Registry { get; } = new(CreateFrames());

    public static WorkspaceDefinition Create()
    {
        var frames = Registry.Definitions;
        return new WorkspaceDefinition(WorkspaceId, frames, frames.Select(frame => frame.DefaultPlacement).ToArray());
    }

    private static IReadOnlyList<FrameDefinition> CreateFrames()
    {
        return new[]
        {
            new FrameDefinition(RecentProjectsFrameId, "Recent Projects", 3, 1, new FramePlacement(RecentProjectsFrameId, 0, 0, 6, 1), false),
            new FrameDefinition(RecentReportsFrameId, "Recent Reports", 3, 1, new FramePlacement(RecentReportsFrameId, 6, 0, 6, 1), false),
            new FrameDefinition(QuickActionsFrameId, "Quick Actions", 6, 1, new FramePlacement(QuickActionsFrameId, 0, 1, 12, 1), false)
        };
    }
}
