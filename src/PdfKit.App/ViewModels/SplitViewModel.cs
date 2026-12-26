using Microsoft.UI.Xaml;
using PdfKit.App.Services;
using PdfKit.Core;

namespace PdfKit.App.ViewModels;

/// <summary>Extract tool: pull selected pages or page ranges into a new PDF.</summary>
public sealed class SplitViewModel : ToolViewModelBase
{
    private PdfFileViewModel? _source;
    private string _rangeText = string.Empty;
    private string _rangeMessage = "Add a PDF to start.";
    private IReadOnlyList<int>? _pages;

    public SplitViewModel()
    {
        AddFilesCommand = new AsyncRelayCommand(AddFilesFromPickerAsync, () => !IsBusy);
        ExtractCommand = new RelayCommand(() => _ = ExtractAsync(), CanExtract);
    }

    public AsyncRelayCommand AddFilesCommand { get; }

    public RelayCommand ExtractCommand { get; }

    public Visibility EmptyVisibility => _source is null ? Visibility.Visible : Visibility.Collapsed;

    public Visibility SourceVisibility => _source is null ? Visibility.Collapsed : Visibility.Visible;

    public string SourceName => _source?.FileName ?? string.Empty;

    public string SourceDetails => _source?.Details ?? string.Empty;

    public string SourceGlyph => _source?.Glyph ?? "\uE7C3";

    public string AddButtonText => _source is null ? "Add PDF" : "Choose another PDF";

    public string RangeMessage => _rangeMessage;

    /// <summary>Text in the page range box. Bound two-way: the box updates the list of pages when it loses focus.</summary>
    public string RangeText
    {
        get => _rangeText;
        set
        {
            var text = value ?? string.Empty;
            if (_rangeText == text)
                return;

            _rangeText = text;
            OnPropertyChanged(nameof(RangeText));
            RefreshRange();
        }
    }

    public async Task AddFilesAsync(IReadOnlyList<string> paths)
    {
        if (IsBusy)
            return;

        var path = paths.FirstOrDefault(IsPdf);
        if (path is null)
        {
            SetError("Add a PDF file to extract pages from.");
            return;
        }

        ClearMessages();
        var result = await LoadPdfAsync(path);
        if (!result.Success || result.Info is null)
        {
            if (!string.IsNullOrEmpty(result.ErrorMessage))
                SetError(result.ErrorMessage);
            return;
        }

        _source = new PdfFileViewModel(path, result.Password, result.Info);
        RangeText = string.Empty;
        OnPropertyChanged(nameof(EmptyVisibility));
        OnPropertyChanged(nameof(SourceVisibility));
        OnPropertyChanged(nameof(SourceName));
        OnPropertyChanged(nameof(SourceDetails));
        OnPropertyChanged(nameof(SourceGlyph));
        OnPropertyChanged(nameof(AddButtonText));
        RefreshRange();
    }

    protected override void OnBusyChanged()
    {
        AddFilesCommand.RaiseCanExecuteChanged();
        ExtractCommand.RaiseCanExecuteChanged();
    }

    private static bool IsPdf(string path)
        => string.Equals(Path.GetExtension(path), ".pdf", StringComparison.OrdinalIgnoreCase);

    private async Task AddFilesFromPickerAsync()
    {
        var paths = await FilePickerService.PickPdfFilesAsync(false);
        if (paths.Count > 0)
            await AddFilesAsync(paths);
    }

    private void RefreshRange()
    {
        _pages = null;

        if (_source is null)
        {
            _rangeMessage = "Add a PDF to start.";
        }
        else if (string.IsNullOrWhiteSpace(_rangeText))
        {
            _rangeMessage = $"This PDF has {_source.PageCountText}. Type the pages to extract, for example 1-3, 5 or 8-.";
        }
        else
        {
            try
            {
                var pages = PageRangeParser.Parse(_rangeText, _source.PageCount);
                _pages = pages;
                var text = PageRangeParser.Format(pages);
                _rangeMessage = pages.Count == 1
                    ? $"Will extract page {text}."
                    : $"Will extract {pages.Count} pages: {text}.";
            }
            catch (InvalidPageSelectionException ex)
            {
                _rangeMessage = ex.Message;
            }
        }

        OnPropertyChanged(nameof(RangeMessage));
        ExtractCommand.RaiseCanExecuteChanged();
    }

    private bool CanExtract() => _source is not null && _pages is not null && _pages.Count > 0 && !IsBusy;

    private async Task ExtractAsync()
    {
        if (IsBusy || _source is null || _pages is null)
            return;

        var source = _source;
        var pages = _pages;
        var folder = OutputFolder;

        await RunAsync("Extract pages", (progress, token) =>
        {
            var outputPath = OutputPathResolver.CreateOutputPath(source.FilePath, OutputPathResolver.ExtractSuffix, folder);
            return PdfPageExtractor.ExtractPages(source.FilePath, outputPath, pages, source.Password, progress, token);
        });
    }
}
