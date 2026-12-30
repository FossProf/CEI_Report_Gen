using System.IO.Compression;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;
using A = DocumentFormat.OpenXml.Drawing;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using PIC = DocumentFormat.OpenXml.Drawing.Pictures;

namespace SPINgen.ReportPhotoFixer;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length == 0)
            return GuiApplication.Run();

        if (args[0] is "help" or "--help" or "-h")
        {
            Console.WriteLine(Usage());
            return 0;
        }

        try
        {
            var command = args[0].ToLowerInvariant();
            if (command is not ("scan" or "convert") || args.Length < 2)
            {
                Console.Error.WriteLine(Usage());
                return 2;
            }

            var source = Path.GetFullPath(args[1]);
            var recursive = args.Skip(2).Any(a => a.Equals("--recursive", StringComparison.OrdinalIgnoreCase));
            if (command == "scan")
            {
                var summary = FixerEngine.Scan(source, recursive);
                summary.Print(Console.Out);
                return summary.Failed == 0 ? 0 : 1;
            }

            if (args.Length < 3)
            {
                Console.Error.WriteLine("convert requires a destination directory.");
                Console.Error.WriteLine(Usage());
                return 2;
            }

            var destination = Path.GetFullPath(args[2]);
            var result = FixerEngine.Convert(source, destination, recursive);
            result.Print(Console.Out);
            return result.Failed == 0 ? 0 : 1;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("ERROR: " + exception.Message);
            return 2;
        }
    }

    private static string Usage() => """
SPINgen.ReportPhotoFixer — one-time legacy report photograph conversion

Usage:
  SPINgen.ReportPhotoFixer.exe scan "C:\Inspection Reports" --recursive
  SPINgen.ReportPhotoFixer.exe convert "C:\Inspection Reports" "C:\Corrected Reports" --recursive
  SPINgen.ReportPhotoFixer.exe convert "C:\Reports\Example.docx" "C:\Corrected Reports"

The source is never modified. Conversion writes only to the separate destination
directory and creates a CSV conversion log there.
""";
}

public enum ProcessingStatus
{
    Eligible,
    Converted,
    HeadingRemovedOnly,
    AlreadyCompliant,
    CompliantNoPhotos,
    Skipped,
    Failed
}

public sealed record ProcessingRecord(
    string SourcePath,
    string? DestinationPath,
    ProcessingStatus Status,
    int OriginalPhotoCount,
    int ConvertedPhotoCount,
    string Validation,
    string Reason)
{
    public string Classification { get; init; } = "Unknown";
    public string Stage { get; init; } = "Unknown";
    public string ExceptionType { get; init; } = "";
}

public sealed class ProcessingSummary
{
    public List<ProcessingRecord> Records { get; } = new();
    public string? LogPath { get; set; }
    public int Discovered => Records.Count;
    public int Converted => Records.Count(r => r.Status == ProcessingStatus.Converted);
    public int HeadingRemovedOnly => Records.Count(r => r.Status == ProcessingStatus.HeadingRemovedOnly);
    public int AlreadyCompliant => Records.Count(r => r.Status == ProcessingStatus.AlreadyCompliant);
    public int CompliantNoPhotos => Records.Count(r => r.Status == ProcessingStatus.CompliantNoPhotos);
    public int Compliant => Records.Count(r => r.Status is ProcessingStatus.HeadingRemovedOnly or ProcessingStatus.AlreadyCompliant or ProcessingStatus.CompliantNoPhotos);
    public int Skipped => Records.Count(r => r.Status == ProcessingStatus.Skipped);
    public int Failed => Records.Count(r => r.Status == ProcessingStatus.Failed);

    public void Print(TextWriter writer)
    {
        foreach (var record in Records)
        {
            writer.WriteLine($"{record.Status,-16} {record.SourcePath} ({record.OriginalPhotoCount} photo(s)) [{record.Classification}/{record.Stage}] {record.Reason}");
        }

        writer.WriteLine();
        writer.WriteLine($"Discovered: {Discovered}");
        writer.WriteLine($"Converted: {Converted}");
        writer.WriteLine($"Compliant: {Compliant}");
        writer.WriteLine($"Heading removed only: {HeadingRemovedOnly}");
        writer.WriteLine($"Already compliant: {AlreadyCompliant}");
        writer.WriteLine($"Compliant — no photos: {CompliantNoPhotos}");
        writer.WriteLine($"Skipped: {Skipped}");
        writer.WriteLine($"Failed: {Failed}");
    }
}

