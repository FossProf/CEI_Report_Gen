namespace CEI.ReportGenerator.App.Views.Workbench.Models;

public sealed class WorkbenchWidgetRegistry
{
    private readonly IReadOnlyList<FrameDefinition> _definitions;

    public WorkbenchWidgetRegistry(IReadOnlyList<FrameDefinition> definitions)
    {
        _definitions = Array.AsReadOnly((definitions ?? throw new ArgumentNullException(nameof(definitions))).ToArray());
        if (_definitions.Count != _definitions.Select(item => item.FrameId).Distinct(StringComparer.Ordinal).Count())
            throw new ArgumentException("Widget identifiers must be unique.", nameof(definitions));
    }

    public IReadOnlyList<FrameDefinition> Definitions => _definitions;

    public IReadOnlyList<FrameDefinition> CompatibleWith(string workspaceId)
        => string.Equals(workspaceId, OverviewWorkspaceDefinition.WorkspaceId, StringComparison.Ordinal)
            ? _definitions
            : Array.Empty<FrameDefinition>();

    public FrameDefinition Get(string frameId)
        => _definitions.FirstOrDefault(item => string.Equals(item.FrameId, frameId, StringComparison.Ordinal))
            ?? throw new KeyNotFoundException($"Unknown widget identity '{frameId}'.");

    public bool TryGet(string frameId, out FrameDefinition definition)
    {
        definition = _definitions.FirstOrDefault(item => string.Equals(item.FrameId, frameId, StringComparison.Ordinal))!;
        return definition is not null;
    }
}
