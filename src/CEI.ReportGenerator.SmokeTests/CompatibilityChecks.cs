using System.Security.Cryptography;
using System.Text.RegularExpressions;
using CEI.ReportGenerator.Core.Models;
using CEI.ReportGenerator.Core.Services;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;
using A = DocumentFormat.OpenXml.Drawing;

internal static class CompatibilityChecks
{
    public static int AssertionCount { get; private set; }

    public static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException($"Assertion failed: {message}");

        AssertionCount++;
        Console.WriteLine($"  ok: {message}");
    }

    public static string FileHash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    public static Dictionary<string, string> Snapshot(string root) =>
        Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .ToDictionary(path => Path.GetRelativePath(root, path), FileHash, StringComparer.Ordinal);

    public static void AssertUnchanged(string root, Dictionary<string, string> before, string operation)
    {
        var after = Snapshot(root);
        var changed = before.Keys.Union(after.Keys)
            .Where(path => before.GetValueOrDefault(path) != after.GetValueOrDefault(path)).ToList();
        Assert(changed.Count == 0, changed.Count == 0
            ? $"{operation}: all {before.Count} file hashes preserved"
            : $"{operation}: changed files: {string.Join(", ", changed)}");
    }

    public static MainDocumentPart RequireMainPart(WordprocessingDocument document) =>
        document.MainDocumentPart ?? throw new InvalidDataException("Fixture is missing its main document part.");

    public static Document RequireDocumentRoot(MainDocumentPart part) =>
        part.Document ?? throw new InvalidDataException($"Fixture is missing the document root in {part.Uri}.");

    public static Body RequireBody(Document root) =>
        root.Body ?? throw new InvalidDataException("Fixture is missing the main document body.");

    // Six distinct Office 2007 validation identities recur once per table. Never derive
    // expectations from the template being tested, or collapse unexpected duplicates.
    public static void VerifyValidation(MainDocumentPart part, int tableCount, string scenario)
    {
        const string path = "/w:document[N]/w:body[N]/w:tbl[N]/w:tblPr[N]/w:tblLook[N]";
        const string ns = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        string[] attributes = ["firstRow", "lastRow", "firstColumn", "lastColumn", "noHBand", "noVBand"];
        var expected = attributes.Select(name =>
            $"Sch_UndeclaredAttribute|/word/document.xml|{path}|The '{ns}:{name}' attribute is not declared.")
            .ToHashSet(StringComparer.Ordinal);
        var actual = new OpenXmlValidator().Validate(RequireDocumentRoot(part))
            .Select(error => new
            {
                Path = error.Path?.XPath ?? "",
                Identity = $"{error.Id}|{error.Part?.Uri}|{Regex.Replace(error.Path?.XPath ?? "", @"\[\d+\]", "[N]")}|{error.Description}"
            }).ToList();

        foreach (var group in actual.GroupBy(error => error.Identity))
        {
            if (!expected.Contains(group.Key))
                throw new InvalidOperationException($"{scenario}: unexpected OpenXML validation identity {group.Key}");
        }

        foreach (var identity in expected)
        {
            var paths = actual.Where(error => error.Identity == identity).Select(error => error.Path).Order().ToArray();
            var required = Enumerable.Range(1, tableCount)
                .Select(i => $"/w:document[1]/w:body[1]/w:tbl[{i}]/w:tblPr[1]/w:tblLook[1]").Order();
            if (!paths.SequenceEqual(required))
                throw new InvalidOperationException($"{scenario}: expected one occurrence per table (1..{tableCount}) of {identity}, got [{string.Join(", ", paths)}]");
        }
        Assert(actual.Count == expected.Count * tableCount,
            $"{scenario}: exactly six reviewed validation identities across {tableCount} table(s)");
    }

    public static void VerifyReportFields(Body body, int number)
    {
        var paragraphs = body.Descendants<Paragraph>()
            .Select(p => string.Concat(p.Descendants().Select(node => node switch
            {
                Text text => text.Text,
                Break => "\n",
                _ => ""
            })))
            .Where(value => !string.IsNullOrWhiteSpace(value)).ToList();

        void ExpectField(string label, string expected)
        {
            int index = paragraphs.IndexOf(label);
            string? actual = index < 0 ? null : paragraphs.ElementAtOrDefault(index + 1);
            Assert(actual == expected, actual == expected
                ? $"report #{number} matches field {label}"
                : $"report #{number} {label} expected '{expected}', got '{actual}'");
        }

        Assert(paragraphs.Contains($"Special Inspection Report #{number}"), $"report #{number} heading is populated");
        ExpectField("Project Name:", "Demo Project");
        ExpectField("Inspection Date:", "2026-08-05");
        ExpectField("Cornerstone Project No.:", "24-1042");
        ExpectField("General Contractor:", "Acme Builders LLC");
        ExpectField("Cornerstone Inspector(s):", "Anthony Wintergerst");
        ExpectField("Owner:", "City of Springdale");
        ExpectField("Contract Manager:", "Jane Doe");
        ExpectField("Temperature (°F):", "92");
        ExpectField("Weather:", "Sunny");
        ExpectField("Location(s):", "Building A - 2nd Floor Framing");
        ExpectField("Personnel On Site:", "John Smith (Carpenter Foreman), Bob Jones (Ironworker)");
        ExpectField("Description and location(s) of work inspected:", "Review of steel beam connections and column splices at column line 3.");
        ExpectField("Drawing sheets and sections related to this work:", "S-201, S-202, D-101");
        ExpectField("General observations/remarks:",
            "Reason: Check steel connections.\nObservations: All welds visually inspected and found acceptable.\nResults: No repairs required.");
        ExpectField("Discrepancies and direction given:", "None observed.");
        ExpectField("Observations/Remarks on correction of discrepancies noted in previous inspections:", "N/A");
    }

    public static void VerifySignatureRoles(string path, string inspector, string manager)
    {
        using var document = WordprocessingDocument.Open(path, false);
        var part = RequireMainPart(document);
        var controls = RequireDocumentRoot(part).Descendants<SdtElement>();
        foreach (var (alias, file) in new[] { ("inspection.signature.inspector", inspector), ("inspection.signature.projectManager", manager) })
        {
            var matches = controls.Where(control => control.SdtProperties?.GetFirstChild<SdtAlias>()?.Val?.Value == alias).ToList();
            Assert(matches.Count == 1, $"one content control for {alias}");
            var id = matches.Single().Descendants<A.Blip>().Single().Embed!.Value!;
            using var image = ((ImagePart)part.GetPartById(id)).GetStream();
            Assert(Convert.ToHexString(SHA256.HashData(image)) == FileHash(file), $"{alias} embeds the correct signature bytes");
        }
    }

    // Literal JSON avoids having the current writer generate its own compatibility oracle.
    public static void VerifyLegacyJson(string workspace, string signature, string photo)
    {
        string WriteFixture(string token)
        {
            var root = Directory.CreateDirectory(Path.Combine(workspace, token)).FullName;
            Directory.CreateDirectory(Path.Combine(root, "Signatures"));
            Directory.CreateDirectory(Path.Combine(root, "Reports", "0007", "photos"));
            Directory.CreateDirectory(Path.Combine(root, "Reports", "0008"));
            File.Copy(signature, Path.Combine(root, "Signatures", "alex_test.png"));
            File.Copy(photo, Path.Combine(root, "Reports", "0007", "photos", "wall.png"));
            File.WriteAllText(Path.Combine(root, "project.json"), $$"""
                {
                  "name": "{{token}}", "number": "M3", "folderPath": ".", "templatePath": "Template.docx",
                  "inspectorSignaturePath": "Signatures/alex_test.png", "createdUtc": "2025-01-01T12:00:00Z"
                }
                """);
            File.WriteAllText(Path.Combine(root, "Reports", "0007", "report.json"), $$"""
                {
                  "number": 7, "date": "2025-01-02", "createdUtc": "2025-01-02T12:00:00Z",
                  "observations": "{{token}}\r\nPier 2", "photos": [{"storedFileName":"wall.png","caption":"North face"}]
                }
                """);
            File.WriteAllText(Path.Combine(root, "Reports", "0008", "report.json"), """
                {
                  "number": 8, "status": 1, "date": "2025-01-03", "createdUtc": "2025-01-03T12:00:00Z",
                  "outputFileName": "Final #8.docx", "weather": "Sunny"
                }
                """);
            return root;
        }

        var first = WriteFixture("NorthWing");
        var second = WriteFixture("SouthWing");
        var original = Snapshot(first);
        var neighbor = Snapshot(second);
        var project = ProjectStore.Load(first) ?? throw new InvalidDataException("Cannot load NorthWing fixture");
        var other = ProjectStore.Load(second) ?? throw new InvalidDataException("Cannot load SouthWing fixture");
        Assert(project.NextReportNumber == 1 && !project.HasResolvedLocation && project.LocationLatitude is null,
            "legacy project defaults missing number and location settings");
        Assert(project.InspectorName == "" && project.ResolvedInspectorDisplayName == "Alex Test",
            "legacy signature without a typed name uses its filename");

        var draft = ReportStore.LoadReport(project, 7) ?? throw new InvalidDataException("Cannot load legacy draft #7");
        Assert(draft.Status == ReportStatus.Draft && draft.Temperature == "" && draft.OutputFileName == "",
            "missing draft status, temperature and output name retain their defaults");
        var final = ReportStore.LoadReport(project, 8) ?? throw new InvalidDataException("Cannot load legacy final #8");
        Assert(final.Status == ReportStatus.Final && final.OutputFileName == "Final #8.docx" && final.Photos.Count == 0
               && final.CreatedUtc == new DateTime(2025, 1, 3, 12, 0, 0, DateTimeKind.Utc),
            "legacy numeric final status, file name, creation time and omitted photos load correctly");

        var north = ReportStore.LoadAllReports(project);
        var south = ReportStore.LoadAllReports(other);
        var criteria = new ReportSearchCriteria { SearchText = "NorthWing" };
        Assert(north.Issues.Count == 0 && south.Issues.Count == 0 && north.Reports.Count == 2 && south.Reports.Count == 2,
            "both projects load their own draft and final with overlapping numbers");
        Assert(ReportSearchService.Filter(north.Reports, criteria).Select(r => r.Number).SequenceEqual([7])
               && !ReportSearchService.Filter(south.Reports, criteria).Any(),
            "legacy observation search is isolated to the selected project");
        AssertUnchanged(first, original, "loading and searching legacy JSON");
        AssertUnchanged(second, neighbor, "reading adjacent project");

        project.Owner = "Test Owner";
        ProjectStore.Save(project);
        draft.Weather = "Sunny";
        ReportGenerator.SaveDraft(project, draft);
        var saved = ProjectStore.Load(first) ?? throw new InvalidDataException("Cannot reload saved project");
        var edited = ReportStore.LoadReport(saved, 7) ?? throw new InvalidDataException("Cannot reload edited draft");
        Assert(saved.Owner == "Test Owner" && saved.InspectorSignaturePath == "Signatures/alex_test.png"
               && FileHash(saved.ResolvedInspectorSignaturePath!) == FileHash(signature),
            "saving preserves the portable signature reference and image");
        Assert(edited.Status == ReportStatus.Draft && edited.Weather == "Sunny" && edited.Observations == "NorthWing\r\nPier 2"
               && edited.Date == new DateTime(2025, 1, 2) && edited.CreatedUtc.Kind == DateTimeKind.Utc,
            "draft edits retain date, UTC kind and multiline text");
        var stored = edited.Photos.Single();
        Assert(stored.StoredFileName == "wall.png" && stored.Caption == "North face" && stored.SourcePath == ""
               && FileHash(ReportStore.ResolvePhotoSourcePath(saved, edited, stored)) == FileHash(photo),
            "draft without original photo path resolves its stored copy after save");
        var finalPath = Path.Combine("Reports", "0008", "report.json");
        Assert(FileHash(Path.Combine(first, finalPath)) == original[finalPath], "editing draft leaves final metadata intact");
        AssertUnchanged(second, neighbor, "saving another project with the same report numbers");
    }
}
