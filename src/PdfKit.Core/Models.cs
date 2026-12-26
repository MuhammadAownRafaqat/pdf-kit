namespace PdfKit.Core;

/// <summary>
/// Progress of a long operation. Completed and Total are counts of files or pages.
/// </summary>
public sealed record OperationProgress(int Completed, int Total, string Message)
{
    public double Percentage => Total <= 0 ? 0 : Math.Clamp((double)Completed / Total * 100.0, 0, 100);
}

/// <summary>
/// Result of a PDF operation that writes one new file.
/// </summary>
public sealed record PdfResult(string OutputPath, int PageCount);

/// <summary>
/// What PDF Kit knows about an input PDF.
/// </summary>
public sealed record PdfDocumentInfo(string FilePath, string FileName, int PageCount, bool IsEncrypted, long FileSizeBytes);

/// <summary>
/// One input PDF for merge, with its password when it is locked.
/// </summary>
public sealed record MergeInput(string FilePath, string? Password = null);

/// <summary>
/// Page sizes offered for Images to PDF. Values are the PDF points of the portrait page.
/// </summary>
public enum ImagePageSize
{
    A4,
    Letter
}

/// <summary>
/// How an image is placed on the page.
/// </summary>
public enum ImageFitMode
{
    /// <summary>Scale the image to fit inside the page margins. Keep the aspect ratio.</summary>
    Fit,

    /// <summary>Scale the image to cover the whole page and crop what does not fit. Keep the aspect ratio.</summary>
    Fill,

    /// <summary>Stretch the image to the page margins. Do not keep the aspect ratio.</summary>
    Stretch
}

/// <summary>
/// Options for Images to PDF.
/// </summary>
public sealed record ImageToPdfOptions
{
    public ImagePageSize PageSize { get; init; } = ImagePageSize.A4;

    public ImageFitMode FitMode { get; init; } = ImageFitMode.Fit;

    /// <summary>Page margin in PDF points (72 points = 1 inch). Not used by Fill.</summary>
    public double MarginPoints { get; init; } = 24;
}

/// <summary>
/// Where one output page comes from and how much it is turned clockwise.
/// </summary>
/// <param name="SourcePageIndex">Zero-based page index in the input PDF.</param>
/// <param name="RotationDegrees">Extra clockwise rotation: 0, 90, 180 or 270. Negative values are allowed.</param>
public sealed record PageArrangement(int SourcePageIndex, int RotationDegrees = 0);

/// <summary>
/// Page size in PDF points and the rectangle where the image is drawn.
/// </summary>
public sealed record ImagePlacement(
    double PageWidth,
    double PageHeight,
    double ImageX,
    double ImageY,
    double ImageWidth,
    double ImageHeight);
