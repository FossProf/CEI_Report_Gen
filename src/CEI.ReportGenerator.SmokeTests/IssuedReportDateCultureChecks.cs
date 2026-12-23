using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using CEI.ReportGenerator.Core;
using CEI.ReportGenerator.Core.Models;
using CEI.ReportGenerator.Core.Services;
using CEI.ReportImporter.Core.Services;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using A = DocumentFormat.OpenXml.Drawing;

internal static class IssuedReportDateCultureChecks
{
    private static readonly string[] CultureNames = ["en-US", "en-GB", "de-DE", "fr-FR", "tr-TR", "ar-SA", "Invariant"];
    private static readonly DateTime[] Dates =
    [
        new(2024, 2, 3),
        new(2024, 2, 29),
        new(2024, 11, 23),
        new(2025, 1, 1)
    ];
    private static readonly string[] Formats = ["yyyy-MM-dd", "MMMM d, yyyy", "MM/dd/yyyy", "yyyy/mm/dd"];

    public static Task RunAsync(string templatePath, string smokeWorkspace)
    {
        Console.WriteLine("\n== Issued report date culture contracts ==");
        var root = Path.Combine(smokeWorkspace, "issued-report-date-culture");
        Directory.CreateDirectory(root);
        var mediaRoot = Path.Combine(root, "template-media");
        ZipFile.ExtractToDirectory(templatePath, mediaRoot, overwriteFiles: true);
        var media = Directory.GetFiles(Path.Combine(mediaRoot, "word", "media"))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
        if (media.Length < 3)
        {
            throw new InvalidDataException("The shipped template did not provide enough media fixtures.");
        }

        var defaultDocuments = 0;
        var explicitDocuments = 0;
        foreach (var cultureName in CultureNames)
        {
            foreach (var date in Dates)
            {
                GenerateAndVerify(templatePath, root, media, cultureName, date, null, ref defaultDocuments);
            }
        }

        foreach (var cultureName in CultureNames)
        {
            foreach (var format in Formats)
            {
                GenerateAndVerify(templatePath, root, media, cultureName, new DateTime(2024, 2, 3), format, ref explicitDocuments);
            }
        }

        VerifyCrossCultureFinalization(templatePath, root, media[0], media[1], media[2]);
        CompatibilityChecks.Assert(defaultDocuments == 28, "default date matrix generated 28 actual DOCX documents");
        CompatibilityChecks.Assert(explicitDocuments == 28, "explicit date matrix generated 28 actual DOCX documents");
        Console.WriteLine($"  Permanent date matrix documents: {defaultDocuments + explicitDocuments}");
        return Task.CompletedTask;
    }

