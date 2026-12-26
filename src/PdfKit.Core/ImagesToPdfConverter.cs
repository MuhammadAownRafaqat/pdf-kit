using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace PdfKit.Core;

/// <summary>
/// Makes one PDF from JPG and PNG images. One image per page.
/// </summary>
public static class ImagesToPdfConverter
{
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png" };

    /// <summary>
    /// Converts images into a new PDF at <paramref name="outputPath"/>, in the given order.
    /// </summary>
    public static PdfResult Convert(
        IReadOnlyList<string> imagePaths,
        string outputPath,
        ImageToPdfOptions? options = null,
        IProgress<OperationProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (imagePaths is null || imagePaths.Count == 0)
            throw new ArgumentException("Add at least one JPG or PNG image.", nameof(imagePaths));

        options ??= new ImageToPdfOptions();

        var fullOutput = OutputPathResolver.EnsureOutputAvailable(outputPath, imagePaths);

        return PdfFile.Run(fullOutput, () =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            foreach (var path in imagePaths)
            {
                PdfFile.EnsureExists(path);

                if (!AllowedExtensions.Contains(Path.GetExtension(path).ToLowerInvariant()))
                    throw new PdfKitException($"\"{PdfFile.DisplayName(path)}\" is not a JPG or PNG image. Use JPG or PNG files.");
            }

            progress?.Report(new OperationProgress(0, imagePaths.Count, "Starting images to PDF..."));

            using var output = new PdfDocument();

            for (var i = 0; i < imagePaths.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var path = imagePaths[i];
                XImage image;
                try
                {
                    image = XImage.FromFile(path);
                }
                catch (Exception ex)
                {
                    throw new PdfKitException(
                        $"\"{PdfFile.DisplayName(path)}\" cannot be read as a JPG or PNG image. The file may be damaged.",
                        ex);
                }

                using (image)
                {
                    var placement = ImageLayout.Compute(
                        options.PageSize,
                        image.PixelWidth,
                        image.PixelHeight,
                        options.FitMode,
                        options.MarginPoints);

                    var page = output.AddPage();
                    page.Width = XUnit.FromPoint(placement.PageWidth);
                    page.Height = XUnit.FromPoint(placement.PageHeight);

                    using var gfx = XGraphics.FromPdfPage(page);

                    // White background so transparent PNG areas do not turn black.
                    gfx.DrawRectangle(XBrushes.White, 0, 0, placement.PageWidth, placement.PageHeight);

                    if (options.FitMode == ImageFitMode.Fill)
                    {
                        // Crop to the page when the scaled image is larger than the page.
                        gfx.IntersectClip(new XRect(0, 0, placement.PageWidth, placement.PageHeight));
                    }

                    gfx.DrawImage(image, placement.ImageX, placement.ImageY, placement.ImageWidth, placement.ImageHeight);
                }

                progress?.Report(new OperationProgress(i + 1, imagePaths.Count, $"Added {PdfFile.DisplayName(path)}"));
            }

            PdfFile.Save(output, fullOutput);
            return new PdfResult(fullOutput, imagePaths.Count);
        });
    }
}
