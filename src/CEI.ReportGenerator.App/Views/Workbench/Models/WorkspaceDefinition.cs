namespace CEI.ReportGenerator.App.Views.Workbench.Models;

public sealed class WorkspaceDefinition
{
    public WorkspaceDefinition(
        string workspaceId,
        IReadOnlyList<FrameDefinition> frames,
        IReadOnlyList<FramePlacement> placements,
        int columnCount = 12)
    {
        WorkspaceId = workspaceId;
        Frames = frames;
        Placements = placements;
        ColumnCount = columnCount;
    }

    public string WorkspaceId { get; }
    public IReadOnlyList<FrameDefinition> Frames { get; }
    public IReadOnlyList<FramePlacement> Placements { get; }
    public int ColumnCount { get; }
}
