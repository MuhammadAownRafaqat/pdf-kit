using Microsoft.UI.Xaml;
using PdfKit.App.Services;
using PdfKit.Core;

namespace PdfKit.App.ViewModels;

public enum PasswordMode
{
    Protect,
    Unprotect
}

/// <summary>Password tool: add a password to a PDF, or save an unlocked copy.</summary>
public sealed class PasswordViewModel : ToolViewModelBase
{
    private PdfFileViewModel? _source;
    private PasswordMode _mode = PasswordMode.Protect;
    private string _newPassword = string.Empty;
    private string _confirmPassword = string.Empty;

    public PasswordViewModel()
    {
        AddFilesCommand = new AsyncRelayCommand(AddFilesFromPickerAsync, () => !IsBusy);
        RunCommand = new RelayCommand(() => _ = RunOperationAsync(), () => _source is not null && !IsBusy);
    }

    public AsyncRelayCommand AddFilesCommand { get; }

    public RelayCommand RunCommand { get; }

    public Visibility EmptyVisibility => _source is null ? Visibility.Visible : Visibility.Collapsed;

    public Visibility SourceVisibility => _source is null ? Visibility.Collapsed : Visibility.Visible;

    public string SourceName => _source?.FileName ?? string.Empty;

    public string SourceGlyph => _source?.Glyph ?? "\uE7C3";

    public string SourceDetails
    {
        get
        {
            if (_source is null)
                return string.Empty;

            return _source.IsEncrypted
                ? $"{_source.PageCountText} - locked with a password"
                : $"{_source.PageCountText} - not locked";
        }
    }

    public string AddButtonText => _source is null ? "Add PDF" : "Choose another PDF";

    public bool IsProtectMode => _mode == PasswordMode.Protect;

    public Visibility ProtectFieldsVisibility => IsProtectMode ? Visibility.Visible : Visibility.Collapsed;

    public string ModeHint => IsProtectMode
        ? "Readers must type the password before the PDF opens. Keep the password safe: PDF Kit cannot recover a lost password."
        : "PDF Kit saves a copy that opens without a password. You need the current password to do this. The original file stays locked.";

    public string RunButtonText => IsProtectMode ? "Add password" : "Remove password";

    public string RunGlyph => IsProtectMode ? "\uE72E" : "\uE785";

    public async Task AddFilesAsync(IReadOnlyList<string> paths)
    {
        if (IsBusy)
            return;

        var path = paths.FirstOrDefault(IsPdf);
        if (path is null)
        {
            SetError("Add a PDF file first.");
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
        _newPassword = string.Empty;
        _confirmPassword = string.Empty;
        OnPropertyChanged(nameof(EmptyVisibility));
        OnPropertyChanged(nameof(SourceVisibility));
        OnPropertyChanged(nameof(SourceName));
        OnPropertyChanged(nameof(SourceGlyph));
        OnPropertyChanged(nameof(SourceDetails));
        OnPropertyChanged(nameof(AddButtonText));
        RunCommand.RaiseCanExecuteChanged();
    }

    public void SetMode(PasswordMode mode)
    {
        if (_mode == mode)
            return;

        _mode = mode;
        OnPropertyChanged(nameof(IsProtectMode));
        OnPropertyChanged(nameof(ProtectFieldsVisibility));
        OnPropertyChanged(nameof(ModeHint));
        OnPropertyChanged(nameof(RunButtonText));
        OnPropertyChanged(nameof(RunGlyph));
    }

    public void SetNewPassword(string value) => _newPassword = value ?? string.Empty;

    public void SetConfirmPassword(string value) => _confirmPassword = value ?? string.Empty;

    protected override void OnBusyChanged()
    {
        AddFilesCommand.RaiseCanExecuteChanged();
        RunCommand.RaiseCanExecuteChanged();
    }

    private static bool IsPdf(string path)
        => string.Equals(Path.GetExtension(path), ".pdf", StringComparison.OrdinalIgnoreCase);

    private async Task AddFilesFromPickerAsync()
    {
        var paths = await FilePickerService.PickPdfFilesAsync(false);
        if (paths.Count > 0)
            await AddFilesAsync(paths);
    }

    private async Task RunOperationAsync()
    {
        if (IsBusy || _source is null)
            return;

        var source = _source;
        var folder = OutputFolder;

        if (_mode == PasswordMode.Protect)
        {
            if (string.IsNullOrEmpty(_newPassword))
            {
                ClearMessages();
                SetError("Enter a password to protect the PDF.");
                return;
            }

            if (_newPassword != _confirmPassword)
            {
                ClearMessages();
                SetError("The two passwords do not match. Type the same password in both boxes.");
                return;
            }

            var newPassword = _newPassword;
            await RunAsync("Password protect", (progress, token) =>
            {
                var outputPath = OutputPathResolver.CreateOutputPath(source.FilePath, OutputPathResolver.ProtectSuffix, folder);
                return PdfPasswordTool.Protect(source.FilePath, outputPath, newPassword, source.Password, null, progress, token);
            });
        }
        else
        {
            await RunAsync("Remove password", (progress, token) =>
            {
                var outputPath = OutputPathResolver.CreateOutputPath(source.FilePath, OutputPathResolver.UnprotectSuffix, folder);
                return PdfPasswordTool.Unprotect(source.FilePath, outputPath, source.Password ?? string.Empty, progress, token);
            });
        }
    }
}
