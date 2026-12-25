using System.Drawing;
using System.Drawing.Imaging;
using CEI.ReportGenerator.Core.Services;

internal static class ImageNormalizationChecks
{
    private static readonly Color[] Quadrants = [Color.Red, Color.Green, Color.Blue, Color.Yellow];
    private static readonly int[][] Expected =
    [
        [0, 1, 2, 3], [1, 0, 3, 2], [3, 2, 1, 0], [2, 3, 0, 1],
        [0, 2, 1, 3], [2, 0, 3, 1], [3, 1, 2, 0], [1, 3, 0, 2]
    ];

    public static void Run(string workspace)
    {
        var root = Directory.CreateDirectory(Path.Combine(workspace, "image-normalization-tests")).FullName;
        for (var orientation = 1; orientation <= 8; orientation++)
        {
            var source = Path.Combine(root, $"orientation-{orientation}.jpg");
            var original = CreateFixture(source, orientation);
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
            VerifyQuadrants(image, Expected[orientation - 1], orientation);
            var second = ImageNormalizer.GetNormalizedBytes(normalizedPath);
            Assert(second.SequenceEqual(normalized), $"orientation {orientation} is stable on repeated normalization");
            Assert(File.ReadAllBytes(source).SequenceEqual(original), $"orientation {orientation} leaves original bytes unchanged");
        }

        var invalid = Path.Combine(root, "invalid.bin");
        var invalidBytes = new byte[] { 1, 2, 3, 4, 5 };
        File.WriteAllBytes(invalid, invalidBytes);
        Assert(ImageNormalizer.GetNormalizedBytes(invalid).SequenceEqual(invalidBytes), "non-image input falls back to unchanged bytes");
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
        payload[14] = 1; payload[16] = 0x12; payload[18] = 3; payload[20] = 1;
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
        var points = image.Width == 48
            ? new[] { (12, 6), (36, 6), (12, 18), (36, 18) }
            : new[] { (6, 12), (6, 36), (18, 12), (18, 36) };
        for (var i = 0; i < points.Length; i++)
        {
            var actual = image.GetPixel(points[i].Item1, points[i].Item2);
            var expectedColor = Quadrants[expected[i]];
            Assert(ColorDistance(actual, expectedColor) < 90, $"orientation {orientation} quadrant {i + 1} matches independent oracle");
        }
    }

    private static int ColorDistance(Color actual, Color expected)
        => Math.Abs(actual.R - expected.R) + Math.Abs(actual.G - expected.G) + Math.Abs(actual.B - expected.B);

    private static void Assert(bool condition, string message)
        => CompatibilityChecks.Assert(condition, message);
}
