namespace CEI.ReportGenerator.App.Views.Workbench.Models;

public static class OverviewWorkspaceDefinition
{
    public const string WorkspaceId = "overview";
    public const string RecentProjectsFrameId = "overview.recentProjects";
    public const string RecentReportsFrameId = "overview.recentReports";
    public const string QuickActionsFrameId = "overview.quickActions";

    public static WorkspaceDefinition Create()
    {
        var frames = new[]
        {
            new FrameDefinition(RecentProjectsFrameId, "Recent Projects", 6, 1, new FramePlacement(RecentProjectsFrameId, 0, 0, 6, 1)),
            new FrameDefinition(RecentReportsFrameId, "Recent Reports", 6, 1, new FramePlacement(RecentReportsFrameId, 6, 0, 6, 1)),
            new FrameDefinition(QuickActionsFrameId, "Quick Actions", 12, 1, new FramePlacement(QuickActionsFrameId, 0, 1, 12, 1))
        };
        return new WorkspaceDefinition(WorkspaceId, frames, frames.Select(frame => frame.DefaultPlacement).ToArray());
    }
}
