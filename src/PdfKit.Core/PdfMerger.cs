using PdfSharp.Pdf;

namespace PdfKit.Core;

/// <summary>
/// Joins several PDFs into one new PDF, in the given order.
/// </summary>
public static class PdfMerger
{
    /// <summary>
    /// Merges the input PDFs into a new file at <paramref name="outputPath"/>.
    /// The inputs are never changed. The output path must not exist and must not be an input.
    /// </summary>
    public static PdfResult Merge(
        IReadOnlyList<MergeInput> inputs,
        string outputPath,
        IProgress<OperationProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (inputs is null || inputs.Count == 0)
            throw new ArgumentException("Add at least one PDF to merge.", nameof(inputs));

        var fullOutput = OutputPathResolver.EnsureOutputAvailable(outputPath, inputs.Select(input => input.FilePath));

        return PdfFile.Run(fullOutput, () =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            var opened = new List<PdfDocument>(inputs.Count);
            try
            {
                // Open every input first. A locked or damaged input fails before any page is copied.
                foreach (var input in inputs)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    opened.Add(PdfFile.OpenForImport(input.FilePath, input.Password));
                }

                progress?.Report(new OperationProgress(0, inputs.Count, "Starting merge..."));

                using var output = new PdfDocument();
                var pageCount = 0;

                for (var i = 0; i < opened.Count; i++)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var source = opened[i];
                    for (var pageIndex = 0; pageIndex < source.PageCount; pageIndex++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        output.AddPage(source.Pages[pageIndex]);
                        pageCount++;
                    }

                    progress?.Report(new OperationProgress(
                        i + 1,
                        inputs.Count,
                        $"Merged {PdfFile.DisplayName(inputs[i].FilePath)}"));
                }

                PdfFile.Save(output, fullOutput);
                return new PdfResult(fullOutput, pageCount);
            }
            finally
            {
                // Inputs stay open until the output is saved because imported pages refer to them.
                foreach (var document in opened)
                    document.Dispose();
            }
        });
    }
}
