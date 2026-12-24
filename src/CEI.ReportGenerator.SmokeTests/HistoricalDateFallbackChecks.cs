using System.Globalization;
using System.IO.Compression;
using CEI.ReportGenerator.Core.Models;
using CEI.ReportGenerator.Core;
using CEI.ReportGenerator.Core.Services;
using CEI.ReportImporter.Core.Models;
using CEI.ReportImporter.Core.Services;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

internal static class HistoricalDateFallbackChecks
{
    private const string FallbackWarning = "Inspection date was inferred from the filename.";
    private static readonly string[] Cultures = ["en-US", "de-DE", "ar-SA"];
    private static readonly string[] Inputs = ["<missing>", "", "   ", "Not a date", "2024-02-30", "2023-02-29", "2024-13-01", "03.02.2024"];

    public static Task RunAsync(string templatePath, string smokeWorkspace)
    {
        Console.WriteLine("\n== Historical date fallback warning correction ==");
        var root = Path.Combine(smokeWorkspace, "historical-date-fallback");
        Directory.CreateDirectory(root);
        var mediaRoot = Path.Combine(root, "media");
        ZipFile.ExtractToDirectory(templatePath, mediaRoot, overwriteFiles: true);
        var media = Directory.GetFiles(Path.Combine(mediaRoot, "word", "media")).OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
        var documents = 0;

        foreach (var cultureName in Cultures)
        {
            var previous = CultureInfo.CurrentCulture;
            var previousUi = CultureInfo.CurrentUICulture;
            try
            {
                var culture = CultureInfo.GetCultureInfo(cultureName);
                CultureInfo.CurrentCulture = culture;
                CultureInfo.CurrentUICulture = culture;
                CompatibilityChecks.Assert(
                    cultureName != "ar-SA" || culture.DateTimeFormat.Calendar is UmAlQuraCalendar,
                    $"{cultureName}: active calendar is characterized");

                foreach (var input in Inputs)
                {
                    var parsed = GenerateAndParse(templatePath, media, root, cultureName, input, "2024-02-03 Synthetic Project SPIN Report #42.docx", ref documents);
                    AssertFallback(parsed, cultureName, input);
                }
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
                CultureInfo.CurrentUICulture = previousUi;
            }
        }

        RunSlashDateControls(templatePath, media, root, ref documents);
        RunControls(templatePath, media, root, ref documents);
        VerifyPersistedImport(templatePath, media, root, ref documents);
        Console.WriteLine($"  Synthetic fallback documents: {documents}");
        return Task.CompletedTask;
    }

    private static void AssertFallback(HistoricalReportParseResult parsed, string cultureName, string input)
    {
        var label = $"{cultureName} fallback {(input == "<missing>" ? "missing" : input)}";
        CompatibilityChecks.Assert(parsed.Status == HistoricalReportParseStatus.ParsedWithWarnings, $"{label}: ParsedWithWarnings");
        CompatibilityChecks.Assert(parsed.Date == new DateTime(2024, 2, 3) && parsed.ReportNumber == 42, $"{label}: inferred date and report number");
        CompatibilityChecks.Assert(parsed.FieldExtractions.InspectionDate.Source == "Filename", $"{label}: date source is Filename");
        CompatibilityChecks.Assert(parsed.FieldExtractions.InspectionDate.Confidence == ExtractionConfidence.Medium, $"{label}: medium date confidence");
        CompatibilityChecks.Assert(parsed.FieldExtractions.InspectionDate.Candidates.Any(candidate => candidate.Value == new DateTime(2024, 2, 3) && candidate.Source == "Filename"), $"{label}: filename date candidate retained");
        CompatibilityChecks.Assert(parsed.FieldExtractions.InspectionDate.Warnings.Count(warning => warning == FallbackWarning) == 1, $"{label}: one field fallback warning");
        CompatibilityChecks.Assert(parsed.Warnings.Count(warning => warning == FallbackWarning) == 1, $"{label}: one top-level fallback warning");
        CompatibilityChecks.Assert(parsed.Request?.Warnings.Count(warning => warning == FallbackWarning) == 1, $"{label}: one import-request fallback warning");
        CompatibilityChecks.Assert(parsed.OverallConfidence == HistoricalConfidenceLevel.High, $"{label}: existing overall-confidence behavior preserved");
    }

