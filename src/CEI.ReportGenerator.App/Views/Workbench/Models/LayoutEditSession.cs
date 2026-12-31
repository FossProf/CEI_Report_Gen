namespace CEI.ReportGenerator.App.Views.Workbench.Models;

public sealed class LayoutEditSession
{
    private readonly WorkspaceDefinition _workspace;
    private readonly IReadOnlyList<FramePlacement> _defaultPlacements;
    private IReadOnlyList<FramePlacement> _preEditPlacements;
    private Dictionary<string, FramePlacement> _appliedStoredPlacements = new(StringComparer.Ordinal);
    private Dictionary<string, FramePlacement> _candidateStoredPlacements = new(StringComparer.Ordinal);
    private Dictionary<string, FramePlacement> _preEditStoredPlacements = new(StringComparer.Ordinal);

    public LayoutEditSession(WorkspaceDefinition workspace)
    {
        _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
        var resolved = WorkbenchLayoutValidator.Resolve(workspace);
        if (!resolved.IsSuccess) throw new ArgumentException(resolved.Diagnostic, nameof(workspace));
        _defaultPlacements = Array.AsReadOnly(resolved.Placements.ToArray());
        _preEditPlacements = _defaultPlacements;
        AppliedPlacements = _defaultPlacements;
    }

    public bool IsEditing { get; private set; }
    public IReadOnlyList<FramePlacement> AppliedPlacements { get; private set; }
    public IReadOnlyList<FramePlacement> CandidatePlacements { get; private set; } = Array.Empty<FramePlacement>();
    public IReadOnlyList<FramePlacement> DefaultPlacements => _defaultPlacements;
    public IReadOnlyCollection<string> StoredFrameIds => _candidateStoredPlacements.Keys;
    public IReadOnlyDictionary<string, FramePlacement> AppliedStoredPlacements
        => new System.Collections.ObjectModel.ReadOnlyDictionary<string, FramePlacement>(_appliedStoredPlacements);
    public string LastDiagnostic { get; private set; } = string.Empty;

    public WorkbenchLayoutSnapshot ExportAppliedSnapshot()
        => new(WorkbenchLayoutStore.CurrentSchemaVersion, _workspace.WorkspaceId, AppliedPlacements.ToArray(),
            new Dictionary<string, FramePlacement>(_appliedStoredPlacements, StringComparer.Ordinal));

    public WorkbenchLayoutSnapshot ExportCandidateSnapshot()
        => new(WorkbenchLayoutStore.CurrentSchemaVersion, _workspace.WorkspaceId, CandidatePlacements.ToArray(),
            new Dictionary<string, FramePlacement>(_candidateStoredPlacements, StringComparer.Ordinal));

    public bool RestoreApplied(WorkbenchLayoutSnapshot snapshot)
    {
        var validation = WorkbenchLayoutStore.ValidateSnapshot(snapshot, _workspace);
        if (!validation.IsValid)
        {
            LastDiagnostic = string.Join(" ", validation.Errors);
            return false;
        }

        AppliedPlacements = Array.AsReadOnly(snapshot.ActivePlacements.ToArray());
        _appliedStoredPlacements = new(snapshot.StoredPlacements, StringComparer.Ordinal);
        _preEditPlacements = AppliedPlacements;
        _preEditStoredPlacements = new(_appliedStoredPlacements, StringComparer.Ordinal);
        _candidateStoredPlacements = new(_appliedStoredPlacements, StringComparer.Ordinal);
        CandidatePlacements = Array.AsReadOnly(AppliedPlacements.ToArray());
        IsEditing = false;
        LastDiagnostic = string.Empty;
        return true;
    }

    public void Begin()
    {
        if (IsEditing) return;
        _preEditPlacements = AppliedPlacements.ToArray();
        _preEditStoredPlacements = new(_appliedStoredPlacements, StringComparer.Ordinal);
        _candidateStoredPlacements = new(_appliedStoredPlacements, StringComparer.Ordinal);
        CandidatePlacements = Array.AsReadOnly(_preEditPlacements.ToArray());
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

        CandidatePlacements = Array.AsReadOnly(candidate);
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
        CandidatePlacements = Array.AsReadOnly(candidate);
        LastDiagnostic = string.Empty;
        return true;
    }

