namespace CEI.ReportGenerator.App.Views.Workbench.Models;

public sealed record LayoutValidationResult(bool IsValid, IReadOnlyList<string> Errors);

public sealed record LayoutResolutionResult(
    bool IsSuccess,
    IReadOnlyList<FramePlacement> Placements,
    string Diagnostic,
    bool RecoveredToDefault);

public static class WorkbenchLayoutValidator
{
    public const int MaximumColumnCount = 64;
    public const int MaximumRowCount = 256;
    public const int MaximumOccupiedCells = 4096;

    public static LayoutValidationResult Validate(WorkspaceDefinition workspace)
    {
        var definitionResult = ValidateWorkspaceDefinitions(workspace);
        return !definitionResult.IsValid ? definitionResult : ValidatePlacements(workspace, workspace.Placements);
    }

    public static LayoutResolutionResult Resolve(WorkspaceDefinition workspace)
    {
        var definitionResult = ValidateWorkspaceDefinitions(workspace);
        if (!definitionResult.IsValid)
        {
            return Failure(definitionResult.Errors);
        }

        var defaultPlacements = workspace.Frames.Select(frame => frame.DefaultPlacement).ToArray();
        var defaultResult = ValidatePlacements(workspace, defaultPlacements);
        if (!defaultResult.IsValid)
        {
            return Failure(defaultResult.Errors.Select(error => $"Invalid default layout: {error}"));
        }

        var requestedResult = ValidatePlacements(workspace, workspace.Placements);
        if (requestedResult.IsValid)
        {
            return new LayoutResolutionResult(true, workspace.Placements, "Requested layout is valid.", false);
        }

        return new LayoutResolutionResult(true, defaultPlacements,
            $"Requested layout was invalid and recovered to the verified default: {string.Join(" ", requestedResult.Errors)}", true);
    }

    public static IReadOnlyList<FramePlacement> ResolveOrDefault(WorkspaceDefinition workspace)
    {
        var result = Resolve(workspace);
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException(result.Diagnostic);
        }

        return result.Placements;
    }

    private static LayoutValidationResult ValidateWorkspaceDefinitions(WorkspaceDefinition workspace)
    {
        var errors = new List<string>();
        if (workspace is null)
        {
            return new LayoutValidationResult(false, new[] { "Workspace definition is required." });
        }

        if (string.IsNullOrWhiteSpace(workspace.WorkspaceId)) errors.Add("Workspace identifier is required.");
        if (workspace.ColumnCount <= 0 || workspace.ColumnCount > MaximumColumnCount)
            errors.Add($"Workspace column count must be between 1 and {MaximumColumnCount}.");
        if (workspace.Frames.Count == 0) errors.Add("Workspace must contain at least one frame definition.");

        errors.AddRange(workspace.Frames.GroupBy(frame => frame.FrameId, StringComparer.Ordinal)
            .Where(group => string.IsNullOrWhiteSpace(group.Key) || group.Count() > 1)
            .Select(group => string.IsNullOrWhiteSpace(group.Key)
                ? "Frame identifiers must not be empty."
                : $"Frame identifier '{group.Key}' is duplicated."));

        foreach (var frame in workspace.Frames)
        {
            if (frame.MinimumColumnSpan <= 0 || frame.MinimumRowSpan <= 0)
                errors.Add($"Frame '{frame.FrameId}' minimum spans must be positive.");
            if (frame.MinimumColumnSpan > workspace.ColumnCount)
                errors.Add($"Frame '{frame.FrameId}' minimum column span exceeds the workspace width.");
        }

        return new LayoutValidationResult(errors.Count == 0, errors);
    }

    private static LayoutValidationResult ValidatePlacements(WorkspaceDefinition workspace, IReadOnlyList<FramePlacement> placements)
    {
        var errors = new List<string>();
        var definitions = workspace.Frames.ToDictionary(frame => frame.FrameId, StringComparer.Ordinal);
        var placementIds = new HashSet<string>(StringComparer.Ordinal);
        var occupiedCells = 0L;
        var validPlacements = new List<FramePlacement>();

        foreach (var placement in placements)
        {
            if (!definitions.TryGetValue(placement.FrameId, out var definition))
            {
                errors.Add($"Placement references unknown frame '{placement.FrameId}'.");
                continue;
            }

            if (!placementIds.Add(placement.FrameId)) errors.Add($"Frame '{placement.FrameId}' has multiple placements.");
            if (placement.Column < 0 || placement.Row < 0) errors.Add($"Frame '{placement.FrameId}' placement coordinates must be nonnegative.");
            if (placement.ColumnSpan <= 0 || placement.RowSpan <= 0) errors.Add($"Frame '{placement.FrameId}' placement spans must be positive.");
            if (placement.ColumnSpan < definition.MinimumColumnSpan || placement.RowSpan < definition.MinimumRowSpan) errors.Add($"Frame '{placement.FrameId}' placement is below its minimum span.");

            var columnEnd = (long)placement.Column + placement.ColumnSpan;
            var rowEnd = (long)placement.Row + placement.RowSpan;
            if (placement.Column >= 0 && placement.ColumnSpan > 0 && columnEnd > workspace.ColumnCount) errors.Add($"Frame '{placement.FrameId}' placement exceeds the workspace column bounds.");
            if (placement.Row >= MaximumRowCount || rowEnd > MaximumRowCount) errors.Add($"Frame '{placement.FrameId}' placement exceeds the maximum row extent of {MaximumRowCount}.");
            if (placement.Column >= MaximumColumnCount || columnEnd > MaximumColumnCount) errors.Add($"Frame '{placement.FrameId}' placement exceeds the maximum column extent of {MaximumColumnCount}.");

            if (placement.Column >= 0 && placement.Row >= 0 && placement.ColumnSpan > 0 && placement.RowSpan > 0 && columnEnd <= MaximumColumnCount && rowEnd <= MaximumRowCount)
            {
                occupiedCells += (long)placement.ColumnSpan * placement.RowSpan;
                validPlacements.Add(placement);
            }
        }

        foreach (var required in definitions.Values.Where(frame => frame.IsRequired))
            if (!placementIds.Contains(required.FrameId)) errors.Add($"Required frame '{required.FrameId}' is missing.");
        if (occupiedCells > MaximumOccupiedCells) errors.Add($"Layout occupies more than the maximum supported {MaximumOccupiedCells} cells.");

        foreach (var left in validPlacements)
        foreach (var right in validPlacements.Where(item => string.CompareOrdinal(item.FrameId, left.FrameId) > 0))
        {
            var overlaps = left.Column < (long)right.Column + right.ColumnSpan && right.Column < (long)left.Column + left.ColumnSpan && left.Row < (long)right.Row + right.RowSpan && right.Row < (long)left.Row + left.RowSpan;
            if (overlaps) errors.Add($"Frames '{left.FrameId}' and '{right.FrameId}' overlap.");
        }

        return new LayoutValidationResult(errors.Count == 0, errors);
    }

    private static LayoutResolutionResult Failure(IEnumerable<string> errors)
        => new(false, Array.Empty<FramePlacement>(), string.Join(" ", errors), false);
}