    private static void GenerateAndVerify(
        string templatePath,
        string root,
        IReadOnlyList<string> media,
        string cultureName,
        DateTime date,
        string? format,
        ref int documentCount)
    {
        var culture = ResolveCulture(cultureName);
        var previous = CultureInfo.CurrentCulture;
        var previousUi = CultureInfo.CurrentUICulture;
        var suffix = format is null ? "default" : format.Replace('/', '_');
        var folder = Path.Combine(root, $"{cultureName}-{date:yyyyMMdd}-{suffix}");
        try
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
            var project = ProjectStore.Create(
                Path.Combine(folder, "Project"),
                "Müller SPIN Ω",
                "PRJ-Ω-42",
                "Ångström Owner",
                "Müller Contract",
                "合同会社",
                templatePath,
                media[0],
                media[1],
                inspectorName: "Zoë Inspector",
                projectManagerName: "李经理");
            var report = new InspectionReport
            {
                Number = 42,
                Date = date,
                Temperature = "72.5°F",
                Weather = "Partly cloudy",
                Locations = "Deck — façade",
                Inspectors = "Zoë Inspector",
                PersonnelOnSite = "3",
                DescriptionOfWork = "Reason: verify façade anchors ✓",
                DrawingsReviewed = "A-101",
                Observations = "Observation: naïve café Δ",
                NewDiscrepancies = "Results: none — 東京",
                PreviousDiscrepancies = "N/A",
                Photos = [new Photo { SourcePath = media[2], Caption = "Photo caption — façade ✓" }]
            };
            var output = Path.Combine(project.FolderPath, "generated.docx");
            ApplyDateFormatToTemporaryTemplate(project.TemplatePath, format);

            TemplateFiller.Generate(project, report, output, overwriteExistingOutput: true);
            using var document = WordprocessingDocument.Open(output, false);
            var body = document.MainDocumentPart?.Document?.Body
                ?? throw new InvalidDataException("Generated report has no document body.");
            var expectedDate = format is null
                ? date.ToString("MMMM d, yyyy", CultureInfo.GetCultureInfo("en-US"))
                : date.ToString(format.Replace("mm", "MM"), CultureInfo.GetCultureInfo("en-US"));
            AssertField(body, "Inspection Date:", expectedDate, $"{cultureName} {date:yyyy-MM-dd} {(format ?? "default")} date");
            AssertField(body, "Cornerstone Project No.:", "PRJ-Ω-42", $"{cultureName} report number input");
            AssertBodyContains(body, "72.5°F", $"{cultureName} temperature remains unchanged");
            AssertBodyContains(body, "Müller SPIN Ω", $"{cultureName} Unicode project name remains unchanged");
            AssertBodyContains(body, "Reason: verify façade anchors ✓", $"{cultureName} reason remains unchanged");
            AssertBodyContains(body, "Observation: naïve café Δ", $"{cultureName} observations remain unchanged");
            AssertBodyContains(body, "Results: none — 東京", $"{cultureName} results remain unchanged");
            AssertBodyContains(body, "Photo 1: Photo caption — façade ✓", $"{cultureName} photo caption remains unchanged");
            AssertBodyContains(body, "Zoë Inspector", $"{cultureName} inspector identification remains unchanged");
            CompatibilityChecks.VerifyValidation(document.MainDocumentPart!, 2, $"{cultureName} {(format ?? "default")} report");
            AssertPhotoAndSignatures(document, media[0], media[1], media[2], cultureName);
            var parsed = HistoricalDocumentParser.Parse(output);
            if (string.Equals(format, "yyyy/mm/dd", StringComparison.Ordinal))
            {
                CompatibilityChecks.Assert(!parsed.Success || parsed.Date != date.Date,
                    $"{cultureName} yyyy/mm/dd remains the existing unsupported historical date-format limitation");
            }
            else
            {
                CompatibilityChecks.Assert(parsed.Success && parsed.Date == date.Date && parsed.ReportNumber == 42,
                    $"{cultureName} {(format ?? "default")} generated document remains historically parseable");
            }
            documentCount++;
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
            CultureInfo.CurrentUICulture = previousUi;
            TryDelete(folder);
        }
    }

    private static void VerifyCrossCultureFinalization(string templatePath, string root, string inspector, string manager, string photo)
    {
        foreach (var cultureName in new[] { "ar-SA", "de-DE" })
        {
            var previous = CultureInfo.CurrentCulture;
            var previousUi = CultureInfo.CurrentUICulture;
            var folder = Path.Combine(root, "finalize-" + cultureName);
            try
            {
                CultureInfo.CurrentCulture = ResolveCulture(cultureName);
                CultureInfo.CurrentUICulture = ResolveCulture(cultureName);
                var project = ProjectStore.Create(Path.Combine(folder, "Project"), "Müller SPIN Ω", "PRJ-Ω-42", "Owner", "CM", "GC", templatePath, inspector, manager, inspectorName: "Zoë Inspector", projectManagerName: "李经理");
                var report = new InspectionReport
                {
                    Number = 42,
                    Date = new DateTime(2024, 2, 29),
                    Temperature = "72.5°F",
                    Weather = "Sunny",
                    Locations = "Deck — façade",
                    Inspectors = "Zoë Inspector",
                    PersonnelOnSite = "3",
                    DescriptionOfWork = "Reason: verify façade anchors ✓",
                    DrawingsReviewed = "A-101",
                    Observations = "Observation: naïve café Δ",
                    NewDiscrepancies = "Results: none — 東京",
                    PreviousDiscrepancies = "N/A",
                    Photos = [new Photo { SourcePath = photo, Caption = "Photo caption — façade ✓" }]
                };
                var preview = ReportGenerator.GenerateDraft(project, report).OutputPath;
                ReportGenerator.FinalizeReport(project, report, preview);
                var finalPath = ProjectLayout.FinalReportPath(project, report);
                CompatibilityChecks.Assert(File.Exists(finalPath), $"{cultureName} final report exists");
                CompatibilityChecks.Assert(Path.GetFileName(finalPath).StartsWith("2024-02-29 ", StringComparison.Ordinal), $"{cultureName} final filename remains Gregorian");
                using var document = WordprocessingDocument.Open(finalPath, false);
                var body = document.MainDocumentPart!.Document!.Body!;
                AssertField(body, "Inspection Date:", "2024-02-29", $"{cultureName} finalized report date uses the shipped explicit ISO format");
                var parsed = HistoricalDocumentParser.Parse(finalPath);
                CompatibilityChecks.Assert(parsed.Success && parsed.Date == new DateTime(2024, 2, 29) && parsed.ReportNumber == 42,
                    $"{cultureName} finalized document remains historically parseable");
                CompatibilityChecks.Assert(report.Status == ReportStatus.Final, $"{cultureName} report status finalized");
                CompatibilityChecks.Assert(report.OutputFileName == Path.GetFileName(finalPath), $"{cultureName} stored final report reference remains intact");
                CompatibilityChecks.Assert(Directory.Exists(ProjectLayout.ReportFolder(project, 42)), $"{cultureName} report storage directory remains present");
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
                CultureInfo.CurrentUICulture = previousUi;
                TryDelete(folder);
            }
        }
    }

    private static void ApplyDateFormatToTemporaryTemplate(string templatePath, string? format)
    {
        using var document = WordprocessingDocument.Open(templatePath, true);
        var body = document.MainDocumentPart?.Document?.Body
            ?? throw new InvalidDataException("Temporary template has no body.");
        var labelCell = body.Descendants<TableCell>().First(cell =>
            string.Concat(cell.Descendants<Text>().Select(text => text.Text)).Contains("Inspection Date:", StringComparison.Ordinal));
        var valueCell = labelCell.ElementsAfter().OfType<TableCell>().First();
        var paragraph = valueCell.Descendants<Paragraph>().First();
        foreach (var run in paragraph.Elements<Run>().ToList())
        {
            run.Remove();
        }

        var placeholder = format is null ? "{project.report.date}" : $"{{project.report.date;{format}}}";
        paragraph.AppendChild(new Run(new Text(placeholder)));
        document.MainDocumentPart.Document.Save();
    }

    private static void AssertField(Body body, string label, string expected, string scenario)
    {
        var paragraphs = body.Descendants<Paragraph>()
            .Select(paragraph => string.Concat(paragraph.Descendants<Text>().Select(text => text.Text)))
            .ToList();
        var index = paragraphs.IndexOf(label);
        var actual = index >= 0 && index + 1 < paragraphs.Count ? paragraphs[index + 1] : null;
        CompatibilityChecks.Assert(actual == expected, actual == expected
            ? scenario
            : $"{scenario}: expected '{expected}', got '{actual}'");
    }

    private static void AssertBodyContains(Body body, string expected, string scenario)
    {
        var bodyText = string.Concat(body.Descendants<Text>().Select(text => text.Text));
        CompatibilityChecks.Assert(bodyText.Contains(expected, StringComparison.Ordinal), scenario);
    }

    private static void AssertPhotoAndSignatures(WordprocessingDocument document, string inspector, string manager, string photo, string scenario)
    {
        var part = document.MainDocumentPart!;
        var body = part.Document!.Body!;
        var blips = body.Descendants<A.Blip>().ToList();
        CompatibilityChecks.Assert(blips.Count >= 3, $"{scenario} embeds photo and two signatures");
        var hashes = blips.Select(blip =>
        {
            using var stream = ((ImagePart)part.GetPartById(blip.Embed!)).GetStream();
            return Convert.ToHexString(SHA256.HashData(stream));
        }).ToList();
        CompatibilityChecks.Assert(hashes.Contains(CompatibilityChecks.FileHash(inspector)), $"{scenario} preserves inspector signature content");
        CompatibilityChecks.Assert(hashes.Contains(CompatibilityChecks.FileHash(manager)), $"{scenario} preserves project manager signature content");
        CompatibilityChecks.Assert(hashes.Contains(CompatibilityChecks.FileHash(photo)), $"{scenario} preserves embedded photo content");
    }

    private static CultureInfo ResolveCulture(string name)
        => name == "Invariant" ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(name);

    private static void TryDelete(string path)
    {
        if (!Directory.Exists(path))
        {
            return;
        }

        Directory.Delete(path, recursive: true);
        CompatibilityChecks.Assert(!Directory.Exists(path), "temporary issued-report fixture cleanup completed");
    }
}
