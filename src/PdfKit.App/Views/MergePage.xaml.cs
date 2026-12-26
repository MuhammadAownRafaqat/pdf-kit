using Microsoft.UI.Xaml.Controls;
using PdfKit.App.Services;
using PdfKit.App.ViewModels;

namespace PdfKit.App.Views;

/// <summary>Merge PDFs page.</summary>
public sealed partial class MergePage : Page, IFileDropTarget
{
    public MergePage()
    {
        InitializeComponent();
        ViewModel.Host = this;
    }

    public MergeViewModel ViewModel { get; } = new();

    public bool CanAcceptFiles(IReadOnlyList<string> paths) => paths.Any(IsPdf);

    public Task AddFilesAsync(IReadOnlyList<string> paths)
    {
        var pdfs = paths.Where(IsPdf).ToList();
        return pdfs.Count == 0 ? Task.CompletedTask : ViewModel.AddFilesAsync(pdfs);
    }

    private static bool IsPdf(string path)
        => string.Equals(Path.GetExtension(path), ".pdf", StringComparison.OrdinalIgnoreCase);

    private void FilesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        => ViewModel.SetSelectedFile(FilesList.SelectedItem as PdfFileViewModel);
}
