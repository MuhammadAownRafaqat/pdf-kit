using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace PdfKit.Core;

/// <summary>
/// Shared file and error handling for all PDF operations.
/// </summary>
internal static class PdfFile
{
    internal static string DisplayName(string path)
    {
        var name = Path.GetFileName(path);
        return string.IsNullOrEmpty(name) ? path : name;
    }

    internal static void EnsureExists(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("A file path is required.", nameof(path));

        if (!File.Exists(path))
            throw new PdfKitException($"The file \"{DisplayName(path)}\" was not found.");
    }

    /// <summary>
    /// Opens a PDF for reading pages. Never modifies the file on disk.
    /// </summary>
    /// <param name="path">PDF file path.</param>
    /// <param name="password">Password, or null/empty when the PDF is not locked.</param>
    internal static PdfDocument OpenForImport(string path, string? password)
    {
        EnsureExists(path);

        if (PdfReader.TestPdfFile(path) == 0)
            throw Corrupt(path);

        var rejected = false;
        PdfDocument? document;

        try
        {
            var effectivePassword = string.IsNullOrEmpty(password) ? null : password;

            // The provider is called only when the password is missing or wrong.
            // We abort and check the flag, so we never depend on the library's message text.
            document = PdfReader.Open(path, effectivePassword, PdfDocumentOpenMode.Import, args =>
            {
                args.Abort = true;
                rejected = true;
            });
        }
        catch (Exception ex) when (ex is not PdfKitException)
        {
            throw MapReadException(path, ex);
        }

        if (document is null)
        {
            if (rejected)
            {
                if (string.IsNullOrEmpty(password))
                    throw new PdfPasswordRequiredException($"\"{DisplayName(path)}\" is password protected. Enter its password to continue.");

                throw new PdfIncorrectPasswordException($"The password for \"{DisplayName(path)}\" is not correct.");
            }

            throw Corrupt(path);
        }

        try
        {
            if (document.PageCount < 1)
            {
                document.Dispose();
                throw new PdfFileCorruptException($"PDF Kit cannot open \"{DisplayName(path)}\". The file has no pages.");
            }
        }
        catch (Exception ex) when (ex is not PdfKitException)
        {
            document.Dispose();
            throw MapReadException(path, ex);
        }

        return document;
    }

    /// <summary>
    /// Runs the body of an operation. If it fails, the new output file is removed.
    /// </summary>
    internal static PdfResult Run(string outputPath, Func<PdfResult> body)
    {
        try
        {
            return body();
        }
        catch
        {
            TryDelete(outputPath);
            throw;
        }
    }

    internal static void Save(PdfDocument document, string outputPath)
    {
        try
        {
            document.Save(outputPath);
        }
        catch (Exception ex) when (ex is not PdfKitException)
        {
            throw new PdfKitException(
                $"PDF Kit cannot save \"{DisplayName(outputPath)}\". Close the file if it is open in another program, then try again.",
                ex);
        }
    }

    internal static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // The original error is more useful than a cleanup error.
        }
    }

    private static PdfFileCorruptException Corrupt(string path)
        => new($"PDF Kit cannot open \"{DisplayName(path)}\". The file is damaged or is not a PDF.");

    private static PdfKitException MapReadException(string path, Exception ex)
    {
        if (ex is IOException or UnauthorizedAccessException)
        {
            return new PdfKitException(
                $"PDF Kit cannot read \"{DisplayName(path)}\". Close the file in other programs and try again.",
                ex);
        }

        return new PdfFileCorruptException(
            $"PDF Kit cannot open \"{DisplayName(path)}\". The file is damaged or is not a PDF.",
            ex);
    }
}
