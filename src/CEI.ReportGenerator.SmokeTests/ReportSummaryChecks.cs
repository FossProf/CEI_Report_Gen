using CEI.ReportGenerator.Core.Models;
using CEI.ReportGenerator.Core.Services;
using CEI.ReportGenerator.Core;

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
        Directory.CreateDirectory(Path.Combine(reportsFolder, ".abandoned-delete-123"));
        Directory.CreateDirectory(Path.Combine(reportsFolder, "preview"));
        File.WriteAllText(Path.Combine(reportsFolder, ".abandoned-delete-123", "sentinel.txt"), "preserve");

        var projectBytes = File.ReadAllBytes(project.FilePath);
        var reportBytes = File.ReadAllBytes(ProjectLayout.ReportFilePath(project, 1));
        var beforeEntries = Directory.GetFileSystemEntries(projectFolder, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(projectFolder, path))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();

        var result = ReportStore.LoadReportSummaries(project);
        Assert(result.Status == ReportSummaryLoadStatus.Success, "summary load succeeds for valid reports");
        Assert(result.Reports.Count == 2, "summary load returns valid numeric reports only");
        Assert(result.Reports.Any(report => report.Number == 1 && report.Date == new DateTime(2026, 1, 15) && report.Status == ReportStatus.Final), "summary preserves report number, date and status");
        Assert(!result.Reports.Any(report => report.Number == 0), "non-report directories are excluded");
        Assert(File.Exists(Path.Combine(reportsFolder, ".abandoned-delete-123", "sentinel.txt")), "abandoned-delete sentinel remains unchanged");
        Assert(projectBytes.SequenceEqual(File.ReadAllBytes(project.FilePath)), "project metadata bytes remain unchanged");
        Assert(reportBytes.SequenceEqual(File.ReadAllBytes(ProjectLayout.ReportFilePath(project, 1))), "report metadata bytes remain unchanged");
        var afterEntries = Directory.GetFileSystemEntries(projectFolder, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(projectFolder, path))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();
        Assert(beforeEntries.SequenceEqual(afterEntries), "summary load creates no project or report files");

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

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("FAIL: " + message);
        Console.WriteLine("PASS: " + message);
    }
}
