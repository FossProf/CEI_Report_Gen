using System.Drawing;
using System.Drawing.Imaging;
using CEI.ReportGenerator.Core.Models;
using CEI.ReportGenerator.Core.Services;

internal static class ImageNormalizationChecks
{
    private static readonly Color[] Quadrants = [Color.Red, Color.Green, Color.Blue, Color.Yellow];
    private static readonly int[][] Expected =
    [
        [0, 1, 2, 3], [1, 0, 3, 2], [3, 2, 1, 0], [2, 3, 0, 1],
        [0, 2, 1, 3], [2, 0, 3, 1], [3, 1, 2, 0], [1, 3, 0, 2]
    ];

    public static void Run(string workspace, string templatePath)
    {
        var root = Directory.CreateDirectory(Path.Combine(workspace, "image-normalization-tests")).FullName;
        for (var orientation = 1; orientation <= 8; orientation++)
        {
            var source = Path.Combine(root, $"orientation-{orientation}.jpg");
            var original = CreateFixture(source, orientation);
            Assert(ContainsOrientationTag(original, orientation), $"EXIF fixture {orientation} independently contains tag 0x0112");
            Assert(ImageInfo.GetExifOrientation(source) == orientation, $"EXIF fixture {orientation} contains the intended orientation");

            var normalized = ImageNormalizer.GetNormalizedBytes(source);
            Assert(orientation == 1 ? normalized.SequenceEqual(original) : !normalized.SequenceEqual(original),
                $"orientation {orientation} preserves identity or transforms bytes as expected");
            var normalizedPath = Path.Combine(root, $"normalized-{orientation}.jpg");
            File.WriteAllBytes(normalizedPath, normalized);
            using var image = new Bitmap(normalizedPath);
            var expectedWidth = orientation is >= 5 and <= 8 ? 24 : 48;
            var expectedHeight = orientation is >= 5 and <= 8 ? 48 : 24;
            Assert(image.Width == expectedWidth && image.Height == expectedHeight,
                $"orientation {orientation} has expected dimensions {expectedWidth}x{expectedHeight}");
            Assert(ImageInfo.GetExifOrientation(normalizedPath) == 1,
                $"orientation {orientation} is neutralized after normalization");
            if (orientation >= 2)
            {
                Assert(!ContainsAnyOrientationTag(normalized),
                    $"orientation {orientation} transformed output has no EXIF orientation tag");
            }
            VerifyQuadrants(image, Expected[orientation - 1], orientation);
            var second = ImageNormalizer.GetNormalizedBytes(normalizedPath);
            Assert(second.SequenceEqual(normalized), $"orientation {orientation} is stable on repeated normalization");
            Assert(File.ReadAllBytes(source).SequenceEqual(original), $"orientation {orientation} leaves original bytes unchanged");
        }

        var invalid = Path.Combine(root, "invalid.bin");
        var invalidBytes = new byte[] { 1, 2, 3, 4, 5 };
        File.WriteAllBytes(invalid, invalidBytes);
        Assert(ImageNormalizer.GetNormalizedBytes(invalid).SequenceEqual(invalidBytes), "non-image input falls back to unchanged bytes");

        var png = Path.Combine(root, "identity.png");
        using (var image = new Bitmap(8, 6)) { image.Save(png, ImageFormat.Png); }
        var pngBytes = File.ReadAllBytes(png);
        Assert(ImageNormalizer.GetNormalizedBytes(png).SequenceEqual(pngBytes), "PNG without orientation metadata preserves original bytes");

        var unsupported = Path.Combine(root, "unsupported-orientation.jpg");
        var unsupportedBytes = CreateFixture(unsupported, 1);
        var tagOffset = FindOrientationValueOffset(unsupportedBytes);
        unsupportedBytes[tagOffset] = 9; File.WriteAllBytes(unsupported, unsupportedBytes);
        Assert(ImageInfo.GetExifOrientation(unsupported) == 1, "unsupported EXIF orientation falls back to neutral orientation");
        Assert(ImageNormalizer.GetNormalizedBytes(unsupported).SequenceEqual(unsupportedBytes), "unsupported EXIF orientation preserves original bytes");

        var malformed = Path.Combine(root, "malformed-exif.jpg");
        var malformedBytes = CreateFixture(malformed, 6);
        Assert(ImageInfo.GetExifOrientation(malformed) == 6, "valid orientation 6 is recognized before metadata corruption");
        malformedBytes[FindOrientationValueOffset(malformedBytes) - 7] = 0;
        File.WriteAllBytes(malformed, malformedBytes);
        Assert(ImageInfo.GetExifOrientation(malformed) == 1, "malformed EXIF orientation is rejected by the parser");
        Assert(ImageNormalizer.GetNormalizedBytes(malformed).SequenceEqual(malformedBytes), "malformed EXIF input preserves original bytes");

        var undecodable = Path.Combine(root, "undecodable-oriented.jpg");
        var truncated = new byte[] { 0xFF, 0xD8 }
            .Concat(BuildExifSegment(6))
            .Concat(new byte[] { 0xFF, 0xD9 })
            .ToArray();
        File.WriteAllBytes(undecodable, truncated);
        Assert(ImageInfo.GetExifOrientation(undecodable) == 6, "undecodable JPEG still exposes its EXIF orientation");
        Assert(ImageNormalizer.GetNormalizedBytes(undecodable).SequenceEqual(truncated), "decoder failure falls back to unchanged oriented bytes");

        RunReportStoreAndTemplateIntegration(root, templatePath, [2, 6, 7]);
    }

