using Microsoft.UI.Xaml;
using PdfKit.Core;

namespace PdfKit.App.Services;

/// <summary>Result of opening one PDF for a tool.</summary>
public sealed record PdfLoadResult(string? Password, PdfDocumentInfo? Info, string? ErrorMessage, bool Cancelled)
{
    public bool Success => Info is not null;
}

/// <summary>
/// Reads facts about a PDF and asks for the password when the PDF is locked.
/// </summary>
public static class DocumentLoader
{
    public static async Task<PdfLoadResult> LoadPdfAsync(string path, UIElement? owner, string? knownPassword = null)
    {
        var password = string.IsNullOrEmpty(knownPassword) ? null : knownPassword;
        var retry = false;

        while (true)
        {
            try
            {
                var info = await Task.Run(() => PdfInspector.Inspect(path, password));
                return new PdfLoadResult(password, info, null, false);
            }
            catch (PdfPasswordRequiredException)
            {
                // Ask for the password below.
            }
            catch (PdfIncorrectPasswordException)
            {
                retry = true;
            }
            catch (PdfKitException ex)
            {
                return new PdfLoadResult(password, null, ex.Message, false);
            }
            catch (Exception ex)
            {
                return new PdfLoadResult(password, null, $"PDF Kit cannot open \"{Path.GetFileName(path)}\". {ex.Message}", false);
            }

            var root = GetXamlRoot(owner);
            if (root is null)
                return new PdfLoadResult(password, null, $"PDF Kit needs the password for \"{Path.GetFileName(path)}\" but cannot show the password box right now.", false);

            var entered = await PasswordDialog.ShowAsync(root, Path.GetFileName(path), retry || password is not null);
            if (entered is null)
                return new PdfLoadResult(password, null, null, true);

            password = entered;
            retry = true;
        }
    }

    public static XamlRoot? GetXamlRoot(UIElement? owner)
        => owner?.XamlRoot ?? (App.MainWindow?.Content as UIElement)?.XamlRoot;
}
