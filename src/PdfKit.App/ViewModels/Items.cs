using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using PdfKit.App.Services;
using PdfKit.Core;

namespace PdfKit.App.ViewModels;

/// <summary>One PDF in a list. Read-only facts plus the password the user gave, if any.</summary>
public sealed class PdfFileViewModel
{
    public PdfFileViewModel(string filePath, string? password, PdfDocumentInfo info)
    {
        FilePath = filePath;
        Password = password;
        FileName = info.FileName;
        PageCount = info.PageCount;
        IsEncrypted = info.IsEncrypted;
    }

    public string FilePath { get; }

    public string FileName { get; }

    public int PageCount { get; }

    public bool IsEncrypted { get; }

    /// <summary>Password entered for a locked PDF. Null when no password was needed.</summary>
    public string? Password { get; }

    public string PageCountText => PageCount == 1 ? "1 page" : $"{PageCount} pages";

    public string Details => IsEncrypted ? $"{PageCountText} - password protected" : PageCountText;

    public string Glyph => IsEncrypted ? "\uE72E" : "\uE7C3";
}

/// <summary>One image in the Images to PDF list.</summary>
public sealed class ImageItemViewModel
{
    public ImageItemViewModel(string filePath)
    {
        FilePath = filePath;
        FileName = Path.GetFileName(filePath);
        var kind = Path.GetExtension(filePath).TrimStart('.').ToUpperInvariant();
        var size = 0L;
        try
        {
            size = new FileInfo(filePath).Length;
        }
        catch
        {
            // The size is informative only.
        }

        var kilobytes = Math.Max(1, size / 1024);
        Details = $"{kind} - {kilobytes} KB";
    }

    public string FilePath { get; }

    public string FileName { get; }

    public string Details { get; }

    public string Glyph => "\uEB9F";
}

/// <summary>One entry in the home screen recent files list.</summary>
public sealed class RecentFileViewModel
{
    public RecentFileViewModel(RecentFileEntry entry)
    {
        Path = entry.Path;
        FileName = System.IO.Path.GetFileName(entry.Path);
        Tool = entry.Tool;
        DetailText = $"{entry.Tool} - {entry.When.LocalDateTime:dd MMM yyyy, HH:mm}";
    }

    public string Path { get; }

    public string FileName { get; }

    public string Tool { get; }

    public string DetailText { get; }

    public string Glyph => "\uE7C3";
}

/// <summary>One page in the Organize page grid with its thumbnail and pending rotation.</summary>
public sealed class PageThumbnailViewModel : ObservableObject
{
    private readonly RotateTransform _rotate;
    private readonly ScaleTransform _scale;
    private BitmapImage? _thumbnail;

    public PageThumbnailViewModel(int sourcePageIndex)
    {
        SourcePageIndex = sourcePageIndex;
        OriginalPageNumber = sourcePageIndex + 1;
        SourceLabel = $"Original page {OriginalPageNumber}";
        _rotate = new RotateTransform();
        _scale = new ScaleTransform();
        Transform.Children.Add(_rotate);
        Transform.Children.Add(_scale);
    }

    public int SourcePageIndex { get; }

    public int OriginalPageNumber { get; }

    public string SourceLabel { get; }

    /// <summary>Extra clockwise rotation: 0, 90, 180 or 270.</summary>
    public int RotationDegrees { get; private set; }

    public TransformGroup Transform { get; } = new();

    public BitmapImage? Thumbnail
    {
        get => _thumbnail;
        set
        {
            if (SetProperty(ref _thumbnail, value))
                OnPropertyChanged(nameof(HasThumbnail));
        }
    }

    public bool HasThumbnail => _thumbnail is not null;

    public string RotationText => RotationDegrees == 0 ? string.Empty : $"{RotationDegrees}°";

    public void Rotate(int degrees)
    {
        RotationDegrees = ((RotationDegrees + degrees) % 360 + 360) % 360;
        var turned = RotationDegrees % 180 != 0;
        _rotate.Angle = RotationDegrees;
        // Shrink the picture a little when it is on its side so it stays inside the tile.
        _scale.ScaleX = turned ? 0.68 : 1.0;
        _scale.ScaleY = turned ? 0.68 : 1.0;
        OnPropertyChanged(nameof(RotationDegrees));
        OnPropertyChanged(nameof(RotationText));
    }
}
