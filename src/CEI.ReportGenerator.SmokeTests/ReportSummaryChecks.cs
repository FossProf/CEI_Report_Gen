using CEI.ReportGenerator.Core.Models;
using CEI.ReportGenerator.Core.Services;
using CEI.ReportGenerator.Core;
using static CompatibilityChecks;

internal static class ReportSummaryChecks
{
    public static void Run(string workspace)
    {
        var root = Path.Combine(workspace, "report-summary-tests");
        Directory.CreateDirectory(root);

        var projectFolder = Path.Combine(root, "project");
        Directory.CreateDirectory(projectFolder);
        var project = new Project { Name = "Synthetic", FolderPath = projectFolder };
        JsonStore.Save(project.FilePath, project);
        var reportsFolder = ProjectLayout.ReportsFolder(project);
        Directory.CreateDirectory(reportsFolder);

        SaveReport(reportsFolder, 1, new DateTime(2026, 1, 15), ReportStatus.Final);
        SaveReport(reportsFolder, 2, new DateTime(2026, 2, 20), ReportStatus.Draft);
        var deletingFolder = Path.Combine(reportsFolder, ".0001.deleting.0123456789abcdef0123456789abcdef");
        Directory.CreateDirectory(deletingFolder);
        Directory.CreateDirectory(Path.Combine(reportsFolder, "preview"));
        File.WriteAllText(Path.Combine(deletingFolder, "sentinel.txt"), "preserve");

        var projectBytes = File.ReadAllBytes(project.FilePath);
        var reportBytes = File.ReadAllBytes(ProjectLayout.ReportFilePath(project, 1));
        var beforeInventory = Inventory(projectFolder);

        var result = ReportStore.LoadReportSummaries(project);
        Assert(result.Status == ReportSummaryLoadStatus.Success, "summary load succeeds for valid reports");
        Assert(result.Reports.Count == 2, "summary load returns valid numeric reports only");
        Assert(result.Reports.Any(report => report.Number == 1 && report.Date == new DateTime(2026, 1, 15) && report.Status == ReportStatus.Final), "summary preserves report number, date and status");
        Assert(!result.Reports.Any(report => report.Number == 0), "non-report directories are excluded");
        Assert(Directory.Exists(deletingFolder), "production-compatible deleting directory remains unchanged");
        Assert(File.ReadAllText(Path.Combine(deletingFolder, "sentinel.txt")) == "preserve", "deleting sentinel bytes remain unchanged");
        Assert(projectBytes.SequenceEqual(File.ReadAllBytes(project.FilePath)), "project metadata bytes remain unchanged");
        Assert(reportBytes.SequenceEqual(File.ReadAllBytes(ProjectLayout.ReportFilePath(project, 1))), "report metadata bytes remain unchanged");
        var afterInventory = Inventory(projectFolder);
        Assert(beforeInventory.SequenceEqual(afterInventory), "summary load preserves complete relative path and SHA-256 inventory");

        var operationalFolder = Path.Combine(root, "operational-cleanup");
        var operationalProject = new Project { Name = "Operational", FolderPath = operationalFolder };
        var operationalDeleting = Path.Combine(ProjectLayout.ReportsFolder(operationalProject), ".0001.deleting.0123456789abcdef0123456789abcdef");
        Directory.CreateDirectory(operationalDeleting);
        File.WriteAllText(Path.Combine(operationalDeleting, "sentinel.txt"), "remove");
        _ = ReportStore.LoadAllReports(operationalProject);
        Assert(!Directory.Exists(operationalDeleting), "operational report loading retains established deleting-folder cleanup");

        var emptyFolder = Path.Combine(root, "empty");
        Directory.CreateDirectory(emptyFolder);
        var empty = ReportStore.LoadReportSummaries(new Project { FolderPath = emptyFolder });
        Assert(empty.Status == ReportSummaryLoadStatus.Empty && empty.Reports.Count == 0, "missing Reports folder is an empty result");

        var malformedFolder = Path.Combine(root, "malformed");
        Directory.CreateDirectory(Path.Combine(malformedFolder, ProjectLayout.ReportsFolderName, "1"));
        File.WriteAllText(Path.Combine(malformedFolder, ProjectLayout.ReportsFolderName, "1", ProjectLayout.ReportJsonFileName), "{ malformed");
        Directory.CreateDirectory(Path.Combine(malformedFolder, ProjectLayout.ReportsFolderName, "2"));
        SaveReport(Path.Combine(malformedFolder, ProjectLayout.ReportsFolderName), 2, new DateTime(2026, 3, 1), ReportStatus.Draft);
        var partial = ReportStore.LoadReportSummaries(new Project { FolderPath = malformedFolder });
        Assert(partial.Status == ReportSummaryLoadStatus.Partial && partial.Reports.Count == 1, "mixed valid and malformed metadata returns partial results");

        var invalidIdentityFolder = Path.Combine(root, "invalid-identity");
        var invalidIdentityReports = Path.Combine(invalidIdentityFolder, ProjectLayout.ReportsFolderName);
        Directory.CreateDirectory(Path.Combine(invalidIdentityReports, "0003"));
        JsonStore.Save(Path.Combine(invalidIdentityReports, "0003", ProjectLayout.ReportJsonFileName), new InspectionReport { Number = 4, Date = DateTime.Today });
        var invalidIdentity = ReportStore.LoadReportSummaries(new Project { FolderPath = invalidIdentityFolder });
        Assert(invalidIdentity.Reports.Count == 0 && invalidIdentity.Issues.Count == 1, "directory and metadata identity mismatch is diagnosed");

        var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        var threw = false;
        try { _ = ReportStore.LoadReportSummaries(project, cancelled.Token); }
        catch (OperationCanceledException) { threw = true; }
        Assert(threw, "cancellation before enumeration is honored");

        var missingMetadata = ProjectStore.Load(Path.Combine(root, "missing-project"));
        Assert(missingMetadata is null, "missing project metadata remains unavailable without creation");
        var invalidMetadataFolder = Path.Combine(root, "invalid-project");
        Directory.CreateDirectory(invalidMetadataFolder);
        File.WriteAllText(Path.Combine(invalidMetadataFolder, ProjectLayout.ProjectFileName), "{ malformed");
        var malformedRejected = false;
        try { _ = ProjectStore.Load(invalidMetadataFolder); }
        catch (System.Text.Json.JsonException) { malformedRejected = true; }
        Assert(malformedRejected, "malformed project metadata is rejected without repair");
    }

    private static void SaveReport(string reportsFolder, int number, DateTime date, ReportStatus status)
    {
        var folder = Path.Combine(reportsFolder, ProjectLayout.FormatStorageReportNumber(number));
        Directory.CreateDirectory(folder);
        JsonStore.Save(Path.Combine(folder, ProjectLayout.ReportJsonFileName), new InspectionReport { Number = number, Date = date, Status = status });
    }

    private static IReadOnlyList<string> Inventory(string root)
        => Directory.GetFiles(root, "*", SearchOption.AllDirectories)
            .Select(path => $"{Path.GetRelativePath(root, path)}|{Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path)))}")
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();
}