    private static void RunReportStoreAndTemplateIntegration(string root, string templatePath, int[] orientations)
    {
        var projectRoot = Path.Combine(root, "integration-project");
        var sourcePaths = orientations.Select(value => Path.Combine(root, $"orientation-{value}.jpg")).ToArray();
        var before = sourcePaths.ToDictionary(path => path, File.ReadAllBytes, StringComparer.OrdinalIgnoreCase);
        var project = ProjectStore.Create(projectRoot, "EXIF Integration", "M1161", "Owner", "Manager", "GC", templatePath, sourcePaths[0], sourcePaths[0]);
        var report = ReportDraftFactory.CreateBlank(project);
        report.Date = new DateTime(2026, 12, 25);
        report.Temperature = "72";
        report.Weather = "Sunny";
        report.Locations = "Synthetic test location";
        report.Inspectors = "Synthetic Inspector";
        report.PersonnelOnSite = "Synthetic personnel";
        report.DescriptionOfWork = "Synthetic EXIF integration coverage.";
        report.DrawingsReviewed = "S-001";
        report.Observations = "Synthetic EXIF integration coverage.";
        report.NewDiscrepancies = "None";
        report.PreviousDiscrepancies = "N/A";
        report.Photos = sourcePaths.Select((path, index) => new Photo { SourcePath = path, Caption = $"Orientation {orientations[index]}" }).ToList();
        ReportGenerator.SaveDraft(project, report);
        var persisted = ReportStore.LoadReport(project, report.Number) ?? throw new InvalidDataException("EXIF integration report did not persist.");
        Assert(persisted.Photos.Count == 3, "ReportStore persists all three EXIF integration photographs");
        foreach (var photo in persisted.Photos)
        {
            var storedPath = ReportStore.StoredPhotoPath(project, persisted, photo);
            Assert(File.Exists(storedPath), "ReportStore stored photo association resolves to a file");
            Assert(ImageInfo.GetExifOrientation(storedPath) == 1, "ReportStore stored photo has neutral orientation metadata");
            using var stored = new Bitmap(storedPath);
            Assert(stored.Width is 48 or 24, "ReportStore stored photo is readable with expected width");
            Assert(stored.Height is 24 or 48, "ReportStore stored photo is readable with expected height");
        }
        foreach (var pair in before)
        {
            Assert(File.ReadAllBytes(pair.Key).SequenceEqual(pair.Value), "ReportStore leaves external EXIF source bytes unchanged");
        }

        var result = ReportGenerator.GenerateDraft(project, persisted);
        Assert(File.Exists(result.OutputPath), "TemplateFiller generates an EXIF integration DOCX");
        using var document = DocumentFormat.OpenXml.Packaging.WordprocessingDocument.Open(result.OutputPath, false);
        var main = document.MainDocumentPart ?? throw new InvalidDataException("Generated EXIF DOCX has no main part.");
        var embeds = main.Document!.Descendants<DocumentFormat.OpenXml.Drawing.Blip>()
            .Select(blip => blip.Embed?.Value)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        Assert(embeds.Length >= 3, "TemplateFiller embeds all three EXIF integration photographs through drawing relationships");
        foreach (var relationshipId in embeds)
        {
            var part = (DocumentFormat.OpenXml.Packaging.ImagePart)main.GetPartById(relationshipId!);
            using var stream = part.GetStream();
            using var image = new Bitmap(stream);
            Assert(image.Width is 48 or 24, "DOCX relationship image has expected width");
            Assert(image.Height is 24 or 48, "DOCX relationship image has expected height");
        }
    }

