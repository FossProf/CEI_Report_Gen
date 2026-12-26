using System.Text.Json;
using CEI.ReportGenerator.Core.Services;

internal static class RecentProjectStoreChecks
{
    public static void Run(string workspace)
    {
        var root = Directory.CreateDirectory(Path.Combine(workspace, "recent-project-store-tests")).FullName;
        var a = Path.Combine(root, "workspace-a");
        var b = Path.Combine(root, "workspace-b");
        Directory.CreateDirectory(a); Directory.CreateDirectory(b);
        var aFile = Path.Combine(a, "recent.json");
        var bFile = Path.Combine(b, "recent.json");
        var aProject = CreateProject(a, "Alpha");
        var bProject = CreateProject(b, "Beta");
        var unrelated = Path.Combine(root, "sentinel.txt"); File.WriteAllText(unrelated, "sentinel");

        Assert(RecentProjectStore.LoadAt(aFile).Count == 0, "missing recent-project file loads empty");
        File.WriteAllText(aFile, string.Empty); Assert(RecentProjectStore.LoadAt(aFile).Count == 0, "empty recent-project file loads empty");
        File.WriteAllText(aFile, "{ malformed"); Assert(RecentProjectStore.LoadAt(aFile).Count == 0, "malformed recent-project JSON loads empty");
        File.WriteAllText(aFile, "[]"); Assert(RecentProjectStore.LoadAt(aFile).Count == 0, "valid empty recent-project collection loads empty");

        var seeded = new[]
        {
            new RecentProjectEntry { Name = "Old", FolderPath = aProject, LastOpenedUtc = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
            new RecentProjectEntry { Name = "Missing", FolderPath = Path.Combine(root, "missing-project"), LastOpenedUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
            new RecentProjectEntry { Name = "New", FolderPath = bProject, LastOpenedUtc = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc) }
        };
        File.WriteAllText(aFile, JsonSerializer.Serialize(seeded));
        var loaded = RecentProjectStore.LoadAt(aFile);
        Assert(loaded.Count == 2 && loaded[0].Name == "New" && loaded[1].Name == "Old", "load orders valid entries newest first and prunes missing projects");
        Assert(JsonSerializer.Deserialize<List<RecentProjectEntry>>(File.ReadAllText(aFile))?.Count == 2, "pruning persists the valid collection");

        RecentProjectStore.RecordAt(aFile, "Alpha Updated", aProject, 10);
        var replaced = RecentProjectStore.LoadAt(aFile);
        Assert(replaced.Count == 2 && replaced[0].Name == "Alpha Updated" && string.Equals(replaced[0].FolderPath, aProject, StringComparison.OrdinalIgnoreCase), "record replaces duplicate path and moves it to most recent");
        RecentProjectStore.RecordAt(aFile, "Case Duplicate", aProject.ToUpperInvariant(), 10);
        Assert(RecentProjectStore.LoadAt(aFile).Count == 2, "duplicate elimination is case-insensitive");

        for (var i = 0; i < 30; i++)
        {
            var project = CreateProject(root, $"Retained-{i}");
            RecentProjectStore.RecordAt(aFile, $"Retained-{i}", project, 25);
        }
        Assert(RecentProjectStore.LoadAt(aFile, 100).Count == 25, "retention clamps requested load limit to the existing maximum of 25");
        RecentProjectStore.RecordAt(aFile, "Boundary", aProject, 1);
        Assert(RecentProjectStore.LoadAt(aFile).Count == 1, "record retention honors the minimum requested boundary");
        RecentProjectStore.RemoveAt(aFile, aProject); Assert(RecentProjectStore.LoadAt(aFile).Count == 0, "remove deletes an existing entry");
        RecentProjectStore.RemoveAt(aFile, Path.Combine(root, "not-present")); Assert(RecentProjectStore.LoadAt(aFile).Count == 0, "remove of a nonexistent entry preserves the collection");

        RecentProjectStore.RecordAt(aFile, "Only A", aProject); RecentProjectStore.RecordAt(bFile, "Only B", bProject);
        Assert(RecentProjectStore.LoadAt(aFile).Single().Name == "Only A" && RecentProjectStore.LoadAt(bFile).Single().Name == "Only B", "independent storage paths remain isolated");
        RecentProjectStore.RemoveAt(aFile, aProject);
        Assert(RecentProjectStore.LoadAt(bFile).Single().Name == "Only B" && File.ReadAllText(unrelated) == "sentinel", "nested remove preserves the other store and unrelated sentinel");

        var failureObserved = false;
        try { RecentProjectStore.RecordAt(root, "Invalid", aProject); } catch (Exception) { failureObserved = true; }
        Assert(failureObserved, "invalid persistence destination preserves the existing exception behavior");
    }

    private static string CreateProject(string root, string name)
    {
        var path = Directory.CreateDirectory(Path.Combine(root, name)).FullName;
        File.WriteAllText(Path.Combine(path, "project.json"), "{}");
        return path;
    }

    private static void Assert(bool condition, string message) => CompatibilityChecks.Assert(condition, message);
}
