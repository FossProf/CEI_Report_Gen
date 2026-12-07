using System.Text.Json.Serialization;
using CEI.ReportGenerator.Core.Services;

namespace CEI.ReportGenerator.Core.Models;

public sealed class Project
{
    public string Name { get; set; } = string.Empty;

    public string Number { get; set; } = string.Empty;

    public string Owner { get; set; } = string.Empty;

    public string ContractManager { get; set; } = string.Empty;

    public string GeneralContractor { get; set; } = string.Empty;

    public string LocationText { get; set; } = string.Empty;

    public double? LocationLatitude { get; set; }

    public double? LocationLongitude { get; set; }

    public string LocationTimeZoneId { get; set; } = string.Empty;

    public string FolderPath { get; set; } = string.Empty;

    public string TemplatePath { get; set; } = string.Empty;

    /// <summary>
    /// Path of the Special Inspector signature stored relative to the project root,
    /// for example "Signatures/anthony-wintergerst.png".
    /// </summary>
    public string InspectorSignaturePath { get; set; } = string.Empty;

    /// <summary>
    /// Path of the Project Manager signature stored relative to the project root,
    /// for example "Signatures/ben-zinninger.png".
    /// </summary>
    public string ProjectManagerSignaturePath { get; set; } = string.Empty;

    /// <summary>
    /// Name printed beneath the Special Inspector signature. When empty, the name
    /// is derived from the signature file name for backward compatibility.
    /// </summary>
    public string InspectorName { get; set; } = string.Empty;

    /// <summary>
    /// Name printed beneath the Project Manager signature. When empty, the name
    /// is derived from the signature file name for backward compatibility.
    /// </summary>
    public string ProjectManagerName { get; set; } = string.Empty;

    public int NextReportNumber { get; set; } = 1;

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    [JsonIgnore]
    public string? RelativeFolderPath { get; set; }

    [JsonIgnore]
    public string? RelativeTemplatePath { get; set; }

    [JsonIgnore]
    public string FilePath => Path.Combine(FolderPath, ProjectLayout.ProjectFileName);

    [JsonIgnore]
    public string SignatureFolderPath => Path.Combine(FolderPath, ProjectLayout.SignaturesFolderName);

    [JsonIgnore]
    public string? ResolvedInspectorSignaturePath
        => SignatureStore.Resolve(FolderPath, InspectorSignaturePath).FullPath;

    [JsonIgnore]
    public string? ResolvedProjectManagerSignaturePath
        => SignatureStore.Resolve(FolderPath, ProjectManagerSignaturePath).FullPath;

    [JsonIgnore]
    public string ResolvedInspectorDisplayName
        => ResolveSignatureDisplayName(InspectorName, InspectorSignaturePath);

    [JsonIgnore]
    public string ResolvedProjectManagerDisplayName
        => ResolveSignatureDisplayName(ProjectManagerName, ProjectManagerSignaturePath);

    [JsonIgnore]
    public bool HasResolvedLocation
        => !string.IsNullOrWhiteSpace(LocationText)
           && LocationLatitude.HasValue
           && LocationLongitude.HasValue
           && !string.IsNullOrWhiteSpace(LocationTimeZoneId);

    [JsonIgnore]
    public ProjectCoordinates? Coordinates
        => HasResolvedLocation
            ? new ProjectCoordinates(LocationLatitude!.Value, LocationLongitude!.Value, LocationTimeZoneId)
            : null;

    private static string ResolveSignatureDisplayName(string typedName, string signaturePath)
        => string.IsNullOrWhiteSpace(typedName)
            ? SignatureStore.DeriveDisplayName(signaturePath)
            : typedName.Trim();
}
