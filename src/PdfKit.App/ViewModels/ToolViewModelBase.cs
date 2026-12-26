using System.Diagnostics;
using Microsoft.UI.Xaml;
using PdfKit.App.Services;
using PdfKit.Core;

namespace PdfKit.App.ViewModels;

/// <summary>
/// State and behaviour that every tool page shares:
/// busy state, progress, cancel, error and success messages, output folder and recent files.
/// </summary>
public abstract class ToolViewModelBase : ObservableObject
{
    private bool _isBusy;
    private double _progress;
    private string _statusText = string.Empty;
    private string _errorMessage = string.Empty;
    private string _successMessage = string.Empty;
    private string? _outputPath;
    private string? _outputFolder;
    private CancellationTokenSource? _cts;

    protected ToolViewModelBase()
    {
        CancelCommand = new RelayCommand(Cancel, () => IsBusy);
        ChooseFolderCommand = new AsyncRelayCommand(ChooseFolderAsync);
        ClearFolderCommand = new RelayCommand(() => OutputFolder = null);
        OpenOutputFolderCommand = new RelayCommand(ShowOutputInFolder, () => HasOutput);
    }

    /// <summary>The page that owns this view model. Used to place password dialogs.</summary>
    public UIElement? Host { get; set; }

    public RelayCommand CancelCommand { get; }

    public AsyncRelayCommand ChooseFolderCommand { get; }

    public RelayCommand ClearFolderCommand { get; }

    public RelayCommand OpenOutputFolderCommand { get; }

    public bool IsBusy => _isBusy;

    public Visibility BusyVisibility => _isBusy ? Visibility.Visible : Visibility.Collapsed;

    public string StatusText => _statusText;

    public Visibility StatusVisibility => _isBusy || _statusText.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

    public string ErrorMessage => _errorMessage;

    public bool HasError => _errorMessage.Length > 0;

    public string SuccessMessage => _successMessage;

    public bool HasSuccess => _successMessage.Length > 0;

    public bool HasOutput => !string.IsNullOrEmpty(_outputPath);

    public Visibility OutputVisibility => HasOutput ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>Folder chosen by the user. Null means "next to the input file".</summary>
    public string? OutputFolder
    {
        get => _outputFolder;
        set
        {
            if (!SetProperty(ref _outputFolder, value))
                return;

            OnPropertyChanged(nameof(HasOutputFolder));
            OnPropertyChanged(nameof(OutputLocationText));
            OnPropertyChanged(nameof(ClearFolderVisibility));
        }
    }

    public bool HasOutputFolder => !string.IsNullOrEmpty(_outputFolder);

    public string OutputLocationText => HasOutputFolder ? _outputFolder! : "Next to the input file";

    public Visibility ClearFolderVisibility => HasOutputFolder ? Visibility.Visible : Visibility.Collapsed;

    public string? OutputPath
    {
        get => _outputPath;
        private set
        {
            if (_outputPath == value)
                return;

            _outputPath = value;
            OnPropertyChanged(nameof(OutputPath));
            OnPropertyChanged(nameof(HasOutput));
            OnPropertyChanged(nameof(OutputVisibility));
            OpenOutputFolderCommand.RaiseCanExecuteChanged();
        }
    }

    public double Progress
    {
        get => _progress;
        private set
        {
            if (Math.Abs(_progress - value) < 0.01)
                return;

            _progress = value;
            OnPropertyChanged(nameof(Progress));
        }
    }

    protected void ClearMessages()
    {
        SetError(string.Empty);
        _successMessage = string.Empty;
        OnPropertyChanged(nameof(SuccessMessage));
        OnPropertyChanged(nameof(HasSuccess));
        OutputPath = null;
        SetStatus(string.Empty);
        Progress = 0;
    }

    protected void SetError(string message)
    {
        if (_errorMessage == message)
            return;

        _errorMessage = message;
        OnPropertyChanged(nameof(ErrorMessage));
        OnPropertyChanged(nameof(HasError));
    }

    protected void SetStatus(string text)
    {
        if (_statusText == text)
            return;

        _statusText = text;
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(StatusVisibility));
    }

    protected async Task<PdfLoadResult> LoadPdfAsync(string path, string? knownPassword = null)
        => await DocumentLoader.LoadPdfAsync(path, Host, knownPassword);

    protected void Cancel()
    {
        if (!IsBusy)
            return;

        _cts?.Cancel();
        SetStatus("Cancelling...");
    }

    /// <summary>
    /// Runs one PDF operation on a background thread with progress, cancel and clear messages.
    /// </summary>
    protected async Task RunAsync(string toolName, Func<IProgress<OperationProgress>, CancellationToken, PdfResult> operation)
    {
        if (IsBusy)
            return;

        ClearMessages();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        SetBusy(true);
        SetStatus("Working...");

        var progress = new Progress<OperationProgress>(report =>
        {
            if (!IsBusy)
                return;

            Progress = report.Percentage;
            SetStatus(report.Message);
        });

        try
        {
            var result = await Task.Run(() => operation(progress, token), token);

            Progress = 100;
            OutputPath = result.OutputPath;
            var pages = result.PageCount == 1 ? "1 page" : $"{result.PageCount} pages";
            _successMessage = $"Saved \"{Path.GetFileName(result.OutputPath)}\" ({pages}).";
            OnPropertyChanged(nameof(SuccessMessage));
            OnPropertyChanged(nameof(HasSuccess));
            SetStatus(string.Empty);
            RecentFilesService.Add(result.OutputPath, toolName);
        }
        catch (OperationCanceledException)
        {
            Progress = 0;
            SetStatus("Cancelled. No file was saved.");
        }
        catch (PdfKitException ex)
        {
            Progress = 0;
            SetStatus(string.Empty);
            SetError(ex.Message);
        }
        catch (Exception ex)
        {
            Progress = 0;
            SetStatus(string.Empty);
            SetError("Something went wrong: " + ex.Message);
        }
        finally
        {
            _cts?.Dispose();
            _cts = null;
            SetBusy(false);
        }
    }

    protected virtual void OnBusyChanged()
    {
    }

    private void SetBusy(bool value)
    {
        if (_isBusy == value)
            return;

        _isBusy = value;
        OnPropertyChanged(nameof(IsBusy));
        OnPropertyChanged(nameof(BusyVisibility));
        OnPropertyChanged(nameof(StatusVisibility));
        CancelCommand.RaiseCanExecuteChanged();
        OnBusyChanged();
    }

    private async Task ChooseFolderAsync()
    {
        var folder = await FilePickerService.PickFolderAsync();
        if (!string.IsNullOrEmpty(folder))
            OutputFolder = folder;
    }

    private void ShowOutputInFolder()
    {
        if (string.IsNullOrEmpty(_outputPath))
            return;

        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{_outputPath}\"") { UseShellExecute = true });
        }
        catch
        {
            // Opening Explorer is a convenience only.
        }
    }
}