    private static void RunControls(string templatePath, IReadOnlyList<string> media, string root, ref int documents)
    {
        Console.WriteLine("  Non-regression controls");
        var matching = GenerateAndParse(templatePath, media, root, "en-US", "2024-02-03", "2024-02-03 Synthetic Project SPIN Report #42.docx", ref documents);
        CompatibilityChecks.Assert(matching.Status == HistoricalReportParseStatus.Parsed && matching.FieldExtractions.InspectionDate.Source == "Filename + inspection date field", "matching document/filename remains high-confidence Parsed");
        CompatibilityChecks.Assert(!matching.Warnings.Contains(FallbackWarning, StringComparer.Ordinal), "matching date has no fallback warning");

        var conflict = GenerateAndParse(templatePath, media, root, "en-US", "2024-02-03", "2024-02-04 Synthetic Project SPIN Report #42.docx", ref documents);
        CompatibilityChecks.Assert(conflict.Date == new DateTime(2024, 2, 3) && conflict.Status == HistoricalReportParseStatus.ParsedWithWarnings, "conflicting filename keeps document date and warning status");
        CompatibilityChecks.Assert(conflict.Warnings.Count(warning => warning.Contains("mismatch", StringComparison.OrdinalIgnoreCase)) == 1, "conflicting filename preserves one mismatch warning");
        CompatibilityChecks.Assert(!conflict.Warnings.Contains(FallbackWarning, StringComparer.Ordinal), "valid document date has no fallback warning");

        var validNoFilename = GenerateAndParse(templatePath, media, root, "en-US", "2024-02-03", "Legacy report #42.docx", ref documents);
        CompatibilityChecks.Assert(validNoFilename.Date == new DateTime(2024, 2, 3) && validNoFilename.FieldExtractions.InspectionDate.Source.Contains("Table field", StringComparison.Ordinal), "valid document date wins without valid filename date");
        CompatibilityChecks.Assert(!validNoFilename.Warnings.Contains(FallbackWarning, StringComparer.Ordinal), "valid document without filename has no fallback warning");

        var missingNoFilename = GenerateAndParse(templatePath, media, root, "en-US", "<missing>", "Legacy report #42.docx", ref documents);
        CompatibilityChecks.Assert(missingNoFilename.Status == HistoricalReportParseStatus.Failed && missingNoFilename.Date is null, "missing date and filename date preserve failed identity behavior");

        var unrelated = GenerateAndParse(templatePath, media, root, "en-US", "2024-02-03", "2024-02-03 Synthetic Project SPIN Report #42.docx", ref documents, weather: "");
        CompatibilityChecks.Assert(unrelated.Warnings.Contains("Missing weather.", StringComparer.Ordinal) && !unrelated.Warnings.Contains(FallbackWarning, StringComparer.Ordinal), "unrelated warning remains without fallback warning");

        var invalidUnrelated = GenerateAndParse(templatePath, media, root, "en-US", "Not a date", "2024-02-03 Synthetic Project SPIN Report #42.docx", ref documents, weather: "");
        CompatibilityChecks.Assert(invalidUnrelated.Warnings.Contains("Missing weather.", StringComparer.Ordinal), "invalid date preserves unrelated warning");
        CompatibilityChecks.Assert(invalidUnrelated.Warnings.Count(warning => warning == FallbackWarning) == 1, "invalid date has no duplicate fallback warning");
        CompatibilityChecks.Assert(invalidUnrelated.ReportNumber == 42, "fallback controls preserve report number extraction");
    }

