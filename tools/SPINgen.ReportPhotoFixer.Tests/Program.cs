using System.Security.Cryptography;
using System.IO.Compression;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using SPINgen.ReportPhotoFixer;
using A = DocumentFormat.OpenXml.Drawing;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using PIC = DocumentFormat.OpenXml.Drawing.Pictures;

var root = Path.Combine(Path.GetTempPath(), "spingen_lm12_tests_" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
var input = Path.Combine(root, "input");
var output = Path.Combine(root, "output");
Directory.CreateDirectory(Path.Combine(input, "nested"));
var legacy = Path.Combine(input, "legacy.docx");
var nested = Path.Combine(input, "nested", "legacy-nested.docx");
var nonSpin = Path.Combine(input, "not-a-spin-report.docx");
var corrupt = Path.Combine(input, "corrupt.docx");
var zero = Path.Combine(input, "zero-photo.docx");
var ambiguous = Path.Combine(input, "ambiguous.docx");
var signed = Path.Combine(input, "signed.docx");
var temporary = Path.Combine(input, "~$temporary.docx");

var assertions = 0;
void Assert(bool condition, string message)
{
    assertions++;
    if (!condition) throw new InvalidOperationException("Assertion failed: " + message);
    Console.WriteLine("  ok: " + message);
}

var guiReady = false;
Exception? guiError = null;
var guiThread = new Thread(() =>
{
    try
    {
        var window = new MainWindow();
        guiReady = window.SourcePathBox is not null && window.DestinationPathBox is not null &&
                   window.RecursiveCheckBox is not null && window.ScanButton is not null &&
                   window.RunButton is not null && window.ProgressIndicator is not null;
        window.Close();
    }
    catch (Exception exception)
    {
        guiError = exception;
    }
});
guiThread.SetApartmentState(ApartmentState.STA);
guiThread.Start();
guiThread.Join();
Assert(guiReady && guiError is null, "WPF graphical interface constructs on an STA thread");

try
{
    CreateLegacyReport(legacy, 5, includeNarrativeTable: true);
    CreateLegacyReport(nested, 3, includeNarrativeTable: true);
    CreateLegacyReport(zero, 0, includeNarrativeTable: false);
    CreateLegacyReport(ambiguous, 2, includeNarrativeTable: false);
    using (var ambiguousDocument = WordprocessingDocument.Open(ambiguous, true))
    {
        var ambiguousTable = ambiguousDocument.MainDocumentPart!.Document.Body!.Descendants<Table>().First();
        ambiguousTable.Descendants<Paragraph>().Where(p => p.InnerText.StartsWith("Photo 2", StringComparison.Ordinal)).First().Remove();
        ambiguousDocument.MainDocumentPart.Document.Save();
    }
    CreateNonSpinDocument(nonSpin);
    File.WriteAllBytes(corrupt, [1, 2, 3, 4]);
    File.Copy(legacy, temporary);
    File.Copy(legacy, signed);
    using (var signedPackage = ZipFile.Open(signed, ZipArchiveMode.Update))
    {
        using var signature = signedPackage.CreateEntry("_xmlsignatures/origin.sigs").Open();
        signature.Write([1, 2, 3]);
    }

    var sourceHash = Hash(legacy);
    var scan = FixerEngine.Scan(input, recursive: true);
    Assert(scan.Discovered == 7, "recursive scan excludes Word temporary files");
    Assert(scan.Records.Count(r => r.Status == ProcessingStatus.Eligible) == 2, "legacy reports are identified by photo table structure");
    Assert(scan.Records.Any(r => r.Status == ProcessingStatus.Skipped && r.Reason.Contains("no recognizable", StringComparison.OrdinalIgnoreCase)), "non-SPINgen document is skipped");
    Assert(scan.Records.Any(r => r.Status == ProcessingStatus.Skipped && r.Reason.Contains("central", StringComparison.OrdinalIgnoreCase) == false), "corrupt document is reported without aborting the batch");
    Assert(scan.Records.Any(r => r.Reason.Contains("digitally signed", StringComparison.OrdinalIgnoreCase)), "digitally signed document is skipped");
    Assert(scan.Records.Any(r => r.Reason.Contains("ambiguous", StringComparison.OrdinalIgnoreCase)), "ambiguous photograph association is skipped");
    Assert(scan.Records.Any(r => r.SourcePath.EndsWith("zero-photo.docx", StringComparison.OrdinalIgnoreCase)), "zero-photo report is inventoried without mutation");

    var converted = FixerEngine.Convert(input, output, recursive: true);
    converted.Print(Console.Out);
    Assert(converted.Converted == 2, "two eligible legacy reports convert");
    Assert(File.Exists(Path.Combine(output, "legacy.docx")), "top-level converted report is published");
    Assert(File.Exists(Path.Combine(output, "nested", "legacy-nested.docx")), "recursive relative directory is preserved");
    Assert(File.Exists(Path.Combine(output, "conversion-log.csv")), "CSV conversion log is written");
    Assert(File.ReadAllLines(Path.Combine(output, "conversion-log.csv"))[0].Contains("Classification,Stage,ExceptionType", StringComparison.Ordinal), "CSV log includes diagnostic classification and failure-stage columns");
    Assert(Hash(legacy) == sourceHash, "source report remains byte-for-byte unchanged");

    var convertedScan = FixerEngine.Scan(output, recursive: true);
    Assert(convertedScan.AlreadyCompliant == 2, "converted reports are recognized as already compliant");
    Assert(convertedScan.Records.All(r => r.Status == ProcessingStatus.AlreadyCompliant), "repeated scan does not request progressive conversion");

    using (var convertedDocument = WordprocessingDocument.Open(Path.Combine(output, "legacy.docx"), false))
    {
        var body = convertedDocument.MainDocumentPart!.Document.Body!;
        var captions = body.Elements<Paragraph>().Where(p => p.InnerText.StartsWith("Photo ", StringComparison.Ordinal)).ToList();
        var photoParagraphs = body.Elements<Paragraph>()
            .Where(p => p.Descendants<DW.Inline>().Any() && p.NextSibling<Paragraph>() is { } next && next.InnerText.StartsWith("Photo ", StringComparison.Ordinal))
            .ToList();
        Assert(photoParagraphs.Count == 5, "converted report retains all five photographs");
        Assert(captions.Count == 5, "converted report retains all five captions");
        Assert(body.Descendants<DW.Inline>().Count() == 7, "unrelated paragraph with multiple inline drawings is preserved");
        Assert(body.Descendants<Table>().Count() == 1, "unrelated narrative table remains intact");
        Assert(photoParagraphs.All(p => p.Ancestors<Table>().Count() == 0), "converted photographs are outside tables");
        Assert(photoParagraphs[0].NextSibling<Paragraph>() == captions[0], "photo and caption remain adjacent");
        Assert(captions[0].ParagraphProperties!.GetFirstChild<SpacingBetweenLines>()!.After!.Value == "480", "caption carries the LM1.1 two-line trailing gap");
        Assert(photoParagraphs[2].ParagraphProperties!.GetFirstChild<PageBreakBefore>() is not null, "third photograph begins a new page");
    }

    var duplicate = FixerEngine.Convert(input, output, recursive: true);
    Assert(duplicate.Failed == 3, "existing destination reports are never overwritten and batch failures remain isolated");

    var singleOutput = Path.Combine(root, "single-output");
    var single = FixerEngine.Convert(legacy, singleOutput, recursive: false);
    Assert(single.Converted == 1, "individual document conversion succeeds");
    Assert(File.Exists(Path.Combine(singleOutput, "legacy.docx")), "individual conversion uses the original filename");

    var actualFixtureRoot = Environment.GetEnvironmentVariable("LM12B_LEGACY_FIXTURE_ROOT");
    if (!string.IsNullOrWhiteSpace(actualFixtureRoot) && Directory.Exists(actualFixtureRoot))
    {
        var actualOutput = Path.Combine(root, "actual-production-output");
        var actualSummary = FixerEngine.Convert(actualFixtureRoot, actualOutput, recursive: true);
        Assert(actualSummary.Converted > 0, "actual pre-LM1.1 production-generated reports convert successfully");
        Assert(actualSummary.Records.Where(r => r.Status == ProcessingStatus.Eligible || r.Status == ProcessingStatus.Converted)
            .All(r => r.Status == ProcessingStatus.Converted), "actual production-generated eligible reports have no conversion failures");
    }

    Console.WriteLine($"ALL LM1.2 UTILITY TESTS PASSED ({assertions} assertions)");
    return 0;
}
catch (Exception exception)
{
    Console.Error.WriteLine("FAIL: " + exception);
    return 1;
}
finally
{
    if (Environment.GetEnvironmentVariable("LM12_KEEP_WORKSPACE") == "1")
        Console.WriteLine("Fixture workspace retained: " + root);
    else
    {
        try { Directory.Delete(root, recursive: true); } catch { }
    }
}

static string Hash(string path)
{
    using var stream = File.OpenRead(path);
    return Convert.ToHexString(SHA256.HashData(stream));
}

static void CreateNonSpinDocument(string path)
{
    using var document = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document);
    var main = document.AddMainDocumentPart();
    main.Document = new Document(new Body(new Paragraph(new Run(new Text("Unrelated document")))));
    main.Document.Save();
}

