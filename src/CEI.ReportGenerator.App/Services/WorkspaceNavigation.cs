namespace CEI.ReportGenerator.App.Services;

public sealed record WorkspaceDefinition(string Id, string DisplayName, bool IsReserved);

public static class WorkspaceRegistry
{
    public static IReadOnlyList<WorkspaceDefinition> CreateDefault()
        =>
        [
            new("overview", "Overview", false),
            new("reports", "Reports", true),
            new("fieldNotes", "Field Notes", true),
            new("documents", "Documents", true),
            new("tools", "Tools", true)
        ];
}

public sealed class WorkspaceNavigator
{
    private readonly IReadOnlyDictionary<string, WorkspaceDefinition> _definitions;
    private readonly IReadOnlyList<WorkspaceDefinition> _orderedDefinitions;

    public WorkspaceNavigator(IEnumerable<WorkspaceDefinition> definitions)
    {
        var values = definitions.ToArray();
        if (values.Length == 0 || values.Any(value => string.IsNullOrWhiteSpace(value.Id)) ||
            values.Select(value => value.Id).Distinct(StringComparer.Ordinal).Count() != values.Length)
        {
            throw new ArgumentException("Workspace identities must be non-empty and unique.", nameof(definitions));
        }

        _definitions = values.ToDictionary(value => value.Id, StringComparer.Ordinal);
        _orderedDefinitions = values;
        ActiveWorkspaceId = values[0].Id;
    }

    public string ActiveWorkspaceId { get; private set; }

    public IReadOnlyList<WorkspaceDefinition> Definitions => _orderedDefinitions;

    public bool Activate(string workspaceId)
    {
        if (!_definitions.ContainsKey(workspaceId)) return false;
        ActiveWorkspaceId = workspaceId;
        return true;
    }
}
