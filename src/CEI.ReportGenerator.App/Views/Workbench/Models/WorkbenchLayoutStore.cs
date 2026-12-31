using System.IO;
using System.Text;
using System.Text.Json;

namespace CEI.ReportGenerator.App.Views.Workbench.Models;

public sealed record WorkbenchLayoutSnapshot(
    int SchemaVersion,
    string WorkspaceId,
    IReadOnlyList<FramePlacement> ActivePlacements,
    IReadOnlyDictionary<string, FramePlacement> StoredPlacements);

public sealed class WorkbenchLayoutStore
{
    public const int CurrentSchemaVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public WorkbenchLayoutStore(string? filePath = null)
    {
        FilePath = filePath ?? AppIdentity.DefaultWorkbenchLayoutFilePath();
    }

    public string FilePath { get; }

    public static string DefaultFilePath() => AppIdentity.DefaultWorkbenchLayoutFilePath();

    public bool TryLoad(WorkspaceDefinition workspace, out WorkbenchLayoutSnapshot snapshot, out string diagnostic)
    {
        snapshot = default!;
        if (!File.Exists(FilePath))
        {
            diagnostic = "No saved Overview layout was found; the verified default layout is active.";
            return false;
        }

        try
        {
            var json = File.ReadAllText(FilePath);
            var loaded = JsonSerializer.Deserialize<WorkbenchLayoutSnapshot>(json, JsonOptions);
            var validation = loaded is null
                ? new LayoutValidationResult(false, new[] { "Saved layout is empty." })
                : ValidateSnapshot(loaded, workspace);
            if (!validation.IsValid)
            {
                diagnostic = $"Saved layout was not restored: {string.Join(" ", validation.Errors)} The verified default layout is active.";
                return false;
            }

            snapshot = loaded!;
            diagnostic = "Saved Overview layout restored.";
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            diagnostic = $"Saved layout could not be read: {exception.Message} The verified default layout is active.";
            return false;
        }
    }

    public void Save(WorkbenchLayoutSnapshot snapshot, WorkspaceDefinition workspace)
    {
        var validation = ValidateSnapshot(snapshot, workspace);
        if (!validation.IsValid)
            throw new InvalidOperationException(string.Join(" ", validation.Errors));

        var directory = Path.GetDirectoryName(FilePath);
        if (string.IsNullOrWhiteSpace(directory))
            throw new InvalidOperationException("The workbench layout storage directory is invalid.");

        Directory.CreateDirectory(directory);
        var temporaryPath = Path.Combine(directory, $".{Path.GetFileName(FilePath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            var json = JsonSerializer.Serialize(snapshot, JsonOptions);
            File.WriteAllText(temporaryPath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(temporaryPath, FilePath, overwrite: true);
        }
        catch
        {
            try
            {
                if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
            }
            catch
            {
                // Preserve the original exception and the prior published layout.
            }

            throw;
        }
    }

    public static LayoutValidationResult ValidateSnapshot(WorkbenchLayoutSnapshot snapshot, WorkspaceDefinition workspace)
    {
        var errors = new List<string>();
        if (snapshot is null)
        {
            errors.Add("Saved layout is required.");
            return new LayoutValidationResult(false, errors);
        }

        if (snapshot.SchemaVersion != CurrentSchemaVersion)
            errors.Add($"Saved layout schema version {snapshot.SchemaVersion} is unsupported.");
        if (!string.Equals(snapshot.WorkspaceId, workspace.WorkspaceId, StringComparison.Ordinal))
            errors.Add($"Saved layout workspace '{snapshot.WorkspaceId}' is not supported for '{workspace.WorkspaceId}'.");
        if (snapshot.ActivePlacements is null) errors.Add("Saved active placements are missing.");
        if (snapshot.StoredPlacements is null) errors.Add("Saved stored placements are missing.");
        if (errors.Count > 0) return new LayoutValidationResult(false, errors);

        var active = snapshot.ActivePlacements!;
        var stored = snapshot.StoredPlacements!;
        var activeIds = active.Select(item => item.FrameId).ToHashSet(StringComparer.Ordinal);
        var storedIds = stored.Keys.ToHashSet(StringComparer.Ordinal);
        var definitions = workspace.Frames.ToDictionary(item => item.FrameId, StringComparer.Ordinal);

        var activeValidation = WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(
            workspace.WorkspaceId, workspace.Frames, active, workspace.ColumnCount));
        errors.AddRange(activeValidation.Errors);

        foreach (var pair in stored)
        {
            if (!string.Equals(pair.Key, pair.Value.FrameId, StringComparison.Ordinal))
                errors.Add($"Stored widget key '{pair.Key}' does not match its frame identity.");
            if (!definitions.TryGetValue(pair.Key, out var definition))
            {
                errors.Add($"Stored widget identity '{pair.Key}' is unknown.");
                continue;
            }

            if (definition.IsRequired)
                errors.Add($"Required widget '{pair.Key}' cannot be stored.");
            ValidateStoredPlacement(pair.Value, definition, workspace.ColumnCount, errors);
        }

        foreach (var overlap in activeIds.Intersect(storedIds, StringComparer.Ordinal))
            errors.Add($"Widget '{overlap}' cannot be both active and stored.");

        var knownIds = definitions.Keys.ToHashSet(StringComparer.Ordinal);
        foreach (var missing in knownIds.Except(activeIds.Concat(storedIds), StringComparer.Ordinal))
            errors.Add($"Widget '{missing}' has no active or stored membership state.");
        foreach (var required in definitions.Values.Where(item => item.IsRequired))
            if (!activeIds.Contains(required.FrameId)) errors.Add($"Required widget '{required.FrameId}' must be active.");

        return new LayoutValidationResult(errors.Count == 0, errors);
    }

    private static void ValidateStoredPlacement(FramePlacement placement, FrameDefinition definition, int columnCount, List<string> errors)
    {
        if (placement.Column < 0 || placement.Row < 0)
            errors.Add($"Stored widget '{definition.FrameId}' coordinates must be nonnegative.");
        if (placement.ColumnSpan < definition.MinimumColumnSpan || placement.RowSpan < definition.MinimumRowSpan)
            errors.Add($"Stored widget '{definition.FrameId}' is below its minimum span.");
        if (placement.ColumnSpan <= 0 || placement.RowSpan <= 0 ||
            (long)placement.Column + placement.ColumnSpan > columnCount ||
            (long)placement.Row + placement.RowSpan > WorkbenchLayoutValidator.MaximumRowCount)
            errors.Add($"Stored widget '{definition.FrameId}' exceeds workspace bounds.");
    }
}
