namespace CEI.ReportGenerator.App.Views.Workbench.Models;

public sealed record LayoutValidationResult(bool IsValid, IReadOnlyList<string> Errors);

public static class WorkbenchLayoutValidator
{
    public static LayoutValidationResult Validate(WorkspaceDefinition workspace)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(workspace.WorkspaceId))
        {
            errors.Add("Workspace identifier is required.");
        }

        if (workspace.ColumnCount <= 0)
        {
            errors.Add("Workspace column count must be positive.");
        }

        var definitions = workspace.Frames.GroupBy(frame => frame.FrameId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.Ordinal);
        foreach (var duplicate in definitions.Where(pair => string.IsNullOrWhiteSpace(pair.Key) || pair.Value.Count > 1))
        {
            errors.Add(string.IsNullOrWhiteSpace(duplicate.Key)
                ? "Frame identifiers must not be empty."
                : $"Frame identifier '{duplicate.Key}' is duplicated.");
        }

        foreach (var frame in workspace.Frames)
        {
            if (frame.MinimumColumnSpan <= 0 || frame.MinimumRowSpan <= 0)
            {
                errors.Add($"Frame '{frame.FrameId}' minimum spans must be positive.");
            }
        }

        var knownIds = definitions.Keys.Where(id => !string.IsNullOrWhiteSpace(id)).ToHashSet(StringComparer.Ordinal);
        var placementIds = new HashSet<string>(StringComparer.Ordinal);
        var validPlacements = new List<(FramePlacement Placement, FrameDefinition Definition)>();

        foreach (var placement in workspace.Placements)
        {
            if (!knownIds.Contains(placement.FrameId))
            {
                errors.Add($"Placement references unknown frame '{placement.FrameId}'.");
                continue;
            }

            if (!placementIds.Add(placement.FrameId))
            {
                errors.Add($"Frame '{placement.FrameId}' has multiple placements.");
            }

            var definition = definitions[placement.FrameId][0];
            if (placement.Column < 0 || placement.Row < 0)
            {
                errors.Add($"Frame '{placement.FrameId}' placement coordinates must be nonnegative.");
            }

            if (placement.ColumnSpan <= 0 || placement.RowSpan <= 0)
            {
                errors.Add($"Frame '{placement.FrameId}' placement spans must be positive.");
            }

            if (placement.ColumnSpan < definition.MinimumColumnSpan || placement.RowSpan < definition.MinimumRowSpan)
            {
                errors.Add($"Frame '{placement.FrameId}' placement is below its minimum span.");
            }

            if (placement.Column >= 0 && placement.ColumnSpan > 0 && placement.Column + placement.ColumnSpan > workspace.ColumnCount)
            {
                errors.Add($"Frame '{placement.FrameId}' placement exceeds the workspace column bounds.");
            }

            if (placement.Column >= 0 && placement.Row >= 0 && placement.ColumnSpan > 0 && placement.RowSpan > 0)
            {
                validPlacements.Add((placement, definition));
            }
        }

        foreach (var left in validPlacements)
        foreach (var right in validPlacements.Where(item => string.CompareOrdinal(item.Placement.FrameId, left.Placement.FrameId) > 0))
        {
            var overlaps = left.Placement.Column < right.Placement.Column + right.Placement.ColumnSpan &&
                           right.Placement.Column < left.Placement.Column + left.Placement.ColumnSpan &&
                           left.Placement.Row < right.Placement.Row + right.Placement.RowSpan &&
                           right.Placement.Row < left.Placement.Row + left.Placement.RowSpan;
            if (overlaps)
            {
                errors.Add($"Frames '{left.Placement.FrameId}' and '{right.Placement.FrameId}' overlap.");
            }
        }

        return new LayoutValidationResult(errors.Count == 0, errors);
    }

    public static IReadOnlyList<FramePlacement> ResolveOrDefault(WorkspaceDefinition workspace)
    {
        return Validate(workspace).IsValid
            ? workspace.Placements
            : workspace.Frames.Select(frame => frame.DefaultPlacement).ToArray();
    }
}
