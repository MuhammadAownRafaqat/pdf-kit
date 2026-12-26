using Microsoft.UI.Xaml.Controls;
using PdfKit.App.Services;
using PdfKit.App.ViewModels;

namespace PdfKit.App.Views;

/// <summary>Extract pages page.</summary>
public sealed partial class SplitPage : Page, IFileDropTarget
{
    public SplitPage()
    {
        InitializeComponent();
        ViewModel.Host = this;
    }

    public SplitViewModel ViewModel { get; } = new();

    public bool CanAcceptFiles(IReadOnlyList<string> paths) => paths.Any(IsPdf);

    public Task AddFilesAsync(IReadOnlyList<string> paths)
    {
        var pdfs = paths.Where(IsPdf).ToList();
        return pdfs.Count == 0 ? Task.CompletedTask : ViewModel.AddFilesAsync(pdfs);
    }

    private static bool IsPdf(string path)
        => string.Equals(Path.GetExtension(path), ".pdf", StringComparison.OrdinalIgnoreCase);
}
