using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using PdfKit.App.Services;
using PdfKit.Core;

namespace PdfKit.App.ViewModels;

/// <summary>Merge tool: join several PDFs in list order into one new PDF.</summary>
public sealed class MergeViewModel : ToolViewModelBase
{
    private PdfFileViewModel? _selectedFile;

    public MergeViewModel()
    {
        AddFilesCommand = new AsyncRelayCommand(AddFilesFromPickerAsync, () => !IsBusy);
        RemoveSelectedCommand = new RelayCommand(RemoveSelected, () => _selectedFile is not null && !IsBusy);
        MoveUpCommand = new RelayCommand(() => MoveSelected(-1), () => CanMove(-1));
        MoveDownCommand = new RelayCommand(() => MoveSelected(1), () => CanMove(1));
        MergeCommand = new RelayCommand(() => _ = MergeAsync(), CanMerge);

        Files.CollectionChanged += (_, _) =>
        {
            MergeCommand.RaiseCanExecuteChanged();
            OnPropertyChanged(nameof(EmptyVisibility));
            OnPropertyChanged(nameof(FilesVisibility));
        };
    }

    public ObservableCollection<PdfFileViewModel> Files { get; } = new();

    public AsyncRelayCommand AddFilesCommand { get; }

    public RelayCommand RemoveSelectedCommand { get; }

    public RelayCommand MoveUpCommand { get; }

    public RelayCommand MoveDownCommand { get; }

    public RelayCommand MergeCommand { get; }

    public Visibility EmptyVisibility => Files.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

    public Visibility FilesVisibility => Files.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

    public async Task AddFilesAsync(IReadOnlyList<string> paths)
    {
        if (IsBusy)
            return;

        ClearMessages();
        var errors = new List<string>();

        foreach (var path in paths)
        {
            if (IsBusy)
                break;

            var result = await LoadPdfAsync(path);
            if (result.Success && result.Info is not null)
                Files.Add(new PdfFileViewModel(path, result.Password, result.Info));
            else if (!string.IsNullOrEmpty(result.ErrorMessage))
                errors.Add(result.ErrorMessage);
        }

        if (errors.Count > 0)
            SetError(string.Join("\n", errors.Distinct()));
    }

    public void SetSelectedFile(PdfFileViewModel? file)
    {
        _selectedFile = file;
        RaiseSelectionCommands();
    }

    protected override void OnBusyChanged()
    {
        AddFilesCommand.RaiseCanExecuteChanged();
        MergeCommand.RaiseCanExecuteChanged();
        RaiseSelectionCommands();
    }

    private async Task AddFilesFromPickerAsync()
    {
        var paths = await FilePickerService.PickPdfFilesAsync(true);
        if (paths.Count > 0)
            await AddFilesAsync(paths);
    }

    private bool CanMerge() => Files.Count >= 1 && !IsBusy;

    private bool CanMove(int delta)
    {
        if (_selectedFile is null || IsBusy)
            return false;

        var index = Files.IndexOf(_selectedFile);
        var target = index + delta;
        return index >= 0 && target >= 0 && target < Files.Count;
    }

    private void RaiseSelectionCommands()
    {
        RemoveSelectedCommand.RaiseCanExecuteChanged();
        MoveUpCommand.RaiseCanExecuteChanged();
        MoveDownCommand.RaiseCanExecuteChanged();
    }

    private void RemoveSelected()
    {
        if (_selectedFile is null || IsBusy)
            return;

        Files.Remove(_selectedFile);
        _selectedFile = null;
        RaiseSelectionCommands();
    }

    private void MoveSelected(int delta)
    {
        if (_selectedFile is null || IsBusy)
            return;

        var index = Files.IndexOf(_selectedFile);
        var target = index + delta;
        if (index < 0 || target < 0 || target >= Files.Count)
            return;

        Files.Move(index, target);
        RaiseSelectionCommands();
    }

    private async Task MergeAsync()
    {
        if (IsBusy || Files.Count == 0)
            return;

        var inputs = Files.Select(file => new MergeInput(file.FilePath, file.Password)).ToList();
        var firstPath = Files[0].FilePath;
        var folder = OutputFolder;

        await RunAsync("Merge PDFs", (progress, token) =>
        {
            var outputPath = OutputPathResolver.CreateOutputPath(firstPath, OutputPathResolver.MergeSuffix, folder);
            return PdfMerger.Merge(inputs, outputPath, progress, token);
        });
    }
}
