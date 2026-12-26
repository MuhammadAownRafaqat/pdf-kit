using PdfSharp.Pdf;

namespace PdfKit.Core;

/// <summary>
/// Builds a new PDF from pages that are reordered, rotated, removed or repeated.
/// </summary>
public static class PdfPageOrganizer
{
    /// <summary>
    /// Applies the arrangement to a new PDF at <paramref name="outputPath"/>.
    /// Pages that are not in the arrangement are removed.
    /// </summary>
    /// <param name="inputPath">Source PDF.</param>
    /// <param name="outputPath">New PDF. Must not exist and must not be the input.</param>
    /// <param name="arrangement">Output pages in order: source page index (zero-based) and extra clockwise rotation.</param>
    /// <param name="password">Password of the input PDF, or null.</param>
    public static PdfResult Apply(
        string inputPath,
        string outputPath,
        IReadOnlyList<PageArrangement> arrangement,
        string? password = null,
        IProgress<OperationProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (arrangement is null || arrangement.Count == 0)
            throw new InvalidPageSelectionException("Keep at least one page in the PDF.");

        foreach (var item in arrangement)
        {
            if (item.SourcePageIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(arrangement), "A page index cannot be negative.");

            // Throws ArgumentException when the rotation is not a multiple of 90.
            NormalizeRotation(item.RotationDegrees);
        }

        var fullOutput = OutputPathResolver.EnsureOutputAvailable(outputPath, new[] { inputPath });

        return PdfFile.Run(fullOutput, () =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var input = PdfFile.OpenForImport(inputPath, password);

            foreach (var item in arrangement)
            {
                if (item.SourcePageIndex >= input.PageCount)
                {
                    var count = input.PageCount == 1 ? "1 page" : $"{input.PageCount} pages";
                    throw new InvalidPageSelectionException($"Page {item.SourcePageIndex + 1} does not exist. This PDF has {count}.");
                }
            }

            progress?.Report(new OperationProgress(0, arrangement.Count, "Starting organize..."));

            using var output = new PdfDocument();

            for (var i = 0; i < arrangement.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var item = arrangement[i];
                var page = output.AddPage(input.Pages[item.SourcePageIndex]);
                var rotation = NormalizeRotation(item.RotationDegrees);
                if (rotation != 0)
                    page.Rotate = NormalizeRotation(page.Rotate + rotation);

                progress?.Report(new OperationProgress(i + 1, arrangement.Count, $"Page {i + 1} of {arrangement.Count}"));
            }

            PdfFile.Save(output, fullOutput);
            return new PdfResult(fullOutput, arrangement.Count);
        });
    }

    /// <summary>
    /// Makes a rotation value one of 0, 90, 180 or 270. Throws ArgumentException for other values.
    /// </summary>
    public static int NormalizeRotation(int degrees)
    {
        if (degrees % 90 != 0)
            throw new ArgumentException("Rotation must be a multiple of 90 degrees.", nameof(degrees));

        return ((degrees % 360) + 360) % 360;
    }
}