public static class FixerEngine
{
    private const long EmuPerTwip = 635;
    private const long CaptionAllowanceEmu = 360000;
    private const long CaptionGapEmu = 480 * EmuPerTwip;
    private const long PaginationSafetyAllowanceEmu = 180000;
    private const int CaptionGapTwips = 480;
    private static readonly Regex PhotoCaption = new(@"^Photo\s+\d+(?::|\s|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static ProcessingSummary Scan(string source, bool recursive, Action<string>? status = null)
    {
        var files = Discover(source, recursive, null);
        var summary = new ProcessingSummary();
        foreach (var file in files)
        {
            status?.Invoke(file);
            summary.Records.Add(Inspect(file));
        }

        return summary;
    }

    public static ProcessingSummary Convert(string source, string destination, bool recursive, Action<string>? status = null)
    {
        ValidatePaths(source, destination, recursive);
        Directory.CreateDirectory(destination);
        var files = Discover(source, recursive, destination);
        var summary = new ProcessingSummary();
        foreach (var file in files)
        {
            status?.Invoke(file);
            var relative = File.Exists(source) ? Path.GetFileName(source) : Path.GetRelativePath(source, file);
            var output = Path.Combine(destination, relative);
            var record = ConvertOne(file, output);
            summary.Records.Add(record);
        }

        summary.LogPath = WriteCsv(summary, destination);
        return summary;
    }

    private static void ValidatePaths(string source, string destination, bool recursive)
    {
        if (!File.Exists(source) && !Directory.Exists(source))
            throw new FileNotFoundException("Source file or directory was not found.", source);

        if (File.Exists(source) && Path.GetExtension(destination).Equals(".docx", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Destination must be a directory, not a document path.");

        var sourceDirectory = File.Exists(source) ? Path.GetDirectoryName(source)! : source;
        if (PathEquals(sourceDirectory, destination))
            throw new InvalidOperationException("Source and destination directories must be different.");

        if (recursive && Directory.Exists(source) && IsUnder(destination, source))
            throw new InvalidOperationException("Recursive destination cannot be inside the source directory.");
    }

    private static List<string> Discover(string source, bool recursive, string? excludedDirectory)
    {
        if (File.Exists(source))
        {
            if (!Path.GetExtension(source).Equals(".docx", StringComparison.OrdinalIgnoreCase) || IsTemporaryWordFile(source))
                return new();
            return new() { source };
        }

        if (!Directory.Exists(source))
            throw new DirectoryNotFoundException(source);

        var option = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        return Directory.EnumerateFiles(source, "*.docx", option)
            .Where(path => !IsTemporaryWordFile(path) && (excludedDirectory is null || !IsUnder(path, excludedDirectory)))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static bool IsTemporaryWordFile(string path)
        => Path.GetFileName(path).StartsWith("~$", StringComparison.Ordinal);

    private static bool PathEquals(string left, string right)
        => string.Equals(Path.GetFullPath(left).TrimEnd(Path.DirectorySeparatorChar), Path.GetFullPath(right).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);

    private static bool IsUnder(string path, string directory)
    {
        var fullPath = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var fullDirectory = Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        return fullPath.StartsWith(fullDirectory, StringComparison.OrdinalIgnoreCase);
    }

    private static ProcessingRecord Inspect(string path)
    {
        var stage = "open";
        try
        {
            if (HasDigitalSignature(path))
                return new(path, null, ProcessingStatus.Skipped, 0, 0, "not-run", "digitally signed document") { Classification = "ProtectedOrSigned", Stage = "signature-check" };

            using var document = WordprocessingDocument.Open(path, false);
            stage = "classify";
            var analysis = Analyze(document);
            return analysis.Status switch
            {
                AnalysisStatus.Eligible => new(path, null, ProcessingStatus.Eligible, analysis.Pairs.Count, 0, "not-run", "legacy photograph section detected") { Classification = "RecognizedLegacy", Stage = stage },
                AnalysisStatus.HeadingRemovalOnly => new(path, null, ProcessingStatus.HeadingRemovedOnly, analysis.Pairs.Count, analysis.Pairs.Count, "passed", "LM1.1 photographs are compliant; redundant photograph heading will be removed") { Classification = "HeadingRemovedOnly", Stage = stage },
                AnalysisStatus.AlreadyCompliant => new(path, null, ProcessingStatus.AlreadyCompliant, analysis.Pairs.Count, analysis.Pairs.Count, "passed", "already matches LM1.1 paragraph layout") { Classification = "AlreadyCompliant", Stage = stage },
                AnalysisStatus.CompliantNoPhotos => new(path, null, ProcessingStatus.CompliantNoPhotos, 0, 0, "passed", "recognized SPINgen report contains no inspection photographs") { Classification = "CompliantNoPhotos", Stage = stage },
                _ => new(path, null, ProcessingStatus.Skipped, 0, 0, "not-run", analysis.Reason) { Classification = ClassificationForReason(analysis.Reason), Stage = stage }
            };
        }
        catch (Exception exception)
        {
            return new(path, null, ProcessingStatus.Skipped, 0, 0, "not-run", SafeReason(exception)) { Classification = "UnexpectedFailure", Stage = stage, ExceptionType = exception.GetType().Name };
        }
    }

    private static ProcessingRecord ConvertOne(string source, string destination)
    {
        if (File.Exists(destination))
            return new(source, destination, ProcessingStatus.Failed, 0, 0, "not-run", "destination already exists") { Classification = "DestinationConflict", Stage = "preflight" };

        var stage = "open";
        var detectedCount = 0;
        Analysis? analysis = null;
        try
        {
            if (HasDigitalSignature(source))
                return new(source, destination, ProcessingStatus.Skipped, 0, 0, "not-run", "digitally signed document") { Classification = "ProtectedOrSigned", Stage = "signature-check" };

            using (var readOnly = WordprocessingDocument.Open(source, false))
            {
                stage = "classify";
                analysis = Analyze(readOnly);
                detectedCount = analysis.Pairs.Count;
                if (analysis.Status == AnalysisStatus.CompliantNoPhotos)
                    return new(source, destination, ProcessingStatus.CompliantNoPhotos, 0, 0, "passed", analysis.Reason) { Classification = "CompliantNoPhotos", Stage = stage };
                if (analysis.Status == AnalysisStatus.AlreadyCompliant)
                    return new(source, destination, ProcessingStatus.AlreadyCompliant, analysis.Pairs.Count, analysis.Pairs.Count, "passed", "already matches LM1.1 paragraph layout") { Classification = "AlreadyCompliant", Stage = stage };
                if (analysis.Status != AnalysisStatus.Eligible)
                {
                    if (analysis.Status == AnalysisStatus.HeadingRemovalOnly)
                    {
                        // Continue through the isolated copy/validation path so the heading-only correction is transactional.
                    }
                    else
                        return new(source, destination, ProcessingStatus.Skipped, analysis.Pairs.Count, 0, "not-run", analysis.Reason) { Classification = ClassificationForReason(analysis.Reason), Stage = stage };
                }
            }

            stage = "copy";
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            var temporary = destination + ".tmp-" + Guid.NewGuid().ToString("N");
            try
            {
                File.Copy(source, temporary, overwrite: false);
                ConversionResult conversion;
                using (var document = WordprocessingDocument.Open(temporary, true))
                {
                    stage = "convert";
                    conversion = ApplyConversion(document);
                    document.MainDocumentPart!.Document.Save();
                }

                if (!conversion.ValidationPassed)
                    return new(source, destination, ProcessingStatus.Failed, conversion.OriginalPhotoCount, conversion.ConvertedPhotoCount, "failed", conversion.Reason) { Classification = "ValidationFailure", Stage = "validate" };

                stage = "publish";
                File.Move(temporary, destination, overwrite: false);
                var headingOnly = analysis!.Status == AnalysisStatus.HeadingRemovalOnly;
                return new(source, destination, headingOnly ? ProcessingStatus.HeadingRemovedOnly : ProcessingStatus.Converted, conversion.OriginalPhotoCount, conversion.ConvertedPhotoCount, "passed", headingOnly ? "redundant photograph heading removed and LM1.1 formatting independently validated" : "LM1.1 formatting applied and independently validated") { Classification = headingOnly ? "HeadingRemovedOnly" : "Converted", Stage = stage };
            }
            finally
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }
        }
        catch (Exception exception)
        {
            return new(source, destination, ProcessingStatus.Failed, detectedCount, 0, "failed", SafeReason(exception)) { Classification = "UnexpectedFailure", Stage = stage, ExceptionType = exception.GetType().Name };
        }
    }

    private static ConversionResult ApplyConversion(WordprocessingDocument document)
    {
        var mainPart = document.MainDocumentPart ?? throw new InvalidDataException("document has no main document part");
        var body = mainPart.Document.Body ?? throw new InvalidDataException("document has no body");
        var analysis = Analyze(document);
        if (analysis.Status is not (AnalysisStatus.Eligible or AnalysisStatus.HeadingRemovalOnly))
            return new(false, analysis.Pairs.Count, analysis.Pairs.Count, analysis.Reason);

        var original = Snapshot(document, analysis);
        var bounds = CalculatePhotoBounds(body);
        var headingPageBreak = analysis.PhotographHeading?.ParagraphProperties?.GetFirstChild<PageBreakBefore>() is not null;
        var globalIndex = 0;
        foreach (var tableAnalysis in analysis.Tables)
        {
            var table = tableAnalysis.Table;
            foreach (var pair in tableAnalysis.Pairs)
            {
                var imageParagraph = CloneImageParagraph(pair.ImageParagraph, (globalIndex > 0 && globalIndex % 2 == 0) || (globalIndex == 0 && headingPageBreak));
                var captionParagraph = CloneCaptionParagraph(pair.CaptionParagraph);
                ResizeDrawing(imageParagraph.Descendants<Drawing>().First(), pair.Cx, pair.Cy, bounds);
                table.InsertBeforeSelf(imageParagraph);
                imageParagraph.InsertAfterSelf(captionParagraph);
                globalIndex++;
            }

            var instruction = table.NextSibling<Paragraph>();
            if (instruction is not null && ParagraphText(instruction).Contains("repeat this photo page", StringComparison.OrdinalIgnoreCase))
                instruction.Remove();
            table.Remove();
        }

        if (analysis.PhotographHeading is not null)
            analysis.PhotographHeading.Remove();

        if (analysis.Status == AnalysisStatus.HeadingRemovalOnly && headingPageBreak && analysis.Pairs.FirstOrDefault()?.ImageParagraph is { } firstPhoto)
        {
            var properties = firstPhoto.ParagraphProperties ?? firstPhoto.PrependChild(new ParagraphProperties());
            if (properties.GetFirstChild<PageBreakBefore>() is null)
                properties.AppendChild(new PageBreakBefore());
        }

        mainPart.Document.Save();
        var validation = Validate(document, original, bounds, analysis.Pairs.Count);
        return validation with { HeadingRemoved = analysis.PhotographHeading is not null };
    }

    private static Paragraph CloneImageParagraph(Paragraph source, bool pageBreakBefore)
    {
        var paragraph = new Paragraph();
        if (source.ParagraphProperties is not null)
            paragraph.Append((ParagraphProperties)source.ParagraphProperties.CloneNode(true));
        var run = source.Descendants<Run>().FirstOrDefault(r => r.Descendants<Drawing>().Any())
            ?? throw new InvalidDataException("photo image paragraph contains no drawing run");
        paragraph.Append((Run)run.CloneNode(true));
        NormalizeParagraph(paragraph, keepWithNext: true, pageBreakBefore, spacingAfterTwips: 0);
        return paragraph;
    }

    private static Paragraph CloneCaptionParagraph(Paragraph source)
    {
        var paragraph = (Paragraph)source.CloneNode(true);
        NormalizeParagraph(paragraph, keepWithNext: false, pageBreakBefore: false, spacingAfterTwips: CaptionGapTwips);
        return paragraph;
    }

    private static void NormalizeParagraph(Paragraph paragraph, bool keepWithNext, bool pageBreakBefore, int spacingAfterTwips)
    {
        var properties = paragraph.ParagraphProperties ?? paragraph.PrependChild(new ParagraphProperties());
        properties.RemoveAllChildren<SpacingBetweenLines>();
        properties.RemoveAllChildren<Justification>();
        properties.RemoveAllChildren<KeepNext>();
        properties.RemoveAllChildren<KeepLines>();
        properties.RemoveAllChildren<PageBreakBefore>();
        if (keepWithNext) properties.AppendChild(new KeepNext());
        if (pageBreakBefore) properties.AppendChild(new PageBreakBefore());
        properties.AppendChild(new SpacingBetweenLines { Before = "0", After = spacingAfterTwips.ToString(), Line = "240", LineRule = LineSpacingRuleValues.Auto });
        properties.AppendChild(new Justification { Val = JustificationValues.Center });
    }

    private static void ResizeDrawing(Drawing drawing, long originalCx, long originalCy, (long Width, long Height) bounds)
    {
        if (originalCx <= 0 || originalCy <= 0)
            throw new InvalidDataException("photo drawing has invalid dimensions");

        var scale = Math.Min(1d, Math.Min(bounds.Width / (double)originalCx, bounds.Height / (double)originalCy));
        var cx = Math.Max(1L, (long)(originalCx * scale));
        var cy = Math.Max(1L, (long)(originalCy * scale));
        var inline = drawing.GetFirstChild<DW.Inline>() ?? throw new InvalidDataException("photo drawing is not an inline drawing");
        inline.Extent!.Cx = cx;
        inline.Extent.Cy = cy;
        var transform = inline.Descendants<A.Transform2D>().FirstOrDefault();
        if (transform?.Extents is not null)
        {
            transform.Extents.Cx = cx;
            transform.Extents.Cy = cy;
        }

        var locks = inline.GetFirstChild<DW.NonVisualGraphicFrameDrawingProperties>()?.GetFirstChild<A.GraphicFrameLocks>();
        if (locks is null)
        {
            var frameProperties = inline.GetFirstChild<DW.NonVisualGraphicFrameDrawingProperties>();
            if (frameProperties is null)
            {
                frameProperties = new DW.NonVisualGraphicFrameDrawingProperties();
                inline.InsertAfter(frameProperties, inline.GetFirstChild<DW.EffectExtent>());
            }
            locks = new A.GraphicFrameLocks();
            frameProperties.Append(locks);
        }
        locks.NoChangeAspect = true;
    }

    private static Analysis Analyze(WordprocessingDocument document)
    {
        var body = document.MainDocumentPart?.Document?.Body;
        if (body is null)
            return Analysis.Skip("document has no body");

        var tables = new List<TableAnalysis>();
        foreach (var table in body.Descendants<Table>().ToList())
        {
            var paragraphs = table.Descendants<Paragraph>().ToList();
            var imageParagraphs = paragraphs.Where(p => p.Descendants<DW.Inline>().Any()).ToList();
            var captionParagraphs = paragraphs.Where(p => PhotoCaption.IsMatch(ParagraphText(p))).ToList();
            if (imageParagraphs.Count == 0 && captionParagraphs.Count == 0)
                continue;
            if (imageParagraphs.Count == 0 && captionParagraphs.Count > 0)
                return Analysis.Skip("ambiguous table contains photograph captions but no embedded photographs");
            if (captionParagraphs.Count == 0)
                continue; // narrative/signature/image table without a photograph caption
            if (imageParagraphs.Count != captionParagraphs.Count)
                return Analysis.Skip("ambiguous photograph table has mismatched image and caption counts");

            var pairs = new List<PairAnalysis>();
            for (var i = 0; i < imageParagraphs.Count; i++)
            {
                var imageParagraph = imageParagraphs[i];
                var captionParagraph = captionParagraphs[i];
                if (!IsAfter(imageParagraph, captionParagraph) || imageParagraph.Descendants<DW.Inline>().Count() != 1)
                    return Analysis.Skip("ambiguous photograph/caption association");
                var inline = imageParagraph.Descendants<DW.Inline>().First();
                var blip = inline.Descendants<A.Blip>().FirstOrDefault();
                if (blip?.Embed?.Value is null || inline.Extent?.Cx?.Value is not > 0 || inline.Extent.Cy?.Value is not > 0)
                    return Analysis.Skip("photograph drawing has no usable relationship or dimensions");
                pairs.Add(new PairAnalysis(imageParagraph, captionParagraph, ParagraphText(captionParagraph), inline.Extent.Cx.Value, inline.Extent.Cy.Value, blip.Embed.Value));
            }
            tables.Add(new TableAnalysis(table, pairs));
        }

        if (tables.Count > 0)
        {
            var heading = FindPhotoHeadingBefore(body, tables[0].Table);
            return new Analysis(AnalysisStatus.Eligible, tables.SelectMany(t => t.Pairs).ToList(), tables, heading, "legacy photograph tables detected");
        }

        var compliant = FindCompliantPairs(body, out var complianceIssue);
        if (complianceIssue is not null)
            return Analysis.Skip(complianceIssue);
        if (compliant.Count > 0)
        {
            var heading = FindPhotoHeadingBefore(body, compliant[0].ImageParagraph);
            return new Analysis(heading is null ? AnalysisStatus.AlreadyCompliant : AnalysisStatus.HeadingRemovalOnly, compliant, new(), heading, heading is null ? "already matches LM1.1 paragraph layout" : "LM1.1 photographs are compliant; redundant photograph heading detected");
        }

        var bodyText = body.InnerText;
        var hasPhotoCaption = body.Descendants<Paragraph>().Any(p => PhotoCaption.IsMatch(ParagraphText(p)));
        if (IsRecognizedSpinReport(body) && !hasPhotoCaption)
            return new Analysis(AnalysisStatus.CompliantNoPhotos, new(), new(), FindPhotoHeading(body), "recognized SPINgen report contains no inspection photographs");
        if (body.Descendants<DW.Inline>().Any() || bodyText.Contains("Photo ", StringComparison.OrdinalIgnoreCase))
            return Analysis.Skip("unsupported historical photo layout; no confident photograph-caption association");
        return Analysis.Skip("no recognizable SPINgen legacy photograph section");
    }

    private static bool IsRecognizedSpinReport(Body body)
    {
        var text = body.InnerText;
        return text.Contains("Special Inspection Report", StringComparison.OrdinalIgnoreCase) ||
               text.Contains("Cornerstone Inspector", StringComparison.OrdinalIgnoreCase) ||
               FindPhotoHeading(body) is not null;
    }

    private static Paragraph? FindPhotoHeading(Body body)
        => body.Elements<Paragraph>().FirstOrDefault(IsPhotoDocumentationHeading);

    private static Paragraph? FindPhotoHeadingBefore(Body body, OpenXmlElement sectionStart)
    {
        var elements = body.Elements<OpenXmlElement>().ToList();
        var index = elements.IndexOf(sectionStart);
        if (index < 0)
            return null;

        for (var i = index - 1; i >= 0; i--)
        {
            if (elements[i] is not Paragraph paragraph)
                continue;
            if (IsPhotoDocumentationHeading(paragraph))
                return paragraph;
            if (!string.IsNullOrWhiteSpace(ParagraphText(paragraph)))
                break;
        }

        return null;
    }

    private static bool IsPhotoDocumentationHeading(Paragraph paragraph)
    {
        var normalized = Regex.Replace(ParagraphText(paragraph), @"\s+", " ").Trim();
        return string.Equals(normalized, "Photo Documentation", StringComparison.OrdinalIgnoreCase);
    }

    private static string ClassificationForReason(string reason)
    {
        if (reason.Contains("ambiguous", StringComparison.OrdinalIgnoreCase)) return "Ambiguous";
        if (reason.Contains("zero-photo", StringComparison.OrdinalIgnoreCase)) return "ZeroPhoto";
        if (reason.Contains("unsupported", StringComparison.OrdinalIgnoreCase)) return "UnsupportedHistoricalLayout";
        return "UnsupportedOrNonSpin";
    }

    private static List<PairAnalysis> FindCompliantPairs(Body body, out string? issue)
    {
        issue = null;
        var paragraphs = body.Elements<Paragraph>().ToList();
        var pairs = new List<PairAnalysis>();
        for (var i = 0; i < paragraphs.Count - 1; i++)
        {
            var imageParagraph = paragraphs[i];
            var captionParagraph = paragraphs[i + 1];
            var drawings = imageParagraph.Descendants<DW.Inline>().ToList();
            if (drawings.Count == 0 || !PhotoCaption.IsMatch(ParagraphText(captionParagraph)))
                continue;
            if (drawings.Count != 1)
            {
                issue = "ambiguous photo-caption candidate contains multiple inline drawings";
                return new();
            }
            var inline = drawings[0];
            var blip = inline.Descendants<A.Blip>().FirstOrDefault();
            if (blip?.Embed?.Value is null || inline.Extent?.Cx?.Value is not > 0 || inline.Extent.Cy?.Value is not > 0)
            {
                issue = "photo-caption candidate has no usable image relationship or dimensions";
                return new();
            }
            var imageSpacing = imageParagraph.ParagraphProperties?.GetFirstChild<SpacingBetweenLines>();
            var captionSpacing = captionParagraph.ParagraphProperties?.GetFirstChild<SpacingBetweenLines>();
            if (imageParagraph.ParagraphProperties?.GetFirstChild<Justification>()?.Val?.Value != JustificationValues.Center ||
                captionParagraph.ParagraphProperties?.GetFirstChild<Justification>()?.Val?.Value != JustificationValues.Center ||
                imageSpacing?.After?.Value != "0" || captionSpacing?.Before?.Value != "0" || captionSpacing.After?.Value != "480")
            {
                issue = "partially compliant photograph paragraphs do not meet LM1.1 formatting requirements";
                return new();
            }
            pairs.Add(new PairAnalysis(imageParagraph, captionParagraph, ParagraphText(captionParagraph), inline.Extent.Cx.Value, inline.Extent.Cy.Value, blip.Embed.Value));
            i++;
        }
        return pairs;
    }

    private static bool IsAfter(Paragraph image, Paragraph caption)
    {
        var imageTable = image.Ancestors<Table>().FirstOrDefault();
        var captionTable = caption.Ancestors<Table>().FirstOrDefault();
        if (imageTable is null || !ReferenceEquals(imageTable, captionTable))
            return false;
        var paragraphs = imageTable.Descendants<Paragraph>().ToList();
        return paragraphs.IndexOf(image) >= 0 && paragraphs.IndexOf(caption) > paragraphs.IndexOf(image);
    }

    private static DocumentSnapshot Snapshot(WordprocessingDocument document, Analysis analysis)
    {
        var main = document.MainDocumentPart!;
        return new DocumentSnapshot(
            analysis.Pairs.Select(pair => new PhotoSnapshot(pair.Caption, pair.Cx, pair.Cy, HashRelationship(main, pair.RelationshipId))).ToList(),
            UnrelatedTables(document, analysis), PreservedBodyText(document, analysis), HeaderHashes(main), SignatureHashes(main), ValidationErrors(main), analysis.PhotographHeading is not null,
            analysis.PhotographHeading?.ParagraphProperties?.GetFirstChild<PageBreakBefore>() is not null || analysis.Pairs.FirstOrDefault()?.ImageParagraph.ParagraphProperties?.GetFirstChild<PageBreakBefore>() is not null);
    }

    private static ConversionResult Validate(WordprocessingDocument document, DocumentSnapshot original, (long Width, long Height) bounds, int expectedCount)
    {
        var main = document.MainDocumentPart!;
        var body = main.Document.Body!;
        var pairs = FindCompliantPairs(body, out var complianceIssue);
        if (complianceIssue is not null)
            return new(false, original.Photos.Count, pairs.Count, complianceIssue);
        if (pairs.Count != expectedCount)
            return new(false, original.Photos.Count, pairs.Count, "converted photograph count does not match original");
        if (!pairs.Select(p => p.Caption).SequenceEqual(original.Photos.Select(p => p.Caption), StringComparer.Ordinal))
            return new(false, original.Photos.Count, pairs.Count, "caption text or order changed");
        if (original.HeadingRemoved && pairs.Count > 0 && FindPhotoHeadingBefore(body, pairs[0].ImageParagraph) is not null)
            return new(false, original.Photos.Count, pairs.Count, "redundant photograph heading was not removed");

        for (var i = 0; i < pairs.Count; i++)
        {
            var pair = pairs[i];
            var drawings = pair.ImageParagraph.Descendants<DW.Inline>().ToList();
            if (drawings.Count != 1)
                return new(false, original.Photos.Count, pairs.Count, "validated photo paragraph does not contain exactly one inline drawing");
            var inline = drawings[0];
            if (pair.ImageParagraph.Ancestors<Table>().Any() || inline.Ancestors<Table>().Any())
                return new(false, original.Photos.Count, pairs.Count, "converted photograph remains inside a table");
            if (pair.ImageParagraph.ParagraphProperties?.GetFirstChild<Justification>()?.Val?.Value != JustificationValues.Center || pair.CaptionParagraph.ParagraphProperties?.GetFirstChild<Justification>()?.Val?.Value != JustificationValues.Center)
                return new(false, original.Photos.Count, pairs.Count, "photo or caption is not centered");
            var imageSpacing = pair.ImageParagraph.ParagraphProperties?.GetFirstChild<SpacingBetweenLines>();
            var captionSpacing = pair.CaptionParagraph.ParagraphProperties?.GetFirstChild<SpacingBetweenLines>();
            if (imageSpacing?.After?.Value != "0" || captionSpacing?.Before?.Value != "0" || captionSpacing.After?.Value != "480")
                return new(false, original.Photos.Count, pairs.Count, "photo-caption spacing does not match LM1.1");
            var expectedPageBreak = i == 0 ? original.FirstPhotoPageBreak : i % 2 == 0;
            if (expectedPageBreak != (pair.ImageParagraph.ParagraphProperties?.GetFirstChild<PageBreakBefore>() is not null))
                return new(false, original.Photos.Count, pairs.Count, "photo pagination break is incorrect");
            if (inline.Extent?.Cx?.Value is not > 0 || inline.Extent.Cy?.Value is not > 0 || inline.Extent.Cx.Value > bounds.Width || inline.Extent.Cy.Value > bounds.Height)
                return new(false, original.Photos.Count, pairs.Count, "photo dimensions are outside calculated bounds");
            if (inline.Descendants<A.GraphicFrameLocks>().FirstOrDefault()?.NoChangeAspect?.Value != true)
                return new(false, original.Photos.Count, pairs.Count, "photo aspect-ratio lock is missing");
            var before = original.Photos[i];
            var ratioBefore = before.Cx / (double)before.Cy;
            var ratioAfter = inline.Extent.Cx.Value / (double)inline.Extent.Cy.Value;
            if (Math.Abs(ratioBefore - ratioAfter) > 0.01)
                return new(false, original.Photos.Count, pairs.Count, "photo aspect ratio changed");
            if (HashRelationship(main, pair.RelationshipId) != before.Hash)
                return new(false, original.Photos.Count, pairs.Count, "embedded photograph data changed");
        }

        if (!UnrelatedTables(document, null, original.UnrelatedTables).SequenceEqual(original.UnrelatedTables, StringComparer.Ordinal) ||
            !PreservedBodyText(document, null).Equals(original.PreservedText, StringComparison.Ordinal) ||
            !HeaderHashes(main).SequenceEqual(original.Headers, StringComparer.Ordinal) ||
            !SignatureHashes(main).SequenceEqual(original.Signatures, StringComparer.Ordinal))
            return new(false, original.Photos.Count, pairs.Count, "unrelated document structures or images changed");

        var newErrors = ValidationErrors(main).Except(original.ValidationErrors, StringComparer.Ordinal).ToList();
        if (newErrors.Count > 0)
            return new(false, original.Photos.Count, pairs.Count, "conversion introduced OpenXML validation errors: " + string.Join(" | ", newErrors.Take(3)));
        return new(true, original.Photos.Count, pairs.Count, "validated");
    }

    private static List<string> UnrelatedTables(WordprocessingDocument document, Analysis? analysis, IReadOnlyList<string>? expected = null)
    {
        var body = document.MainDocumentPart!.Document.Body!;
        var photoTables = analysis?.Tables.Select(t => t.Table).ToHashSet() ?? new HashSet<Table>();
        var values = body.Descendants<Table>().Where(table => !photoTables.Contains(table)).Select(table => table.OuterXml).ToList();
        if (expected is not null && values.Count < expected.Count)
            return values;
        return values;
    }

    private static string PreservedBodyText(WordprocessingDocument document, Analysis? analysis)
    {
        var body = document.MainDocumentPart!.Document.Body!;
        var photoTables = analysis?.Tables.Select(t => t.Table).ToHashSet() ?? new HashSet<Table>();
        var instructionParagraphs = analysis?.Tables
            .Select(t => t.Table.NextSibling<Paragraph>())
            .Where(p => p is not null && ParagraphText(p).Contains("repeat this photo page", StringComparison.OrdinalIgnoreCase))
            .Select(p => p!)
            .ToHashSet() ?? new HashSet<Paragraph>();
        var headingParagraphs = analysis?.PhotographHeading is { } heading
            ? new HashSet<Paragraph> { heading }
            : new HashSet<Paragraph>();
        var convertedPhotoParagraphs = analysis is null
            ? body.Elements<Paragraph>().Where(p => p.Descendants<DW.Inline>().Any() || PhotoCaption.IsMatch(ParagraphText(p))).ToHashSet()
            : analysis.Pairs.SelectMany(pair => new[] { pair.ImageParagraph, pair.CaptionParagraph })
                .Where(p => !p.Ancestors<Table>().Any())
                .ToHashSet();
        return string.Concat(body.Descendants<Text>()
            .Where(text => !text.Ancestors<Table>().Any(photoTables.Contains))
            .Where(text => !text.Ancestors<Paragraph>().Any(instructionParagraphs.Contains))
            .Where(text => !text.Ancestors<Paragraph>().Any(headingParagraphs.Contains))
            .Where(text => !text.Ancestors<Paragraph>().Any(convertedPhotoParagraphs.Contains))
            .Select(text => text.Text));
    }

    private static List<string> HeaderHashes(MainDocumentPart main)
    {
        var hashes = new List<string>();
        foreach (var header in main.HeaderParts)
        {
            foreach (var blip in header.Header.Descendants<A.Blip>())
            {
                if (blip.Embed?.Value is { } id)
                    hashes.Add(HashRelationship(header, id));
            }
        }
        return hashes.OrderBy(value => value).ToList();
    }

    private static List<string> SignatureHashes(MainDocumentPart main)
        => HashBlips(main, main.Document.Body!.Descendants<SdtElement>().SelectMany(sdt => sdt.Descendants<A.Blip>()));

    private static List<string> HashBlips(MainDocumentPart main, IEnumerable<A.Blip> blips)
        => blips.Where(blip => blip.Embed?.Value is not null)
            .Select(blip => HashRelationship(main, blip.Embed!.Value!))
            .OrderBy(value => value)
            .ToList();

    private static string HashRelationship(OpenXmlPart part)
    {
        using var stream = part.GetStream();
        return System.Convert.ToHexString(SHA256.HashData(stream));
    }

    private static string HashRelationship(OpenXmlPartContainer container, string relationshipId)
        => HashRelationship(container.GetPartById(relationshipId));

    private static List<string> ValidationErrors(MainDocumentPart main)
        => new OpenXmlValidator().Validate(main.Document).Select(error => (error.Path?.XPath ?? "") + ":" + error.Description).Distinct().ToList();

    private static (long Width, long Height) CalculatePhotoBounds(Body body)
    {
        var section = body.Elements<SectionProperties>().LastOrDefault() ?? body.Descendants<SectionProperties>().LastOrDefault();
        var size = section?.GetFirstChild<PageSize>();
        var margin = section?.GetFirstChild<PageMargin>();
        var width = (size?.Width?.Value ?? 12240) * EmuPerTwip;
        var height = (size?.Height?.Value ?? 15840) * EmuPerTwip;
        var left = (margin?.Left?.Value ?? 1440) * EmuPerTwip;
        var right = (margin?.Right?.Value ?? 1440) * EmuPerTwip;
        var top = (margin?.Top?.Value ?? 1440) * EmuPerTwip;
        var bottom = (margin?.Bottom?.Value ?? 1440) * EmuPerTwip;
        var usableWidth = Math.Max(1, width - left - right);
        var usableHeight = Math.Max(1, height - top - bottom);
        var overhead = (CaptionAllowanceEmu * 2) + (CaptionGapEmu * 2) + PaginationSafetyAllowanceEmu;
        return (usableWidth, Math.Max(1, (usableHeight - overhead) / 2));
    }

    private static bool HasDigitalSignature(string path)
    {
        using var archive = ZipFile.OpenRead(path);
        return archive.Entries.Any(entry => entry.FullName.StartsWith("_xmlsignatures/", StringComparison.OrdinalIgnoreCase));
    }

    private static string ParagraphText(Paragraph paragraph)
        => string.Concat(paragraph.Descendants<Text>().Select(text => text.Text));

    private static string SafeReason(Exception exception)
        => exception is UnauthorizedAccessException ? "protected or inaccessible document" : exception.Message.Replace(Environment.NewLine, " ");

    public static string WriteCsv(ProcessingSummary summary, string destination)
    {
        Directory.CreateDirectory(destination);
        var path = Path.Combine(destination, "conversion-log.csv");
        if (File.Exists(path))
            path = Path.Combine(destination, "conversion-log-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + ".csv");
        using var writer = new StreamWriter(path, false, new UTF8Encoding(false));
        writer.WriteLine("OriginalFile,DestinationFile,Status,Classification,Stage,ExceptionType,OriginalPhotoCount,ConvertedPhotoCount,Validation,Reason");
        foreach (var record in summary.Records)
        {
            writer.WriteLine(string.Join(',', new[] { record.SourcePath, record.DestinationPath ?? "", record.Status.ToString(), record.Classification, record.Stage, record.ExceptionType, record.OriginalPhotoCount.ToString(), record.ConvertedPhotoCount.ToString(), record.Validation, record.Reason }.Select(Csv)));
        }
        summary.LogPath = path;
        return path;
    }

    private static string Csv(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";

    private enum AnalysisStatus { Eligible, HeadingRemovalOnly, AlreadyCompliant, CompliantNoPhotos, Skipped }
    private sealed record Analysis(AnalysisStatus Status, List<PairAnalysis> Pairs, List<TableAnalysis> Tables, Paragraph? PhotographHeading, string Reason)
    {
        public static Analysis Skip(string reason) => new(AnalysisStatus.Skipped, new(), new(), null, reason);
    }

    private sealed record TableAnalysis(Table Table, List<PairAnalysis> Pairs);
    private sealed record PairAnalysis(Paragraph ImageParagraph, Paragraph CaptionParagraph, string Caption, long Cx, long Cy, string RelationshipId);
    private sealed record PhotoSnapshot(string Caption, long Cx, long Cy, string Hash);
    private sealed record DocumentSnapshot(List<PhotoSnapshot> Photos, List<string> UnrelatedTables, string PreservedText, List<string> Headers, List<string> Signatures, List<string> ValidationErrors, bool HeadingRemoved, bool FirstPhotoPageBreak);
    private sealed record ConversionResult(bool ValidationPassed, int OriginalPhotoCount, int ConvertedPhotoCount, string Reason, bool HeadingRemoved = false);
}
