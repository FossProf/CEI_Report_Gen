using CEI.ReportGenerator.App.Services;
using static CompatibilityChecks;

internal static class WorkspaceNavigationChecks
{
    public static void Run()
    {
        var definitions = WorkspaceRegistry.CreateDefault();
        Assert(definitions.Select(definition => definition.Id).Distinct(StringComparer.Ordinal).Count() == 5, "workspace identities are unique");
        Assert(definitions.Select(definition => definition.Id).SequenceEqual(["overview", "reports", "fieldNotes", "documents", "tools"]), "workspace identities match independent literal expectations");
        Assert(definitions.Select(definition => definition.DisplayName).SequenceEqual(["Overview", "Reports", "Field Notes", "Documents", "Tools"]), "workspace display names match the navigation contract");

        var navigator = new WorkspaceNavigator(definitions);
        Assert(navigator.ActiveWorkspaceId == "overview", "Overview is the default workspace");
        Assert(navigator.Activate("reports") && navigator.ActiveWorkspaceId == "reports", "valid workspace activation succeeds");
        Assert(!navigator.Activate("unknown") && navigator.ActiveWorkspaceId == "reports", "invalid workspace activation is rejected");
        Assert(navigator.Activate("reports") && navigator.ActiveWorkspaceId == "reports", "repeated activation preserves the active workspace");
        Assert(navigator.Activate("fieldNotes") && navigator.ActiveWorkspaceId == "fieldNotes", "registered workspaces can be switched");
        AssertThrows(() => new WorkspaceNavigator(Array.Empty<WorkspaceDefinition>()), "empty workspace definitions are rejected");
        AssertThrows(() => new WorkspaceNavigator([new WorkspaceDefinition("", "Empty", false)]), "empty workspace identifiers are rejected");
        AssertThrows(() => new WorkspaceNavigator([new WorkspaceDefinition("  ", "Whitespace", false)]), "whitespace workspace identifiers are rejected");
        AssertThrows(() => new WorkspaceNavigator([new WorkspaceDefinition("reports", "Reports", true), new WorkspaceDefinition("reports", "Duplicate", true)]), "duplicate workspace identifiers are rejected with ordinal comparison");
        Assert(navigator.Activate("overview") && navigator.ActiveWorkspaceId == "overview", "production navigator returns to the existing Overview workspace instance");
        Assert(definitions.Single(definition => definition.Id == "overview").IsReserved == false && definitions.Where(definition => definition.IsReserved).Count() == 4, "reserved workspaces are explicit placeholders");
    }

    private static void AssertThrows(Action action, string message)
    {
        var thrown = false;
        try { action(); }
        catch (ArgumentException) { thrown = true; }
        Assert(thrown, message);
    }
}
