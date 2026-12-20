using System.Globalization;
using CEI.ReportGenerator.Core;
using CEI.ReportGenerator.Core.Models;
using CEI.ReportGenerator.Core.Services;

internal static class FilenameCultureChecks
{
    private static readonly string[] CultureNames = ["en-US", "en-GB", "de-DE", "fr-FR", "tr-TR", "ar-SA", "Invariant"];

    public static void Run()
    {
        Console.WriteLine("\n== Culture-independent final report filenames ==");
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            var project = new Project { Name = "Müller SPIN Ω", FolderPath = "synthetic" };
            var cases = new[]
            {
                (new DateTime(2024, 2, 3), "2024-02-03"),
                (new DateTime(2024, 2, 29), "2024-02-29"),
                (new DateTime(2024, 11, 23), "2024-11-23"),
                (new DateTime(2025, 1, 1), "2025-01-01")
            };

            foreach (var cultureName in CultureNames)
            {
                var culture = cultureName == "Invariant" ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(cultureName);
                CultureInfo.CurrentCulture = culture;
                CultureInfo.CurrentUICulture = culture;
                if (cultureName == "ar-SA")
                {
                    CompatibilityChecks.Assert(culture.DateTimeFormat.Calendar is UmAlQuraCalendar, "ar-SA uses the expected non-Gregorian Um Al Qura calendar");
                }

                foreach (var (date, expectedDate) in cases)
                {
                    var report = new InspectionReport { Number = 12, Date = date };
                    var fileName = ProjectLayout.DefaultReportFileName(project, report);
                    var expected = $"{expectedDate} Müller SPIN Ω SPIN Report #12.docx";
                    CompatibilityChecks.Assert(fileName == expected, $"{cultureName}: Gregorian filename for {expectedDate}");
                    CompatibilityChecks.Assert(ProjectLayout.ReportFolder(project, report.Number).EndsWith("Reports\\0012", StringComparison.Ordinal), $"{cultureName}: storage directory remains 0012");
                }

                var punctuationReport = new InspectionReport { Number = 12, Date = new DateTime(2024, 2, 3) };
                var punctuationName = ProjectLayout.DefaultReportFileName(project, punctuationReport);
                CompatibilityChecks.Assert(punctuationName.EndsWith("SPIN Report #12.docx", StringComparison.Ordinal), $"{cultureName}: punctuation, number and extension remain unchanged");
            }

            var before = DateTime.Today;
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ar-SA");
            var fallbackReport = new InspectionReport { Number = 12, Date = default };
            var fallbackName = ProjectLayout.DefaultReportFileName(project, fallbackReport);
            var after = DateTime.Today;
            var fallbackDate = fallbackName[..10];
            CompatibilityChecks.Assert(
                fallbackDate == before.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                || fallbackDate == after.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                "fallback branch uses the local Gregorian date without midnight flakiness");

            var legacyRoot = Path.Combine(Path.GetTempPath(), "spin_filename_legacy_" + Guid.NewGuid().ToString("N"));
            var legacyProject = new Project { Name = "Müller SPIN Ω", FolderPath = legacyRoot };
            var legacyReport = new InspectionReport
            {
                Number = 12,
                Date = new DateTime(2024, 2, 3),
                Status = ReportStatus.Final,
                OutputFileName = "1445-07-22 Müller SPIN Ω SPIN Report #12.docx"
            };
            var legacyJsonPath = ProjectLayout.ReportFilePath(legacyProject, legacyReport.Number);
            var legacyDocxPath = Path.Combine(ProjectLayout.ReportFolder(legacyProject, legacyReport.Number), legacyReport.OutputFileName);
            JsonStore.Save(legacyJsonPath, legacyReport);
            var legacyBytes = new byte[] { 0x50, 0x4B, 0x03, 0x04, 0x11, 0x22 };
            File.WriteAllBytes(legacyDocxPath, legacyBytes);
            var beforeJson = File.ReadAllBytes(legacyJsonPath);
            var loadedLegacy = ReportStore.LoadReport(legacyProject, legacyReport.Number);
            CompatibilityChecks.Assert(loadedLegacy?.OutputFileName == legacyReport.OutputFileName, "legacy finalized report keeps its stored filename reference");
            CompatibilityChecks.Assert(File.ReadAllBytes(legacyDocxPath).SequenceEqual(legacyBytes), "legacy finalized report bytes remain unchanged during lookup");
            CompatibilityChecks.Assert(File.ReadAllBytes(legacyJsonPath).SequenceEqual(beforeJson), "legacy report metadata bytes remain unchanged during lookup");
            Directory.Delete(legacyRoot, recursive: true);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }
}
