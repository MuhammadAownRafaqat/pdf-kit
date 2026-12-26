namespace PdfKit.Core;

/// <summary>
/// Pure page and image placement math for Images to PDF. No PDF library needed here.
/// </summary>
public static class ImageLayout
{
    /// <summary>A4 short side in PDF points.</summary>
    public const double A4ShortSide = 595.276;

    /// <summary>A4 long side in PDF points.</summary>
    public const double A4LongSide = 841.89;

    /// <summary>Letter short side in PDF points.</summary>
    public const double LetterShortSide = 612.0;

    /// <summary>Letter long side in PDF points.</summary>
    public const double LetterLongSide = 792.0;

    /// <summary>
    /// Computes the page size and where the image is drawn.
    /// Landscape images get a landscape page. The page size is always the given A4 or Letter size.
    /// </summary>
    public static ImagePlacement Compute(
        ImagePageSize pageSize,
        int pixelWidth,
        int pixelHeight,
        ImageFitMode fitMode,
        double marginPoints)
    {
        if (pixelWidth <= 0 || pixelHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(pixelWidth), "Image width and height must be positive.");

        if (double.IsNaN(marginPoints) || double.IsInfinity(marginPoints) || marginPoints < 0)
            throw new ArgumentOutOfRangeException(nameof(marginPoints), "Margin cannot be negative.");

        var (shortSide, longSide) = pageSize switch
        {
            ImagePageSize.A4 => (A4ShortSide, A4LongSide),
            ImagePageSize.Letter => (LetterShortSide, LetterLongSide),
            _ => throw new ArgumentOutOfRangeException(nameof(pageSize))
        };

        var landscape = pixelWidth > pixelHeight;
        var pageWidth = landscape ? longSide : shortSide;
        var pageHeight = landscape ? shortSide : longSide;

        var pw = (double)pixelWidth;
        var ph = (double)pixelHeight;

        switch (fitMode)
        {
            case ImageFitMode.Fit:
            {
                var margin = EffectiveMargin(marginPoints, pageWidth, pageHeight);
                var boxWidth = pageWidth - 2 * margin;
                var boxHeight = pageHeight - 2 * margin;
                var scale = Math.Min(boxWidth / pw, boxHeight / ph);
                var width = pw * scale;
                var height = ph * scale;
                return new ImagePlacement(
                    pageWidth,
                    pageHeight,
                    (pageWidth - width) / 2,
                    (pageHeight - height) / 2,
                    width,
                    height);
            }
            case ImageFitMode.Fill:
            {
                // Cover the whole page and crop what does not fit. No margins.
                var scale = Math.Max(pageWidth / pw, pageHeight / ph);
                var width = pw * scale;
                var height = ph * scale;
                return new ImagePlacement(
                    pageWidth,
                    pageHeight,
                    (pageWidth - width) / 2,
                    (pageHeight - height) / 2,
                    width,
                    height);
            }
            case ImageFitMode.Stretch:
            {
                var margin = EffectiveMargin(marginPoints, pageWidth, pageHeight);
                return new ImagePlacement(
                    pageWidth,
                    pageHeight,
                    margin,
                    margin,
                    pageWidth - 2 * margin,
                    pageHeight - 2 * margin);
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(fitMode));
        }
    }

    private static double EffectiveMargin(double marginPoints, double pageWidth, double pageHeight)
    {
        // A very large margin must never leave an empty drawing area.
        var maxMargin = Math.Min(pageWidth, pageHeight) / 2.0 - 1.0;
        return Math.Min(marginPoints, maxMargin);
    }
}