    public void Reset()
    {
        if (!IsEditing) { LastDiagnostic = "Reset is available only during layout editing."; return; }
        CandidatePlacements = Array.AsReadOnly(_defaultPlacements.ToArray());
        _candidateStoredPlacements.Clear();
        LastDiagnostic = string.Empty;
    }

    public void Apply()
    {
        if (!IsEditing) return;
        var validation = Validate(CandidatePlacements);
        if (!validation.IsValid) throw new InvalidOperationException(string.Join(" ", validation.Errors));
        AppliedPlacements = Array.AsReadOnly(CandidatePlacements.ToArray());
        _appliedStoredPlacements = new(_candidateStoredPlacements, StringComparer.Ordinal);
        IsEditing = false;
        CandidatePlacements = Array.AsReadOnly(AppliedPlacements.ToArray());
        LastDiagnostic = string.Empty;
    }

    public void Cancel()
    {
        if (!IsEditing) return;
        AppliedPlacements = Array.AsReadOnly(_preEditPlacements.ToArray());
        _appliedStoredPlacements = new(_preEditStoredPlacements, StringComparer.Ordinal);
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
        CandidatePlacements = Array.AsReadOnly(placements.ToArray());
        LastDiagnostic = string.Empty;
        return true;
    }

    private LayoutValidationResult Validate(IReadOnlyList<FramePlacement> placements)
        => WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(_workspace.WorkspaceId, _workspace.Frames, placements, _workspace.ColumnCount));

    public bool TryPropose(FramePlacement proposed, out IReadOnlyList<FramePlacement> layout)
    {
        layout = CandidatePlacements;
        if (!IsEditing) { LastDiagnostic = "Layout editing is not active."; return false; }
        if (!CandidatePlacements.Any(item => item.FrameId == proposed.FrameId)) { LastDiagnostic = $"Unknown frame identity '{proposed.FrameId}'."; return false; }
        var items = CandidatePlacements.Select(item => item.FrameId == proposed.FrameId ? proposed : item).ToArray();
        var result = Validate(items);
        if (!result.IsValid) { LastDiagnostic = string.Join(" ", result.Errors); return false; }
        layout = Array.AsReadOnly(items);
        LastDiagnostic = string.Empty;
        return true;
    }

    public bool TryApplyCandidate(IReadOnlyList<FramePlacement> proposed, Func<IReadOnlyList<FramePlacement>, bool> apply)
    {
        if (!IsEditing) { LastDiagnostic = "Layout editing is not active."; return false; }
        var result = Validate(proposed);
        if (!result.IsValid) { LastDiagnostic = string.Join(" ", result.Errors); return false; }
        if (!apply(proposed)) { LastDiagnostic = "Visual layout application failed."; return false; }
        var proposedIds = proposed.Select(item => item.FrameId).ToHashSet(StringComparer.Ordinal);
        foreach (var removed in CandidatePlacements.Where(item => !proposedIds.Contains(item.FrameId)))
            _candidateStoredPlacements[removed.FrameId] = removed;
        foreach (var recalled in proposedIds)
            _candidateStoredPlacements.Remove(recalled);
        CandidatePlacements = Array.AsReadOnly(proposed.ToArray());
        LastDiagnostic = string.Empty;
        return true;
    }

    public bool TryRemove(string frameId, out IReadOnlyList<FramePlacement> layout)
    {
        layout = CandidatePlacements;
        if (!IsEditing) { LastDiagnostic = "Layout editing is not active."; return false; }
        var definition = _workspace.Frames.FirstOrDefault(item => string.Equals(item.FrameId, frameId, StringComparison.Ordinal));
        if (definition is null) { LastDiagnostic = $"Unknown frame identity '{frameId}'."; return false; }
        if (definition.IsRequired) { LastDiagnostic = $"Required frame '{frameId}' cannot be removed."; return false; }
        var current = CandidatePlacements.FirstOrDefault(item => string.Equals(item.FrameId, frameId, StringComparison.Ordinal));
        if (current is null) { LastDiagnostic = $"Frame '{frameId}' is already in the toolbox."; return false; }
        var proposed = CandidatePlacements.Where(item => !string.Equals(item.FrameId, frameId, StringComparison.Ordinal)).ToArray();
        var result = Validate(proposed);
        if (!result.IsValid) { LastDiagnostic = string.Join(" ", result.Errors); return false; }
        layout = Array.AsReadOnly(proposed);
        LastDiagnostic = string.Empty;
        return true;
    }

    public bool TryRecall(string frameId, out IReadOnlyList<FramePlacement> layout)
    {
        layout = CandidatePlacements;
        if (!IsEditing) { LastDiagnostic = "Layout editing is not active."; return false; }
        if (CandidatePlacements.Any(item => string.Equals(item.FrameId, frameId, StringComparison.Ordinal)))
        { LastDiagnostic = $"Frame '{frameId}' is already active."; return false; }
        var definition = _workspace.Frames.FirstOrDefault(item => string.Equals(item.FrameId, frameId, StringComparison.Ordinal));
        if (definition is null) { LastDiagnostic = $"Unknown frame identity '{frameId}'."; return false; }
        var preferred = _candidateStoredPlacements.TryGetValue(frameId, out var stored) ? stored : definition.DefaultPlacement;
        var candidates = new[] { preferred }.Concat(
            Enumerable.Range(0, WorkbenchLayoutValidator.MaximumRowCount)
                .SelectMany(row => Enumerable.Range(0, _workspace.ColumnCount).Select(column => preferred with { Column = column, Row = row })));
        foreach (var placement in candidates)
        {
            var proposed = CandidatePlacements.Concat(new[] { placement }).ToArray();
            var result = Validate(proposed);
            if (result.IsValid)
            {
                layout = Array.AsReadOnly(proposed);
                LastDiagnostic = string.Empty;
                return true;
            }
        }
        LastDiagnostic = $"No valid placement is available for frame '{frameId}'.";
        return false;
    }

    public bool TryGetRecallPlacement(string frameId, out FramePlacement placement)
    {
        if (!_workspace.Frames.Any(item => string.Equals(item.FrameId, frameId, StringComparison.Ordinal)))
        { placement = default!; LastDiagnostic = $"Unknown frame identity '{frameId}'."; return false; }
        placement = _candidateStoredPlacements.TryGetValue(frameId, out var stored)
            ? stored
            : _workspace.Frames.Single(item => string.Equals(item.FrameId, frameId, StringComparison.Ordinal)).DefaultPlacement;
        return true;
    }

    public bool TryRecallAt(string frameId, int column, int row, out IReadOnlyList<FramePlacement> layout)
    {
        layout = CandidatePlacements;
        if (!IsEditing) { LastDiagnostic = "Layout editing is not active."; return false; }
        if (CandidatePlacements.Any(item => string.Equals(item.FrameId, frameId, StringComparison.Ordinal)))
        { LastDiagnostic = $"Frame '{frameId}' is already active."; return false; }
        var definition = _workspace.Frames.FirstOrDefault(item => string.Equals(item.FrameId, frameId, StringComparison.Ordinal));
        if (definition is null) { LastDiagnostic = $"Unknown frame identity '{frameId}'."; return false; }
        var source = _candidateStoredPlacements.TryGetValue(frameId, out var stored) ? stored : definition.DefaultPlacement;
        var placement = source with { Column = column, Row = row };
        var proposed = CandidatePlacements.Concat(new[] { placement }).ToArray();
        var result = Validate(proposed);
        if (!result.IsValid) { LastDiagnostic = string.Join(" ", result.Errors); return false; }
        layout = Array.AsReadOnly(proposed);
        LastDiagnostic = string.Empty;
        return true;
    }
}