    private static void RunSlashDateControls(string templatePath, IReadOnlyList<string> media, string root, ref int documents)
    {
        Console.WriteLine("  yyyy/MM/dd compatibility controls");
        foreach (var cultureName in Cultures)
        {
            var previous = CultureInfo.CurrentCulture;
            var previousUi = CultureInfo.CurrentUICulture;
            try
            {
                var culture = CultureInfo.GetCultureInfo(cultureName);
                CultureInfo.CurrentCulture = culture;
                CultureInfo.CurrentUICulture = culture;
                CompatibilityChecks.Assert(cultureName != "ar-SA" || culture.DateTimeFormat.Calendar is UmAlQuraCalendar,
                    $"{cultureName}: slash-date controls use the characterized calendar");

                foreach (var value in new[] { "2024/02/03", "2024/02/29", "2024/11/23", "2025/01/01" })
                {
                    var expected = DateTime.ParseExact(value, "yyyy/MM/dd", CultureInfo.InvariantCulture);
                    var parsed = GenerateAndParse(templatePath, media, root, cultureName, value,
                        $"{value.Replace('/', '-')} Synthetic Project SPIN Report #42.docx", ref documents);
                    CompatibilityChecks.Assert(parsed.Success && parsed.Date == expected && parsed.ReportNumber == 42,
                        $"{cultureName} valid {value} parses as the literal Gregorian date");
                    CompatibilityChecks.Assert(!parsed.Warnings.Contains(FallbackWarning, StringComparer.Ordinal),
                        $"{cultureName} valid {value} has no filename fallback warning");
                }

                var matching = GenerateAndParse(templatePath, media, root, cultureName, "2024/02/03",
                    "2024-02-03 Synthetic Project SPIN Report #42.docx", ref documents);
                CompatibilityChecks.Assert(matching.Date == new DateTime(2024, 2, 3) && matching.Status == HistoricalReportParseStatus.Parsed,
                    $"{cultureName} valid slash date with matching filename preserves precedence");

                var conflict = GenerateAndParse(templatePath, media, root, cultureName, "2024/02/03",
                    "2024-02-04 Synthetic Project SPIN Report #42.docx", ref documents);
                CompatibilityChecks.Assert(conflict.Date == new DateTime(2024, 2, 3) && conflict.Status == HistoricalReportParseStatus.ParsedWithWarnings,
                    $"{cultureName} valid slash date with conflicting filename keeps document date");
                CompatibilityChecks.Assert(conflict.FieldExtractions.InspectionDate.Warnings.Contains("Filename and document inspection dates do not match.", StringComparer.Ordinal),
                    $"{cultureName} conflict retains field-level date warning wording");
                CompatibilityChecks.Assert(conflict.Warnings.Any(warning => warning.StartsWith("Filename/document mismatch for inspection date:", StringComparison.Ordinal)),
                    $"{cultureName} conflict retains top-level mismatch warning wording");
                CompatibilityChecks.Assert(!conflict.Warnings.Contains(FallbackWarning, StringComparer.Ordinal),
                    $"{cultureName} conflict has no filename fallback warning");

                var noFilename = GenerateAndParse(templatePath, media, root, cultureName, "2024/02/03", "Legacy report #42.docx", ref documents);
                CompatibilityChecks.Assert(noFilename.Date == new DateTime(2024, 2, 3) && noFilename.ReportNumber == 42,
                    $"{cultureName} valid slash date without valid filename remains usable");
                CompatibilityChecks.Assert(!noFilename.Warnings.Contains(FallbackWarning, StringComparer.Ordinal),
                    $"{cultureName} valid slash date without filename has no fallback warning");

                foreach (var invalid in new[] { "2024/02/30", "2023/02/29", "2024/13/01" })
                {
                    var fallback = GenerateAndParse(templatePath, media, root, cultureName, invalid,
                        "2024-02-03 Synthetic Project SPIN Report #42.docx", ref documents);
                    AssertFallback(fallback, cultureName, invalid);
                    var failed = GenerateAndParse(templatePath, media, root, cultureName, invalid, "Legacy report #42.docx", ref documents);
                    CompatibilityChecks.Assert(failed.Status == HistoricalReportParseStatus.Failed && failed.Date is null,
                        $"{cultureName} invalid {invalid} without filename remains failed");
                }

                var absent = GenerateAndParse(templatePath, media, root, cultureName, "<absent>",
                    "2024-02-03 Synthetic Project SPIN Report #42.docx", ref documents);
                AssertFallback(absent, cultureName, "absent date field");
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
                CultureInfo.CurrentUICulture = previousUi;
            }
        }
    }

