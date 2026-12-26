using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PdfKit.App.Services;
using PdfKit.App.ViewModels;
using Windows.ApplicationModel.DataTransfer;

namespace PdfKit.App.Views;

/// <summary>Organize pages page.</summary>
public sealed partial class OrganizePage : Page, IFileDropTarget
{
    public OrganizePage()
    {
        InitializeComponent();
        ViewModel.Host = this;
    }

    public OrganizeViewModel ViewModel { get; } = new();

    public bool CanAcceptFiles(IReadOnlyList<string> paths) => paths.Any(IsPdf);

    public Task AddFilesAsync(IReadOnlyList<string> paths)
    {
        var pdfs = paths.Where(IsPdf).ToList();
        return pdfs.Count == 0 ? Task.CompletedTask : ViewModel.AddFilesAsync(pdfs);
    }

    private static bool IsPdf(string path)
        => string.Equals(Path.GetExtension(path), ".pdf", StringComparison.OrdinalIgnoreCase);

    private void PagesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        => ViewModel.SetSelectedPage(PagesGrid.SelectedItem as PageThumbnailViewModel);

    // File drops on the grid must work too. Dragging a page inside the grid has no storage items,
    // so those drags are left to the built-in reorder behaviour.
    private void PagesGrid_DragOver(object sender, DragEventArgs e)
    {
        if (DropHelper.HasFiles(e))
        {
            e.AcceptedOperation = DataPackageOperation.Copy;
            e.Handled = true;
        }
    }

    private async void PagesGrid_Drop(object sender, DragEventArgs e)
    {
        if (!DropHelper.HasFiles(e))
            return;

        e.Handled = true;
        var paths = await DropHelper.GetFilePathsAsync(e);
        if (paths.Count > 0)
            await AddFilesAsync(paths);
    }
}
