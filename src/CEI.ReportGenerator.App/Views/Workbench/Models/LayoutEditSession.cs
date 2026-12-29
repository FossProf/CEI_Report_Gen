namespace CEI.ReportGenerator.App.Views.Workbench.Models;

public sealed class LayoutEditSession
{
    private readonly WorkspaceDefinition _workspace;
    private readonly IReadOnlyList<FramePlacement> _defaultPlacements;
    private IReadOnlyList<FramePlacement> _preEditPlacements;

    public LayoutEditSession(WorkspaceDefinition workspace)
    {
        _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
        var resolved = WorkbenchLayoutValidator.Resolve(workspace);
        if (!resolved.IsSuccess) throw new ArgumentException(resolved.Diagnostic, nameof(workspace));
        _defaultPlacements = resolved.Placements.ToArray();
        _preEditPlacements = _defaultPlacements;
        AppliedPlacements = _defaultPlacements;
    }

    public bool IsEditing { get; private set; }
    public IReadOnlyList<FramePlacement> AppliedPlacements { get; private set; }
    public IReadOnlyList<FramePlacement> CandidatePlacements { get; private set; } = Array.Empty<FramePlacement>();
    public string LastDiagnostic { get; private set; } = string.Empty;

    public void Begin()
    {
        if (IsEditing) return;
        _preEditPlacements = AppliedPlacements.ToArray();
        CandidatePlacements = _preEditPlacements.ToArray();
        IsEditing = true;
        LastDiagnostic = string.Empty;
    }

    public bool TryMove(string frameId, int column, int row)
    {
        if (!IsEditing) { LastDiagnostic = "Layout editing is not active."; return false; }
        var current = CandidatePlacements.FirstOrDefault(placement => string.Equals(placement.FrameId, frameId, StringComparison.Ordinal));
        if (current is null) { LastDiagnostic = $"Unknown frame identity '{frameId}'."; return false; }
        var candidate = CandidatePlacements.Select(placement =>
            string.Equals(placement.FrameId, frameId, StringComparison.Ordinal)
                ? current with { Column = column, Row = row }
                : placement).ToArray();
        var validation = Validate(candidate);
        if (!validation.IsValid)
        {
            LastDiagnostic = string.Join(" ", validation.Errors);
            return false;
        }

        CandidatePlacements = candidate;
        LastDiagnostic = string.Empty;
        return true;
    }

    public bool TryResize(string frameId, int columnSpan, int rowSpan)
    {
        if (!IsEditing) { LastDiagnostic = "Layout editing is not active."; return false; }
        var current = CandidatePlacements.FirstOrDefault(item => string.Equals(item.FrameId, frameId, StringComparison.Ordinal));
        if (current is null) { LastDiagnostic = $"Unknown frame identity '{frameId}'."; return false; }
        var candidate = CandidatePlacements.Select(item => string.Equals(item.FrameId, frameId, StringComparison.Ordinal)
            ? current with { ColumnSpan = columnSpan, RowSpan = rowSpan } : item).ToArray();
        var validation = Validate(candidate);
        if (!validation.IsValid) { LastDiagnostic = string.Join(" ", validation.Errors); return false; }
        CandidatePlacements = candidate;
        LastDiagnostic = string.Empty;
        return true;
    }

    public void Reset()
    {
        if (!IsEditing) { LastDiagnostic = "Reset is available only during layout editing."; return; }
        CandidatePlacements = _defaultPlacements.ToArray();
        LastDiagnostic = string.Empty;
    }

    public void Apply()
    {
        if (!IsEditing) return;
        var validation = Validate(CandidatePlacements);
        if (!validation.IsValid) throw new InvalidOperationException(string.Join(" ", validation.Errors));
        AppliedPlacements = CandidatePlacements.ToArray();
        IsEditing = false;
        CandidatePlacements = AppliedPlacements.ToArray();
        LastDiagnostic = string.Empty;
    }

    public void Cancel()
    {
        if (!IsEditing) return;
        AppliedPlacements = _preEditPlacements.ToArray();
        CandidatePlacements = Array.Empty<FramePlacement>();
        IsEditing = false;
        LastDiagnostic = string.Empty;
    }

    public bool RestoreCandidate(IReadOnlyList<FramePlacement> placements)
    {
        if (!IsEditing)
        {
            LastDiagnostic = "Candidate restoration is available only during layout editing.";
            return false;
        }
        var validation = Validate(placements);
        if (!validation.IsValid)
        {
            LastDiagnostic = string.Join(" ", validation.Errors);
            return false;
        }
        CandidatePlacements = placements.ToArray();
        LastDiagnostic = string.Empty;
        return true;
    }

    private LayoutValidationResult Validate(IReadOnlyList<FramePlacement> placements)
        => WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(_workspace.WorkspaceId, _workspace.Frames, placements, _workspace.ColumnCount));
}
