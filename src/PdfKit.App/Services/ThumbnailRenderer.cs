using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Data.Pdf;
using Windows.Storage;
using Windows.Storage.Streams;

namespace PdfKit.App.Services;

/// <summary>
/// Renders PDF pages as pictures with the PDF viewer that is built into Windows.
/// This needs no extra library.
/// </summary>
public static class ThumbnailRenderer
{
    /// <returns>The page picture, or null when the page cannot be rendered.</returns>
    public static async Task<BitmapImage?> RenderAsync(string filePath, uint pageIndex, string? password, uint destinationWidth)
    {
        try
        {
            var file = await StorageFile.GetFileFromPathAsync(filePath);
            var document = await PdfDocument.LoadFromFileAsync(file, password ?? string.Empty);

            using var page = document.GetPage(pageIndex);
            using var stream = new InMemoryRandomAccessStream();

            var options = new PdfPageRenderOptions
            {
                DestinationWidth = destinationWidth,
                BackgroundColor = Microsoft.UI.Colors.White
            };
            await page.RenderToStreamAsync(stream, options);

            stream.Seek(0);
            var bitmap = new BitmapImage();
            await bitmap.SetSourceAsync(stream);
            return bitmap;
        }
        catch
        {
            return null;
        }
    }
}
