using CEI.ReportGenerator.App.Views.Workbench.Models;
using static CompatibilityChecks;

internal static class WorkbenchLayoutChecks
{
    public static void Run()
    {
        Console.WriteLine("\n== Workbench layout validation ==");
        var definitions = new[]
        {
            new FrameDefinition("overview.recentProjects", "Recent Projects", 6, 1, new FramePlacement("overview.recentProjects", 0, 0, 6, 1)),
            new FrameDefinition("overview.recentReports", "Recent Reports", 6, 1, new FramePlacement("overview.recentReports", 6, 0, 6, 1)),
            new FrameDefinition("overview.quickActions", "Quick Actions", 12, 1, new FramePlacement("overview.quickActions", 0, 1, 12, 1))
        };
        var valid = new WorkspaceDefinition("overview", definitions, definitions.Select(frame => frame.DefaultPlacement).ToArray());
        Assert(WorkbenchLayoutValidator.Validate(valid).IsValid, "default Overview layout is valid");
        Assert(definitions.Select(frame => frame.FrameId).SequenceEqual(new[] { "overview.recentProjects", "overview.recentReports", "overview.quickActions" }), "built-in frame identifiers are stable");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition("overview", definitions.Concat(new[] { definitions[0] }).ToArray(), valid.Placements)).IsValid, "duplicate frame identifiers are rejected");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition("overview", definitions, new[] { new FramePlacement("overview.unknown", 0, 0, 1, 1) })).IsValid, "unknown frame identifiers are rejected");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition("overview", definitions, new[] { new FramePlacement(definitions[0].FrameId, -1, 0, 6, 1) })).IsValid, "negative columns are rejected");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition("overview", definitions, new[] { new FramePlacement(definitions[0].FrameId, 0, -1, 6, 1) })).IsValid, "negative rows are rejected");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition("overview", definitions, new[] { new FramePlacement(definitions[0].FrameId, 0, 0, 0, 1) })).IsValid, "zero column spans are rejected");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition("overview", definitions, new[] { new FramePlacement(definitions[0].FrameId, 0, 0, 6, 0) })).IsValid, "zero row spans are rejected");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition("overview", definitions, new[] { new FramePlacement(definitions[0].FrameId, 8, 0, 6, 1) })).IsValid, "column boundaries are rejected");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition("overview", definitions, new[] { new FramePlacement(definitions[0].FrameId, 0, 0, 1, 1) })).IsValid, "minimum spans are enforced");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition("overview", definitions, new[] { new FramePlacement(definitions[0].FrameId, 0, 0, 6, 1), new FramePlacement(definitions[1].FrameId, 5, 0, 6, 1) })).IsValid, "overlapping placements are rejected");
        Assert(WorkbenchLayoutValidator.Validate(new WorkspaceDefinition("overview", definitions, new[] { new FramePlacement(definitions[0].FrameId, 0, 0, 6, 1), new FramePlacement(definitions[1].FrameId, 6, 0, 6, 1) })).IsValid, "adjacent placements are accepted");
        Assert(WorkbenchLayoutValidator.Validate(new WorkspaceDefinition("overview", definitions, new[] { new FramePlacement(definitions[2].FrameId, 0, 1, 12, 1) })).IsValid, "full-width placements are accepted");
        var recovered = WorkbenchLayoutValidator.ResolveOrDefault(new WorkspaceDefinition("overview", definitions, new[] { new FramePlacement(definitions[0].FrameId, 0, 0, 6, 1), new FramePlacement(definitions[1].FrameId, 5, 0, 6, 1) }));
        Assert(recovered.SequenceEqual(definitions.Select(frame => frame.DefaultPlacement)), "invalid layouts recover to the deterministic default");
    }
}
