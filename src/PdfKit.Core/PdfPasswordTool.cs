using PdfSharp.Pdf;

namespace PdfKit.Core;

/// <summary>
/// Adds or removes a password on a PDF. Always writes a new file.
/// </summary>
public static class PdfPasswordTool
{
    /// <summary>
    /// Writes a copy of the PDF that needs <paramref name="newPassword"/> to open.
    /// </summary>
    /// <param name="inputPath">Source PDF.</param>
    /// <param name="outputPath">New PDF. Must not exist and must not be the input.</param>
    /// <param name="newPassword">Password that the reader must enter.</param>
    /// <param name="currentPassword">Password of the source PDF, if it is already locked.</param>
    /// <param name="ownerPassword">Owner password. Defaults to the new password.</param>
    public static PdfResult Protect(
        string inputPath,
        string outputPath,
        string newPassword,
        string? currentPassword = null,
        string? ownerPassword = null,
        IProgress<OperationProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(newPassword))
            throw new PdfKitException("Enter a password to protect the PDF.");

        var fullOutput = OutputPathResolver.EnsureOutputAvailable(outputPath, new[] { inputPath });

        return PdfFile.Run(fullOutput, () =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var input = PdfFile.OpenForImport(inputPath, currentPassword);
            using var output = CopyPages(input, "Protecting", progress, cancellationToken);

            // AES 128-bit encryption, the strongest method that works in PDF 1.6 and all current readers.
            output.SecurityHandler.SetEncryptionToV4UsingAES();
            output.SecuritySettings.UserPassword = newPassword;
            output.SecuritySettings.OwnerPassword = string.IsNullOrEmpty(ownerPassword) ? newPassword : ownerPassword;

            PdfFile.Save(output, fullOutput);
            return new PdfResult(fullOutput, input.PageCount);
        });
    }

    /// <summary>
    /// Writes an unlocked copy of a password-protected PDF.
    /// </summary>
    /// <param name="inputPath">Source PDF.</param>
    /// <param name="outputPath">New PDF. Must not exist and must not be the input.</param>
    /// <param name="currentPassword">Password that opens the source PDF.</param>
    public static PdfResult Unprotect(
        string inputPath,
        string outputPath,
        string currentPassword,
        IProgress<OperationProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var fullOutput = OutputPathResolver.EnsureOutputAvailable(outputPath, new[] { inputPath });

        return PdfFile.Run(fullOutput, () =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var input = PdfFile.OpenForImport(inputPath, currentPassword);
            using var output = CopyPages(input, "Removing the password", progress, cancellationToken);

            // A new document has no encryption. Imported pages are already decrypted.
            PdfFile.Save(output, fullOutput);
            return new PdfResult(fullOutput, input.PageCount);
        });
    }

    private static PdfDocument CopyPages(
        PdfDocument input,
        string message,
        IProgress<OperationProgress>? progress,
        CancellationToken cancellationToken)
    {
        progress?.Report(new OperationProgress(0, input.PageCount, "Starting..."));

        var output = new PdfDocument();
        try
        {
            for (var i = 0; i < input.PageCount; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                output.AddPage(input.Pages[i]);
                progress?.Report(new OperationProgress(i + 1, input.PageCount, $"{message}: page {i + 1} of {input.PageCount}"));
            }

            return output;
        }
        catch
        {
            output.Dispose();
            throw;
        }
    }
}
