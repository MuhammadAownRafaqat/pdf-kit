using PdfSharp.Pdf;

namespace PdfKit.Core;

/// <summary>
/// Copies selected pages of one PDF into a new PDF.
/// </summary>
public static class PdfPageExtractor
{
    /// <summary>
    /// Extracts pages into a new file at <paramref name="outputPath"/>.
    /// </summary>
    /// <param name="inputPath">Source PDF.</param>
    /// <param name="outputPath">New PDF. Must not exist and must not be the input.</param>
    /// <param name="pages">1-based page numbers, in the wanted order. Duplicates are allowed.</param>
    /// <param name="password">Password of the input PDF, or null.</param>
    public static PdfResult ExtractPages(
        string inputPath,
        string outputPath,
        IReadOnlyList<int> pages,
        string? password = null,
        IProgress<OperationProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (pages is null || pages.Count == 0)
            throw new InvalidPageSelectionException("Choose at least one page to extract.");

        var fullOutput = OutputPathResolver.EnsureOutputAvailable(outputPath, new[] { inputPath });

        return PdfFile.Run(fullOutput, () =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var input = PdfFile.OpenForImport(inputPath, password);

            foreach (var pageNumber in pages)
            {
                if (pageNumber < 1 || pageNumber > input.PageCount)
                {
                    var count = input.PageCount == 1 ? "1 page" : $"{input.PageCount} pages";
                    throw new InvalidPageSelectionException($"Page {pageNumber} does not exist. This PDF has {count}.");
                }
            }

            progress?.Report(new OperationProgress(0, pages.Count, "Starting extract..."));

            using var output = new PdfDocument();

            for (var i = 0; i < pages.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                output.AddPage(input.Pages[pages[i] - 1]);
                progress?.Report(new OperationProgress(i + 1, pages.Count, $"Page {pages[i]} of {input.PageCount}"));
            }

            PdfFile.Save(output, fullOutput);
            return new PdfResult(fullOutput, pages.Count);
        });
    }
}
