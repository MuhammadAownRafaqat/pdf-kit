using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using PdfKit.App.Services;
using PdfKit.App.Views;
using Windows.ApplicationModel.DataTransfer;
using Windows.Graphics;
using Windows.Storage;

namespace PdfKit.App;

/// <summary>
/// Shell window: title bar, left navigation and drag-and-drop for the whole window.
/// </summary>
public sealed partial class MainWindow : Window
{
    private static readonly (string Tag, Type PageType)[] Sections =
    {
        ("Home", typeof(HomePage)),
        ("Merge", typeof(MergePage)),
        ("Extract", typeof(SplitPage)),
        ("Organize", typeof(OrganizePage)),
        ("Images", typeof(ImagesToPdfPage)),
        ("Password", typeof(PasswordPage))
    };

    public MainWindow()
    {
        InitializeComponent();

        Title = "PDF Kit";
        SystemBackdrop = new MicaBackdrop();
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.Resize(new SizeInt32(1180, 800));

        NavView.SelectedItem = NavView.MenuItems[0];
        Navigate("Home");
    }

    /// <summary>Shows a tool page and marks its item in the navigation pane.</summary>
    public void Navigate(string tag)
    {
        Type? pageType = null;
        foreach (var section in Sections)
        {
            if (section.Tag == tag)
            {
                pageType = section.PageType;
                break;
            }
        }

        if (pageType is null)
            return;

        if (ContentFrame.CurrentSourcePageType != pageType)
            ContentFrame.Navigate(pageType);

        foreach (var entry in NavView.MenuItems)
        {
            if (entry is NavigationViewItem item && item.Tag as string == tag)
            {
                if (!ReferenceEquals(NavView.SelectedItem, item))
                    NavView.SelectedItem = item;
                break;
            }
        }
    }

    private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is NavigationViewItem item && item.Tag is string tag)
            Navigate(tag);
    }

    private void Root_DragOver(object sender, DragEventArgs e)
    {
        if (e.DataView.Contains(StandardDataFormats.StorageItems))
        {
            e.AcceptedOperation = DataPackageOperation.Copy;
            if (e.DragUIOverride is not null)
            {
                e.DragUIOverride.Caption = "Add to PDF Kit";
                e.DragUIOverride.IsCaptionVisible = true;
                e.DragUIOverride.IsGlyphVisible = true;
            }
        }
        else
        {
            e.AcceptedOperation = DataPackageOperation.None;
        }
    }

    private async void Root_Drop(object sender, DragEventArgs e)
    {
        if (!e.DataView.Contains(StandardDataFormats.StorageItems))
            return;

        IReadOnlyList<IStorageItem> items;
        try
        {
            items = await e.DataView.GetStorageItemsAsync();
        }
        catch
        {
            return;
        }

        var paths = items
            .OfType<StorageFile>()
            .Select(file => file.Path)
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .ToList();

        if (paths.Count == 0)
            return;

        await HandleDroppedFilesAsync(paths);
    }

    private async Task HandleDroppedFilesAsync(IReadOnlyList<string> paths)
    {
        // The current tool can take the files?
        if (ContentFrame.Content is IFileDropTarget current && current.CanAcceptFiles(paths))
        {
            await current.AddFilesAsync(paths);
            return;
        }

        var pdfs = paths.Where(IsPdf).ToList();
        var images = paths.Where(IsImage).ToList();

        if (pdfs.Count == 0 && images.Count == 0)
        {
            await ShowMessageAsync("Unsupported files", "PDF Kit opens PDF, JPG and PNG files. Drop those files on the window.");
            return;
        }

        if (pdfs.Count > 0 && images.Count > 0)
        {
            await ShowMessageAsync("Mixed files", "Drop PDF files together, or images together. They open in different tools.");
            return;
        }

        string tag;
        if (pdfs.Count > 0)
            tag = pdfs.Count == 1 ? "Organize" : "Merge";
        else
            tag = "Images";

        Navigate(tag);
        await Task.Yield();

        if (ContentFrame.Content is IFileDropTarget target)
            await target.AddFilesAsync(pdfs.Count > 0 ? pdfs : images);
    }

    private async Task ShowMessageAsync(string title, string message)
    {
        var root = (Content as UIElement)?.XamlRoot;
        if (root is null)
            return;

        var dialog = new ContentDialog
        {
            XamlRoot = root,
            Title = title,
            Content = message,
            CloseButtonText = "OK"
        };
        await dialog.ShowAsync();
    }

    private static bool IsPdf(string path)
        => string.Equals(Path.GetExtension(path), ".pdf", StringComparison.OrdinalIgnoreCase);

    private static bool IsImage(string path)
    {
        var extension = Path.GetExtension(path);
        return extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".png", StringComparison.OrdinalIgnoreCase);
    }
}
