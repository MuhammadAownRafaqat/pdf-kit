using PdfSharp.Pdf.IO;

namespace PdfKit.Core;

/// <summary>
/// Reads basic facts about a PDF: page count and whether it needs a password.
/// </summary>
public static class PdfInspector
{
    /// <summary>
    /// Returns true when the PDF needs a password to open.
    /// </summary>
    public static bool IsEncrypted(string path)
    {
        PdfFile.EnsureExists(path);

        if (PdfReader.TestPdfFile(path) == 0)
            throw new PdfFileCorruptException($"PDF Kit cannot open \"{PdfFile.DisplayName(path)}\". The file is damaged or is not a PDF.");

        var needsPassword = false;

        try
        {
            // Opening without a password calls the provider only when a password is required.
            // PDFs that are protected by an owner password only open here with an empty user password.
            using var document = PdfReader.Open(path, null, PdfDocumentOpenMode.Import, args =>
            {
                args.Abort = true;
                needsPassword = true;
            });

            if (document is null)
                return needsPassword;

            _ = document.PageCount;
            return false;
        }
        catch (Exception ex) when (ex is not PdfKitException)
        {
            if (ex is IOException or UnauthorizedAccessException)
            {
                throw new PdfKitException(
                    $"PDF Kit cannot read \"{PdfFile.DisplayName(path)}\". Close the file in other programs and try again.",
                    ex);
            }

            throw new PdfFileCorruptException(
                $"PDF Kit cannot open \"{PdfFile.DisplayName(path)}\". The file is damaged or is not a PDF.",
                ex);
        }
    }

    /// <summary>
    /// Reads facts about a PDF. Throws PdfPasswordRequiredException when the PDF needs a password.
    /// </summary>
    public static PdfDocumentInfo Inspect(string path, string? password = null)
    {
        PdfFile.EnsureExists(path);

        var isEncrypted = IsEncrypted(path);
        var fileInfo = new FileInfo(path);

        using var document = PdfFile.OpenForImport(path, password);
        return new PdfDocumentInfo(
            Path.GetFullPath(path),
            Path.GetFileName(path),
            document.PageCount,
            isEncrypted,
            fileInfo.Length);
    }
}
