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

    private bool _requiresRecoveryBackup;

    public WorkbenchLayoutStore(string? filePath = null)
    {
        FilePath = filePath ?? AppIdentity.DefaultWorkbenchLayoutFilePath();
    }

    public string FilePath { get; }
    public string? LastRecoveryBackupPath { get; private set; }

    public static string DefaultFilePath() => AppIdentity.DefaultWorkbenchLayoutFilePath();

    public bool TryLoad(WorkspaceDefinition workspace, out WorkbenchLayoutSnapshot snapshot, out string diagnostic)
    {
        snapshot = default!;
        LastRecoveryBackupPath = null;
        if (!File.Exists(FilePath))
        {
            _requiresRecoveryBackup = false;
            diagnostic = "No saved Overview layout was found; the verified default layout is active.";
            return false;
        }

        string json;
        try
        {
            json = File.ReadAllText(FilePath);
        }
        catch (UnauthorizedAccessException exception)
        {
            _requiresRecoveryBackup = false;
            diagnostic = $"Saved layout could not be accessed: {exception.Message} The verified default layout is active.";
            return false;
        }
        catch (IOException exception)
        {
            _requiresRecoveryBackup = false;
            diagnostic = $"Saved layout could not be read: {exception.Message} The verified default layout is active.";
            return false;
        }

        var shapeErrors = InspectJsonShape(json);
        if (shapeErrors.Count > 0)
        {
            _requiresRecoveryBackup = true;
            diagnostic = $"Saved layout was not restored: {string.Join(" ", shapeErrors)} The verified default layout is active.";
            return false;
        }

        try
        {
            var loaded = JsonSerializer.Deserialize<WorkbenchLayoutSnapshot>(json, JsonOptions);
            var validation = loaded is null
                ? new LayoutValidationResult(false, new[] { "Saved layout is empty." })
                : ValidateSnapshot(loaded, workspace);
            if (!validation.IsValid)
            {
                _requiresRecoveryBackup = true;
                diagnostic = $"Saved layout was not restored: {string.Join(" ", validation.Errors)} The verified default layout is active.";
                return false;
            }

            snapshot = loaded!;
            _requiresRecoveryBackup = false;
            diagnostic = "Saved Overview layout restored.";
            return true;
        }
        catch (JsonException exception)
        {
            _requiresRecoveryBackup = true;
            diagnostic = $"Saved layout was not restored because its JSON is invalid: {exception.Message} The verified default layout is active.";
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
        LastRecoveryBackupPath = null;
        if (_requiresRecoveryBackup && File.Exists(FilePath))
        {
            var backupPath = BuildRecoveryBackupPath(directory);
            try
            {
                File.Copy(FilePath, backupPath, overwrite: false);
                LastRecoveryBackupPath = backupPath;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                throw new IOException($"The invalid saved layout could not be backed up to '{backupPath}'. The original file was not replaced.", exception);
            }
        }

        var temporaryPath = Path.Combine(directory, $".{Path.GetFileName(FilePath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            var json = JsonSerializer.Serialize(snapshot, JsonOptions);
            File.WriteAllText(temporaryPath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(temporaryPath, FilePath, overwrite: true);
            _requiresRecoveryBackup = false;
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
        if (workspace is null)
        {
            errors.Add("Workspace definition is required.");
            return new LayoutValidationResult(false, errors);
        }

        if (snapshot.SchemaVersion != CurrentSchemaVersion)
            errors.Add($"Saved layout schema version {snapshot.SchemaVersion} is unsupported.");
        if (string.IsNullOrWhiteSpace(snapshot.WorkspaceId))
            errors.Add("Saved layout workspace identity is required.");
        else if (!string.Equals(snapshot.WorkspaceId, workspace.WorkspaceId, StringComparison.Ordinal))
            errors.Add($"Saved layout workspace '{snapshot.WorkspaceId}' is not supported for '{workspace.WorkspaceId}'.");
        if (snapshot.ActivePlacements is null) errors.Add("Saved active placements are missing.");
        if (snapshot.StoredPlacements is null) errors.Add("Saved stored placements are missing.");
        if (errors.Count > 0) return new LayoutValidationResult(false, errors);

        var active = snapshot.ActivePlacements!;
        var stored = snapshot.StoredPlacements!;
        if (active.Any(item => item is null)) errors.Add("Saved active placements cannot contain null entries.");
        if (stored.Any(pair => pair.Value is null)) errors.Add("Saved stored placements cannot contain null values.");
        if (errors.Count > 0) return new LayoutValidationResult(false, errors);

        var activeIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var placement in active)
        {
            if (string.IsNullOrWhiteSpace(placement.FrameId))
                errors.Add("Saved active placement frame identities must not be empty.");
            else if (!activeIds.Add(placement.FrameId))
                errors.Add($"Frame '{placement.FrameId}' has duplicate active placements.");
        }

        var storedIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var pair in stored)
        {
            if (string.IsNullOrWhiteSpace(pair.Key)) errors.Add("Saved stored widget identities must not be empty.");
            else if (!storedIds.Add(pair.Key)) errors.Add($"Stored widget '{pair.Key}' has duplicate serialized identities.");
            if (string.IsNullOrWhiteSpace(pair.Value.FrameId)) errors.Add($"Stored widget '{pair.Key}' has an empty frame identity.");
        }
        if (errors.Count > 0) return new LayoutValidationResult(false, errors);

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

    private static List<string> InspectJsonShape(string json)
    {
        var errors = new List<string>();
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                errors.Add("Saved layout root must be an object.");
                return errors;
            }

            var root = document.RootElement;
            if (!TryGetProperty(root, "schemaVersion", out var schema) || schema.ValueKind != JsonValueKind.Number)
                errors.Add("Saved layout schemaVersion is missing or invalid.");
            if (!TryGetProperty(root, "workspaceId", out var workspace) || workspace.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(workspace.GetString()))
                errors.Add("Saved layout workspaceId is missing or empty.");
            if (!TryGetProperty(root, "activePlacements", out var active) || active.ValueKind != JsonValueKind.Array)
                errors.Add("Saved activePlacements must be an array.");
            else
            {
                var index = 0;
                foreach (var item in active.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.Null) errors.Add($"Saved active placement {index} is null.");
                    else if (item.ValueKind != JsonValueKind.Object) errors.Add($"Saved active placement {index} must be an object.");
                    index++;
                }
            }

            if (!TryGetProperty(root, "storedPlacements", out var stored) || stored.ValueKind != JsonValueKind.Object)
                errors.Add("Saved storedPlacements must be an object.");
            else
            {
                var keys = new HashSet<string>(StringComparer.Ordinal);
                foreach (var property in stored.EnumerateObject())
                {
                    if (!keys.Add(property.Name)) errors.Add($"Saved stored widget '{property.Name}' is serialized more than once.");
                    if (property.Value.ValueKind == JsonValueKind.Null) errors.Add($"Saved stored widget '{property.Name}' is null.");
                    else if (property.Value.ValueKind != JsonValueKind.Object) errors.Add($"Saved stored widget '{property.Name}' must be an object.");
                }
            }
        }
        catch (JsonException exception)
        {
            errors.Add($"Saved layout JSON is malformed: {exception.Message}");
        }

        return errors;
    }

    private static bool TryGetProperty(JsonElement objectElement, string name, out JsonElement value)
    {
        foreach (var property in objectElement.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private string BuildRecoveryBackupPath(string directory)
        => Path.Combine(directory, $"{Path.GetFileNameWithoutExtension(FilePath)}.recovery-{DateTime.UtcNow:yyyyMMddTHHmmssfffZ}-{Guid.NewGuid():N}.json");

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