static void CreateLegacyReport(string path, int photoCount, bool includeNarrativeTable)
{
    using var document = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document);
    var main = document.AddMainDocumentPart();
    var header = main.AddNewPart<HeaderPart>();
    var headerImage = AddImage(header, TinyPngBytes(), 9000, 800000, 250000);
    header.Header = new Header(new Paragraph(new Run(CreateDrawing(header, headerImage, 9000, 800000, 250000))));
    header.Header.Save();

    var body = new Body(new Paragraph(new Run(new Text("PHOTO DOCUMENTATION"))));
    var photoTable = new Table(new TableProperties(new TableBorders(
        new TopBorder { Val = BorderValues.Nil },
        new BottomBorder { Val = BorderValues.Nil },
        new LeftBorder { Val = BorderValues.Nil },
        new RightBorder { Val = BorderValues.Nil },
        new InsideHorizontalBorder { Val = BorderValues.Nil },
        new InsideVerticalBorder { Val = BorderValues.Nil })),
        new TableGrid(new GridColumn { Width = "9000" }));
    for (var i = 0; i < photoCount; i++)
    {
        var imagePart = AddImage(main, TinyPngBytes(), (uint)(1000 + i), 1000000 + (i * 1000), 700000 + (i * 2000));
        var imageParagraph = new Paragraph(new Run(CreateDrawing(main, imagePart, (uint)(1000 + i), 1000000 + (i * 1000), 700000 + (i * 2000))));
        var caption = new Paragraph(new Run(new Text($"Photo {i + 1}: Synthetic caption {i + 1}")));
        photoTable.Append(new TableRow(new TableCell(imageParagraph, caption)));
    }
    body.Append(photoTable);
    body.Append(new Paragraph(new Run(new Text("Repeat this photo page for additional photographs."))));
    if (includeNarrativeTable)
    {
        body.Append(new Table(new TableProperties(), new TableGrid(new GridColumn { Width = "9000" }), new TableRow(new TableCell(new Paragraph(new Run(new Text("Unrelated narrative table")))))));
    }
    var unrelatedOne = AddImage(main, TinyPngBytes(), 8001, 250000, 250000);
    var unrelatedTwo = AddImage(main, TinyPngBytes(), 8002, 250000, 250000);
    body.Append(new Paragraph(
        new Run(CreateDrawing(main, unrelatedOne, 8001, 250000, 250000)),
        new Run(CreateDrawing(main, unrelatedTwo, 8002, 250000, 250000))));

    var section = new SectionProperties(
        new PageSize { Width = 12240, Height = 15840 },
        new PageMargin { Top = 1440, Bottom = 1440, Left = 1440, Right = 1440 });
    var headerReference = new HeaderReference { Type = HeaderFooterValues.Default, Id = main.GetIdOfPart(header) };
    section.Append(headerReference);
    body.Append(section);
    main.Document = new Document(body);
    main.Document.Save();
}

