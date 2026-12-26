using Microsoft.UI.Xaml;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;

namespace PdfKit.App.Services;

/// <summary>Reads the file paths of files dropped on a control.</summary>
public static class DropHelper
{
    public static bool HasFiles(DragEventArgs e)
    {
        try
        {
            return e.DataView.Contains(StandardDataFormats.StorageItems);
        }
        catch
        {
            return false;
        }
    }

    public static async Task<IReadOnlyList<string>> GetFilePathsAsync(DragEventArgs e)
    {
        try
        {
            if (!e.DataView.Contains(StandardDataFormats.StorageItems))
                return Array.Empty<string>();

            var items = await e.DataView.GetStorageItemsAsync();
            return items
                .OfType<StorageFile>()
                .Select(file => file.Path)
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .ToList();
        }
        catch
        {
            return Array.Empty<string>();
        }
    }
}
