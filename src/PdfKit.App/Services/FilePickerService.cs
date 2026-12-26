using Windows.Storage;
using Windows.Storage.Pickers;

namespace PdfKit.App.Services;

/// <summary>
/// Opens the Windows file and folder pickers. Pickers only read local files.
/// </summary>
public static class FilePickerService
{
    public static Task<IReadOnlyList<string>> PickPdfFilesAsync(bool multiple = true)
        => PickFilesAsync(new[] { ".pdf" }, multiple);

    public static Task<IReadOnlyList<string>> PickImageFilesAsync(bool multiple = true)
        => PickFilesAsync(new[] { ".jpg", ".jpeg", ".png" }, multiple);

    private static async Task<IReadOnlyList<string>> PickFilesAsync(IEnumerable<string> extensions, bool multiple)
    {
        try
        {
            var picker = new FileOpenPicker
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                ViewMode = PickerViewMode.List
            };
            foreach (var extension in extensions)
                picker.FileTypeFilter.Add(extension);

            InitializeWithMainWindow(picker);

            if (multiple)
            {
                var files = await picker.PickMultipleFilesAsync();
                return files is null
                    ? Array.Empty<string>()
                    : files.Select(file => file.Path).Where(path => !string.IsNullOrWhiteSpace(path)).ToList();
            }

            var single = await picker.PickSingleFileAsync();
            return single is null || string.IsNullOrWhiteSpace(single.Path)
                ? Array.Empty<string>()
                : new[] { single.Path };
        }
        catch
        {
            return Array.Empty<string>();
        }
    }

    public static async Task<string?> PickFolderAsync()
    {
        try
        {
            var picker = new FolderPicker
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary
            };
            picker.FileTypeFilter.Add("*");
            InitializeWithMainWindow(picker);

            var folder = await picker.PickSingleFolderAsync();
            return folder?.Path;
        }
        catch
        {
            return null;
        }
    }

    private static void InitializeWithMainWindow(object picker)
    {
        var window = App.MainWindow;
        if (window is null)
            return;

        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
        WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);
    }
}
