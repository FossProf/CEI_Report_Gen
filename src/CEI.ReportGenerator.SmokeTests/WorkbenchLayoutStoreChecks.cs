using System.Text.Json;
using CEI.ReportGenerator.App.Views.Workbench.Models;
using static CompatibilityChecks;

internal static class WorkbenchLayoutStoreChecks
{
    public static void Run(string workspaceRoot)
    {
        Console.WriteLine("\n== Persistent workbench layout storage ==");
        var root = Path.Combine(workspaceRoot, "workbench-layout-tests");
        Directory.CreateDirectory(root);
        var workspace = OverviewWorkspaceDefinition.Create();
        var path = Path.Combine(root, "workbench-layout.json");
        var store = new WorkbenchLayoutStore(path);

        Assert(store.FilePath == path, "layout store accepts an isolated test path");
        Assert(!store.TryLoad(workspace, out _, out var missingDiagnostic) && missingDiagnostic.Contains("default", StringComparison.OrdinalIgnoreCase),
            "missing layout falls back to the verified default");

        var active = new[]
        {
            new FramePlacement(OverviewWorkspaceDefinition.RecentProjectsFrameId, 0, 2, 6, 1),
            new FramePlacement(OverviewWorkspaceDefinition.RecentReportsFrameId, 6, 2, 6, 1)
        };
        var storedQuickActions = workspace.Frames.Single(frame => frame.FrameId == OverviewWorkspaceDefinition.QuickActionsFrameId).DefaultPlacement;
        var snapshot = new WorkbenchLayoutSnapshot(
            WorkbenchLayoutStore.CurrentSchemaVersion,
            workspace.WorkspaceId,
            active,
            new Dictionary<string, FramePlacement>(StringComparer.Ordinal)
            {
                [storedQuickActions.FrameId] = storedQuickActions
            });
        store.Save(snapshot, workspace);
        var firstBytes = File.ReadAllBytes(path);
        Assert(firstBytes.Length > 0 && File.Exists(path), "valid layout save publishes a JSON file");
        Assert(store.TryLoad(workspace, out var loaded, out var loadedDiagnostic) && loadedDiagnostic.Contains("restored", StringComparison.OrdinalIgnoreCase),
            "saved layout loads successfully");
        Assert(loaded.ActivePlacements.SequenceEqual(active), "active placements round-trip");
        Assert(loaded.StoredPlacements.Count == 1 && loaded.StoredPlacements[storedQuickActions.FrameId] == storedQuickActions,
            "stored widget identity and recall placement round-trip");

        var session = new LayoutEditSession(workspace);
        Assert(session.RestoreApplied(loaded), "layout session restores a validated persisted snapshot");
        Assert(session.AppliedPlacements.SequenceEqual(active) && session.StoredFrameIds.SequenceEqual(new[] { storedQuickActions.FrameId }),
            "restored session preserves active and stored membership");
        Assert(session.TryGetRecallPlacement(storedQuickActions.FrameId, out var recalled) && recalled == storedQuickActions,
            "restored stored widget retains its recall preference");

        var empty = new WorkbenchLayoutSnapshot(
            WorkbenchLayoutStore.CurrentSchemaVersion,
            workspace.WorkspaceId,
            Array.Empty<FramePlacement>(),
            workspace.Frames.ToDictionary(frame => frame.FrameId, frame => frame.DefaultPlacement, StringComparer.Ordinal));
        store.Save(empty, workspace);
        Assert(store.TryLoad(workspace, out var emptyLoaded, out _) && emptyLoaded.ActivePlacements.Count == 0 && emptyLoaded.StoredPlacements.Count == 3,
            "zero-active workspace round-trips distinctly from missing storage");

        File.WriteAllText(path, "{ malformed json");
        var malformedBytes = File.ReadAllBytes(path);
        Assert(!store.TryLoad(workspace, out _, out var malformedDiagnostic) && malformedDiagnostic.Contains("not restored", StringComparison.OrdinalIgnoreCase),
            "malformed JSON falls back without preventing startup");
        Assert(File.ReadAllBytes(path).SequenceEqual(malformedBytes), "malformed layout is preserved for diagnosis");

        File.WriteAllText(path, "{\"schemaVersion\":1,\"workspaceId\":\"overview\",\"activePlacements\":[null],\"storedPlacements\":{}}");
        Assert(!store.TryLoad(workspace, out _, out var nullActiveDiagnostic) && nullActiveDiagnostic.Contains("null", StringComparison.OrdinalIgnoreCase),
            "null active placement entries are rejected safely");
        File.WriteAllText(path, "{\"schemaVersion\":1,\"workspaceId\":\"overview\",\"activePlacements\":[],\"storedPlacements\":{\"overview.quickActions\":null}}");
        Assert(!store.TryLoad(workspace, out _, out var nullStoredDiagnostic) && nullStoredDiagnostic.Contains("null", StringComparison.OrdinalIgnoreCase),
            "null stored placement values are rejected safely");
        File.WriteAllText(path, "{\"schemaVersion\":1,\"workspaceId\":\"overview\",\"activePlacements\":[],\"storedPlacements\":{\"overview.quickActions\":{\"frameId\":\"overview.quickActions\",\"column\":0,\"row\":1,\"columnSpan\":12,\"rowSpan\":1},\"overview.quickActions\":{\"frameId\":\"overview.quickActions\",\"column\":0,\"row\":1,\"columnSpan\":12,\"rowSpan\":1}}}");
        Assert(!store.TryLoad(workspace, out _, out var duplicateDiagnostic) && duplicateDiagnostic.Contains("more than once", StringComparison.OrdinalIgnoreCase),
            "duplicate serialized stored-widget keys are rejected safely");

        var invalidBytes = File.ReadAllBytes(path);
        Assert(store.TryLoad(workspace, out _, out _) == false, "invalid layout remains rejected before replacement");
        store.Save(snapshot, workspace);
        Assert(store.LastRecoveryBackupPath is not null && File.Exists(store.LastRecoveryBackupPath),
            "successful replacement creates a recovery backup after invalid startup data");
        Assert(File.ReadAllBytes(store.LastRecoveryBackupPath!).SequenceEqual(invalidBytes),
            "recovery backup preserves the invalid source bytes");

        File.WriteAllText(path, JsonSerializer.Serialize(snapshot with { SchemaVersion = WorkbenchLayoutStore.CurrentSchemaVersion + 1 }));
        Assert(!store.TryLoad(workspace, out _, out var versionDiagnostic) && versionDiagnostic.Contains("unsupported", StringComparison.OrdinalIgnoreCase),
            "unsupported schema versions fail safely");
        store.Save(snapshot, workspace);
        Assert(store.LastRecoveryBackupPath is not null && File.Exists(store.LastRecoveryBackupPath),
            "unsupported layout is backed up before a valid replacement");

        var invalid = snapshot with
        {
            ActivePlacements = new[]
            {
                active[0],
                active[1] with { Column = 0 }
            }
        };
        Assert(!WorkbenchLayoutStore.ValidateSnapshot(invalid, workspace).IsValid, "overlapping active placements are rejected");
        var activeAndStored = snapshot with
        {
            StoredPlacements = new Dictionary<string, FramePlacement>(StringComparer.Ordinal)
            {
                [active[0].FrameId] = active[0]
            }
        };
        Assert(!WorkbenchLayoutStore.ValidateSnapshot(activeAndStored, workspace).IsValid, "active and stored duplicate membership is rejected");
        var unknownStored = snapshot with
        {
            StoredPlacements = new Dictionary<string, FramePlacement>(StringComparer.Ordinal)
            {
                ["unknown.widget"] = new FramePlacement("unknown.widget", 0, 0, 3, 1)
            }
        };
        Assert(!WorkbenchLayoutStore.ValidateSnapshot(unknownStored, workspace).IsValid, "unknown stored widget identities are rejected");
        var mismatchedStored = snapshot with
        {
            StoredPlacements = new Dictionary<string, FramePlacement>(StringComparer.Ordinal)
            {
                [storedQuickActions.FrameId] = storedQuickActions with { FrameId = OverviewWorkspaceDefinition.RecentProjectsFrameId }
            }
        };
        Assert(!WorkbenchLayoutStore.ValidateSnapshot(mismatchedStored, workspace).IsValid, "mismatched stored widget keys are rejected");
        var retainedOverlap = snapshot with
        {
            StoredPlacements = new Dictionary<string, FramePlacement>(StringComparer.Ordinal)
            {
                [storedQuickActions.FrameId] = storedQuickActions with { Row = active[0].Row }
            }
        };
        Assert(WorkbenchLayoutStore.ValidateSnapshot(retainedOverlap, workspace).IsValid,
            "stored recall preferences may overlap active cells without invalidating the layout");

        store.Save(snapshot, workspace);
        var beforeReplacement = File.ReadAllBytes(path);
        Assert(store.LastRecoveryBackupPath is null, "normal successful updates do not create unnecessary recovery backups");
        store.Save(snapshot with { ActivePlacements = active.Reverse().ToArray() }, workspace);
        Assert(!File.ReadAllBytes(path).SequenceEqual(beforeReplacement), "successful replacement publishes a complete new layout");

        var blockedParent = Path.Combine(root, "not-a-directory");
        File.WriteAllText(blockedParent, "protected");
        var failingStore = new WorkbenchLayoutStore(Path.Combine(blockedParent, "workbench-layout.json"));
        var failed = false;
        try { failingStore.Save(snapshot, workspace); }
        catch (Exception) { failed = true; }
        Assert(failed, "inaccessible layout storage reports a save failure");
        Assert(File.ReadAllText(blockedParent) == "protected", "failed save does not overwrite unrelated files");
    }
}