    private static byte[] CreateFixture(string path, int orientation)
    {
        using var bitmap = new Bitmap(48, 24, PixelFormat.Format24bppRgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.Black);
            using var red = new SolidBrush(Quadrants[0]);
            using var green = new SolidBrush(Quadrants[1]);
            using var blue = new SolidBrush(Quadrants[2]);
            using var yellow = new SolidBrush(Quadrants[3]);
            graphics.FillRectangle(red, 0, 0, 24, 12);
            graphics.FillRectangle(green, 24, 0, 24, 12);
            graphics.FillRectangle(blue, 0, 12, 24, 12);
            graphics.FillRectangle(yellow, 24, 12, 24, 12);
        }
        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Jpeg);
        var jpeg = stream.ToArray();
        var exif = BuildExifSegment(orientation);
        var result = new byte[2 + exif.Length + jpeg.Length - 2];
        Buffer.BlockCopy(jpeg, 0, result, 0, 2);
        Buffer.BlockCopy(exif, 0, result, 2, exif.Length);
        Buffer.BlockCopy(jpeg, 2, result, 2 + exif.Length, jpeg.Length - 2);
        File.WriteAllBytes(path, result);
        return result;
    }

    private static byte[] BuildExifSegment(int orientation)
    {
        var payload = new byte[32];
        payload[0] = (byte)'E'; payload[1] = (byte)'x'; payload[2] = (byte)'i'; payload[3] = (byte)'f';
        payload[6] = (byte)'I'; payload[7] = (byte)'I'; payload[8] = 42; payload[10] = 8;
        payload[14] = 1; payload[16] = 0x12; payload[17] = 0x01; payload[18] = 3; payload[20] = 1;
        payload[24] = (byte)orientation;
        var segment = new byte[payload.Length + 4];
        segment[0] = 0xFF; segment[1] = 0xE1;
        var length = payload.Length + 2;
        segment[2] = (byte)(length >> 8); segment[3] = (byte)length;
        Buffer.BlockCopy(payload, 0, segment, 4, payload.Length);
        return segment;
    }

    private static void VerifyQuadrants(Bitmap image, int[] expected, int orientation)
    {
        var points = new[]
        {
            (image.Width / 4, image.Height / 4),
            (3 * image.Width / 4, image.Height / 4),
            (image.Width / 4, 3 * image.Height / 4),
            (3 * image.Width / 4, 3 * image.Height / 4)
        };
        for (var i = 0; i < points.Length; i++)
        {
            var actual = image.GetPixel(points[i].Item1, points[i].Item2);
            var expectedColor = Quadrants[expected[i]];
            Assert(ColorDistance(actual, expectedColor) < 90, $"orientation {orientation} quadrant {i + 1} matches independent oracle");
        }
    }

    private static int ColorDistance(Color actual, Color expected)
        => Math.Abs(actual.R - expected.R) + Math.Abs(actual.G - expected.G) + Math.Abs(actual.B - expected.B);

    private static bool ContainsOrientationTag(byte[] jpeg, int orientation)
    {
        for (var i = 0; i + 8 < jpeg.Length; i++)
        {
            if (jpeg[i] == (byte)'E' && jpeg[i + 1] == (byte)'x' && jpeg[i + 2] == (byte)'i' && jpeg[i + 3] == (byte)'f'
                && FindTagValue(jpeg, i + 6) == orientation)
            {
                return true;
            }
        }
        return false;
    }

    private static bool ContainsAnyOrientationTag(byte[] jpeg)
    {
        for (var i = 0; i + 8 < jpeg.Length; i++)
        {
            if (jpeg[i] == (byte)'E' && jpeg[i + 1] == (byte)'x' && jpeg[i + 2] == (byte)'i' && jpeg[i + 3] == (byte)'f'
                && FindTagValue(jpeg, i + 6) is >= 1 and <= 8)
            {
                return true;
            }
        }
        return false;
    }

    private static int FindTagValue(byte[] jpeg, int tiffStart)
    {
        if (tiffStart + 18 >= jpeg.Length || jpeg[tiffStart] != 'I' || jpeg[tiffStart + 1] != 'I') return 0;
        var ifd = tiffStart + jpeg[tiffStart + 4];
        if (ifd + 20 >= jpeg.Length) return 0;
        var count = jpeg[ifd] | (jpeg[ifd + 1] << 8);
        for (var i = 0; i < count; i++)
        {
            var entry = ifd + 2 + i * 12;
            if (entry + 12 > jpeg.Length) return 0;
            if (jpeg[entry] == 0x12 && jpeg[entry + 1] == 0x01) return jpeg[entry + 8];
        }
        return 0;
    }

    private static int FindOrientationValueOffset(byte[] jpeg)
    {
        for (var i = 0; i + 16 < jpeg.Length; i++)
        {
            if (jpeg[i] == 0x12 && jpeg[i + 1] == 0x01 && jpeg[i + 2] == 3 && jpeg[i + 4] == 1)
            {
                return i + 8;
            }
        }
        throw new InvalidDataException("Synthetic EXIF orientation tag was not found.");
    }

    private static void Assert(bool condition, string message)
        => CompatibilityChecks.Assert(condition, message);
}
