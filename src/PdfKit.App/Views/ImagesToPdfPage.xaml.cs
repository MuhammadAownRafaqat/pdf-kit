using Microsoft.UI.Xaml.Controls;
using PdfKit.App.Services;
using PdfKit.App.ViewModels;

namespace PdfKit.App.Views;

/// <summary>Images to PDF page.</summary>
public sealed partial class ImagesToPdfPage : Page, IFileDropTarget
{
    public ImagesToPdfPage()
    {
        InitializeComponent();
        ViewModel.Host = this;
    }

    public ImagesToPdfViewModel ViewModel { get; } = new();

    public bool CanAcceptFiles(IReadOnlyList<string> paths) => paths.Any(IsImage);

    public Task AddFilesAsync(IReadOnlyList<string> paths)
    {
        var images = paths.Where(IsImage).ToList();
        return images.Count == 0 ? Task.CompletedTask : ViewModel.AddFilesAsync(images);
    }

    private static bool IsImage(string path)
    {
        var extension = Path.GetExtension(path);
        return extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".png", StringComparison.OrdinalIgnoreCase);
    }

    private void ImagesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        => ViewModel.SetSelectedImage(ImagesList.SelectedItem as ImageItemViewModel);
}