static ImagePart AddImage(OpenXmlPartContainer container, byte[] bytes, uint id, long cx, long cy)
{
    var image = container switch
    {
        MainDocumentPart main => main.AddImagePart(ImagePartType.Png),
        HeaderPart header => header.AddImagePart(ImagePartType.Png),
        _ => throw new InvalidOperationException("Unsupported fixture image owner")
    };
    using var stream = new MemoryStream(bytes);
    image.FeedData(stream);
    return image;
}

static Drawing CreateDrawing(OpenXmlPartContainer owner, ImagePart image, uint id, long cx, long cy)
{
    var relationshipId = owner.GetIdOfPart(image);
    var inline = new DW.Inline(
        new DW.Extent { Cx = cx, Cy = cy },
        new DW.EffectExtent { LeftEdge = 0, TopEdge = 0, RightEdge = 0, BottomEdge = 0 },
        new DW.DocProperties { Id = id, Name = $"Picture {id}" },
        new DW.NonVisualGraphicFrameDrawingProperties(new A.GraphicFrameLocks { NoChangeAspect = true }),
        new A.Graphic(new A.GraphicData(new PIC.Picture(
            new PIC.NonVisualPictureProperties(
                new PIC.NonVisualDrawingProperties { Id = id, Name = $"Picture {id}" },
                new PIC.NonVisualPictureDrawingProperties()),
            new PIC.BlipFill(new A.Blip { Embed = relationshipId }, new A.Stretch(new A.FillRectangle())),
            new PIC.ShapeProperties(
                new A.Transform2D(new A.Offset { X = 0, Y = 0 }, new A.Extents { Cx = cx, Cy = cy }),
                new A.PresetGeometry { Preset = A.ShapeTypeValues.Rectangle })))
        { Uri = "http://schemas.openxmlformats.org/drawingml/2006/picture" }));
    return new Drawing(inline);
}

static byte[] TinyPngBytes()
    => Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");