    private static void VerifyPersistedImport(string templatePath, IReadOnlyList<string> media, string root, ref int documents)
    {
        var parsed = GenerateAndParse(templatePath, media, root, "en-US", "Not a date", "2024-02-03 Synthetic Project SPIN Report #42.docx", ref documents, "Sunny", true, out var project, out var output);
        var beforeHash = CompatibilityChecks.FileHash(output);
        var result = HistoricalReportImportService.Import(project!, parsed.Request!);
        var metadataPath = ProjectLayout.ImportMetadataPath(project!, 42);
        var metadata = JsonStore.Load<HistoricalImportMetadata>(metadataPath);
        var storedWarnings = metadata?.Warnings ?? [];
        CompatibilityChecks.Assert(result.Status == HistoricalReportImportStatus.Imported, "fallback import succeeds through production persistence API");
        var storedReport = ReportStore.LoadReport(project!, 42);
        CompatibilityChecks.Assert(storedReport?.Number == 42 && storedReport.Date == new DateTime(2024, 2, 3), "persisted report number and Gregorian date are correct");
        CompatibilityChecks.Assert(metadata?.SourceFileName == Path.GetFileName(output), "persisted source filename is retained");
        CompatibilityChecks.Assert(metadata?.SourceSha256 == beforeHash.ToLowerInvariant(), "persisted source SHA-256 matches independently calculated source hash");
        CompatibilityChecks.Assert(storedWarnings.Count(warning => warning == FallbackWarning) == 1, "persisted import metadata contains one fallback warning");
        CompatibilityChecks.Assert(CompatibilityChecks.FileHash(output) == beforeHash, "source document bytes remain unchanged after import");
    }

    private static HistoricalReportParseResult GenerateAndParse(
        string templatePath,
        IReadOnlyList<string> media,
        string root,
        string cultureName,
        string dateValue,
        string fileName,
        ref int documents,
        string weather,
        bool keepProject,
        out Project? projectOut,
        out string outputOut)
    {
        var folder = Path.Combine(root, $"{cultureName}-{documents:D3}");
        projectOut = null;
        outputOut = string.Empty;
        var project = ProjectStore.Create(Path.Combine(folder, "Project"), "Synthetic Project", "UAT-001", "Owner", "CM", "GC", templatePath, media[0], media[1], inspectorName: "Zoë Inspector", projectManagerName: "李经理");
        projectOut = keepProject ? project : null;
        ApplyDate(project.TemplatePath, dateValue);
        var report = new InspectionReport
        {
            Number = 42,
            Date = new DateTime(2024, 2, 3),
            Temperature = "72.5°F",
            Weather = weather,
            Locations = "Gridline 2",
            Inspectors = "Zoë Inspector",
            PersonnelOnSite = "3",
            DescriptionOfWork = "Synthetic UAT work",
            DrawingsReviewed = "A-101",
            Observations = "Synthetic observation",
            NewDiscrepancies = "None",
            PreviousDiscrepancies = "N/A",
            Photos = [new Photo { SourcePath = media[2], Caption = "Synthetic photo" }]
        };
        outputOut = Path.Combine(project.FolderPath, fileName);
        TemplateFiller.Generate(project, report, outputOut, overwriteExistingOutput: true);
        var parsed = HistoricalDocumentParser.Parse(outputOut);
        documents++;
        if (!keepProject)
        {
            Directory.Delete(folder, recursive: true);
        }
        return parsed;
    }

    private static HistoricalReportParseResult GenerateAndParse(
        string templatePath,
        IReadOnlyList<string> media,
        string root,
        string cultureName,
        string dateValue,
        string fileName,
        ref int documents,
        string weather = "Sunny")
        => GenerateAndParse(templatePath, media, root, cultureName, dateValue, fileName, ref documents, weather, false, out _, out _);

    private static void ApplyDate(string templatePath, string value)
    {
        using var document = WordprocessingDocument.Open(templatePath, true);
        var body = document.MainDocumentPart?.Document?.Body ?? throw new InvalidDataException("Synthetic template has no body.");
        var labelCell = body.Descendants<TableCell>().First(cell => string.Concat(cell.Descendants<Text>().Select(text => text.Text)).Contains("Inspection Date:", StringComparison.Ordinal));
        var valueCell = labelCell.ElementsAfter().OfType<TableCell>().First();
        var paragraph = valueCell.Descendants<Paragraph>().First();
        foreach (var run in paragraph.Elements<Run>().ToList()) run.Remove();
        if (value == "<absent>")
        {
            valueCell.Remove();
        }
        else if (value != "<missing>")
        {
            paragraph.AppendChild(new Run(new Text(value)));
        }
        document.MainDocumentPart.Document.Save();
    }
}
