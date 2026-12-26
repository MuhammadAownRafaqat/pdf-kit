using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using PdfKit.App.Services;
using PdfKit.Core;

namespace PdfKit.App.ViewModels;

/// <summary>Organize tool: page previews that can be reordered, rotated and removed.</summary>
public sealed class OrganizeViewModel : ToolViewModelBase
{
    private const uint ThumbnailWidth = 180;

    private string? _sourcePath;
    private string? _sourcePassword;
    private int _sourcePageCount;
    private PageThumbnailViewModel? _selectedPage;
    private bool _isLoadingPreviews;
    private string _previewStatus = string.Empty;
    private int _loadVersion;

    public OrganizeViewModel()
    {
        Pages.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(SectionTitle));
            RaiseEditCommands();
        };

        AddFilesCommand = new AsyncRelayCommand(AddFilesFromPickerAsync, () => !IsBusy);
        RotateLeftCommand = new RelayCommand(() => RotateSelected(-90), () => _selectedPage is not null && CanEdit);
        RotateRightCommand = new RelayCommand(() => RotateSelected(90), () => _selectedPage is not null && CanEdit);
        DeletePageCommand = new RelayCommand(DeleteSelected, () => _selectedPage is not null && Pages.Count > 1 && CanEdit);
        ResetCommand = new RelayCommand(() => _ = ResetAsync(), () => _sourcePath is not null && CanEdit);
        ApplyCommand = new RelayCommand(() => _ = ApplyAsync(), () => _sourcePath is not null && Pages.Count > 0 && CanEdit);
    }

    public ObservableCollection<PageThumbnailViewModel> Pages { get; } = new();

    public AsyncRelayCommand AddFilesCommand { get; }

    public RelayCommand RotateLeftCommand { get; }

    public RelayCommand RotateRightCommand { get; }

    public RelayCommand DeletePageCommand { get; }

    public RelayCommand ResetCommand { get; }

    public RelayCommand ApplyCommand { get; }

    public Visibility EmptyVisibility => _sourcePath is null ? Visibility.Visible : Visibility.Collapsed;

    public Visibility PagesVisibility => _sourcePath is null ? Visibility.Collapsed : Visibility.Visible;

    public string SectionTitle => _sourcePath is null ? "Page previews" : $"Page previews ({Pages.Count})";

    public string PreviewStatus => _previewStatus;

    public Visibility PreviewStatusVisibility => _previewStatus.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

    private bool CanEdit => !IsBusy && !_isLoadingPreviews;

    public async Task AddFilesAsync(IReadOnlyList<string> paths)
    {
        if (IsBusy)
            return;

        var path = paths.FirstOrDefault(IsPdf);
        if (path is null)
        {
            SetError("Add a PDF file to organize its pages.");
            return;
        }

        // Stop the preview loop of any document that is still loading.
        _loadVersion++;
        _isLoadingPreviews = false;
        SetPreviewStatus(string.Empty);
        RaiseEditCommands();

        ClearMessages();
        var result = await LoadPdfAsync(path);
        if (!result.Success || result.Info is null)
        {
            if (!string.IsNullOrEmpty(result.ErrorMessage))
                SetError(result.ErrorMessage);
            RaiseEditCommands();
            return;
        }

        await ShowDocumentAsync(path, result.Password, result.Info.PageCount);
    }

    public void SetSelectedPage(PageThumbnailViewModel? page)
    {
        _selectedPage = page;
        RaiseEditCommands();
    }

    protected override void OnBusyChanged() => RaiseEditCommands();

    private static bool IsPdf(string path)
        => string.Equals(Path.GetExtension(path), ".pdf", StringComparison.OrdinalIgnoreCase);

    private async Task AddFilesFromPickerAsync()
    {
        var paths = await FilePickerService.PickPdfFilesAsync(false);
        if (paths.Count > 0)
            await AddFilesAsync(paths);
    }

    private async Task ShowDocumentAsync(string path, string? password, int pageCount)
    {
        _loadVersion++;
        var version = _loadVersion;

        _sourcePath = path;
        _sourcePassword = password;
        _sourcePageCount = pageCount;
        _selectedPage = null;
        Pages.Clear();
        for (var i = 0; i < pageCount; i++)
            Pages.Add(new PageThumbnailViewModel(i));

        OnPropertyChanged(nameof(EmptyVisibility));
        OnPropertyChanged(nameof(PagesVisibility));
        OnPropertyChanged(nameof(SectionTitle));

        _isLoadingPreviews = true;
        RaiseEditCommands();
        SetPreviewStatus($"Loading page previews... 0 of {pageCount}");

        for (var i = 0; i < pageCount; i++)
        {
            if (version != _loadVersion)
                return;

            var thumbnail = await ThumbnailRenderer.RenderAsync(path, (uint)i, password, ThumbnailWidth);

            if (version != _loadVersion)
                return;

            if (i < Pages.Count && Pages[i].SourcePageIndex == i)
                Pages[i].Thumbnail = thumbnail;

            SetPreviewStatus($"Loading page previews... {i + 1} of {pageCount}");
        }

        if (version != _loadVersion)
            return;

        _isLoadingPreviews = false;
        SetPreviewStatus(string.Empty);
        RaiseEditCommands();
    }

    private void SetPreviewStatus(string text)
    {
        if (_previewStatus == text)
            return;

        _previewStatus = text;
        OnPropertyChanged(nameof(PreviewStatus));
        OnPropertyChanged(nameof(PreviewStatusVisibility));
    }

    private void RaiseEditCommands()
    {
        RotateLeftCommand.RaiseCanExecuteChanged();
        RotateRightCommand.RaiseCanExecuteChanged();
        DeletePageCommand.RaiseCanExecuteChanged();
        ResetCommand.RaiseCanExecuteChanged();
        ApplyCommand.RaiseCanExecuteChanged();
    }

    private void RotateSelected(int degrees)
    {
        if (_selectedPage is null || !CanEdit)
            return;

        _selectedPage.Rotate(degrees);
    }

    private void DeleteSelected()
    {
        if (_selectedPage is null || Pages.Count <= 1 || !CanEdit)
            return;

        Pages.Remove(_selectedPage);
        _selectedPage = null;
        RaiseEditCommands();
    }

    private async Task ResetAsync()
    {
        if (_sourcePath is null || !CanEdit)
            return;

        ClearMessages();
        await ShowDocumentAsync(_sourcePath, _sourcePassword, _sourcePageCount);
    }

    private async Task ApplyAsync()
    {
        if (_sourcePath is null || Pages.Count == 0 || !CanEdit)
            return;

        var path = _sourcePath;
        var password = _sourcePassword;
        var folder = OutputFolder;
        var arrangement = Pages.Select(page => new PageArrangement(page.SourcePageIndex, page.RotationDegrees)).ToList();

        await RunAsync("Organize pages", (progress, token) =>
        {
            var outputPath = OutputPathResolver.CreateOutputPath(path, OutputPathResolver.OrganizeSuffix, folder);
            return PdfPageOrganizer.Apply(path, outputPath, arrangement, password, progress, token);
        });
    }
}
