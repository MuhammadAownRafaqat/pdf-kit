using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using PdfKit.App.Services;
using PdfKit.Core;

namespace PdfKit.App.ViewModels;

/// <summary>Images to PDF tool: JPG and PNG files become pages in one new PDF.</summary>
public sealed class ImagesToPdfViewModel : ToolViewModelBase
{
    private ImageItemViewModel? _selectedImage;
    private int _pageSizeIndex;
    private int _fitModeIndex;

    public ImagesToPdfViewModel()
    {
        AddImagesCommand = new AsyncRelayCommand(AddImagesFromPickerAsync, () => !IsBusy);
        RemoveSelectedCommand = new RelayCommand(RemoveSelected, () => _selectedImage is not null && !IsBusy);
        MoveUpCommand = new RelayCommand(() => MoveSelected(-1), () => CanMove(-1));
        MoveDownCommand = new RelayCommand(() => MoveSelected(1), () => CanMove(1));
        ConvertCommand = new RelayCommand(() => _ = ConvertAsync(), () => Images.Count >= 1 && !IsBusy);

        Images.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(EmptyVisibility));
            OnPropertyChanged(nameof(ImagesVisibility));
            ConvertCommand.RaiseCanExecuteChanged();
            RaiseSelectionCommands();
        };
    }

    public ObservableCollection<ImageItemViewModel> Images { get; } = new();

    public AsyncRelayCommand AddImagesCommand { get; }

    public RelayCommand RemoveSelectedCommand { get; }

    public RelayCommand MoveUpCommand { get; }

    public RelayCommand MoveDownCommand { get; }

    public RelayCommand ConvertCommand { get; }

    /// <summary>0 = A4, 1 = Letter.</summary>
    public int PageSizeIndex
    {
        get => _pageSizeIndex;
        set => SetProperty(ref _pageSizeIndex, value);
    }

    /// <summary>0 = Fit, 1 = Fill, 2 = Stretch.</summary>
    public int FitModeIndex
    {
        get => _fitModeIndex;
        set => SetProperty(ref _fitModeIndex, value);
    }

    public Visibility EmptyVisibility => Images.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

    public Visibility ImagesVisibility => Images.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

    public async Task AddFilesAsync(IReadOnlyList<string> paths)
    {
        if (IsBusy)
            return;

        var images = paths.Where(IsImage).ToList();
        if (images.Count == 0)
        {
            SetError("PDF Kit makes PDFs from JPG and PNG images. Add JPG or PNG files.");
            return;
        }

        ClearMessages();
        foreach (var path in images)
            Images.Add(new ImageItemViewModel(path));

        await Task.CompletedTask;
    }

    public void SetSelectedImage(ImageItemViewModel? image)
    {
        _selectedImage = image;
        RaiseSelectionCommands();
    }

    protected override void OnBusyChanged()
    {
        AddImagesCommand.RaiseCanExecuteChanged();
        ConvertCommand.RaiseCanExecuteChanged();
        RaiseSelectionCommands();
    }

    private static bool IsImage(string path)
    {
        var extension = Path.GetExtension(path);
        return extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".png", StringComparison.OrdinalIgnoreCase);
    }

    private async Task AddImagesFromPickerAsync()
    {
        var paths = await FilePickerService.PickImageFilesAsync(true);
        if (paths.Count > 0)
            await AddFilesAsync(paths);
    }

    private bool CanMove(int delta)
    {
        if (_selectedImage is null || IsBusy)
            return false;

        var index = Images.IndexOf(_selectedImage);
        var target = index + delta;
        return index >= 0 && target >= 0 && target < Images.Count;
    }

    private void RaiseSelectionCommands()
    {
        RemoveSelectedCommand.RaiseCanExecuteChanged();
        MoveUpCommand.RaiseCanExecuteChanged();
        MoveDownCommand.RaiseCanExecuteChanged();
    }

    private void RemoveSelected()
    {
        if (_selectedImage is null || IsBusy)
            return;

        Images.Remove(_selectedImage);
        _selectedImage = null;
        RaiseSelectionCommands();
    }

    private void MoveSelected(int delta)
    {
        if (_selectedImage is null || IsBusy)
            return;

        var index = Images.IndexOf(_selectedImage);
        var target = index + delta;
        if (index < 0 || target < 0 || target >= Images.Count)
            return;

        Images.Move(index, target);
        RaiseSelectionCommands();
    }

    private async Task ConvertAsync()
    {
        if (IsBusy || Images.Count == 0)
            return;

        var paths = Images.Select(image => image.FilePath).ToList();
        var firstPath = paths[0];
        var folder = OutputFolder;
        var options = new ImageToPdfOptions
        {
            PageSize = PageSizeIndex == 1 ? ImagePageSize.Letter : ImagePageSize.A4,
            FitMode = FitModeIndex switch
            {
                1 => ImageFitMode.Fill,
                2 => ImageFitMode.Stretch,
                _ => ImageFitMode.Fit
            }
        };

        await RunAsync("Images to PDF", (progress, token) =>
        {
            var outputPath = OutputPathResolver.CreateOutputPath(firstPath, string.Empty, folder, ".pdf");
            return ImagesToPdfConverter.Convert(paths, outputPath, options, progress, token);
        });
    }
}
