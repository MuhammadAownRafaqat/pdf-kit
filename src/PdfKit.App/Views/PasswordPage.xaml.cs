using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PdfKit.App.Services;
using PdfKit.App.ViewModels;

namespace PdfKit.App.Views;

/// <summary>Password protect page.</summary>
public sealed partial class PasswordPage : Page, IFileDropTarget
{
    public PasswordPage()
    {
        InitializeComponent();
        ViewModel.Host = this;
    }

    public PasswordViewModel ViewModel { get; } = new();

    public bool CanAcceptFiles(IReadOnlyList<string> paths) => paths.Any(IsPdf);

    public Task AddFilesAsync(IReadOnlyList<string> paths)
    {
        var pdfs = paths.Where(IsPdf).ToList();
        return pdfs.Count == 0 ? Task.CompletedTask : ViewModel.AddFilesAsync(pdfs);
    }

    private static bool IsPdf(string path)
        => string.Equals(Path.GetExtension(path), ".pdf", StringComparison.OrdinalIgnoreCase);

    private void ProtectMode_Checked(object sender, RoutedEventArgs e) => ViewModel.SetMode(PasswordMode.Protect);

    private void UnprotectMode_Checked(object sender, RoutedEventArgs e) => ViewModel.SetMode(PasswordMode.Unprotect);

    private void NewPasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        => ViewModel.SetNewPassword(NewPasswordBox.Password);

    private void ConfirmPasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        => ViewModel.SetConfirmPassword(ConfirmPasswordBox.Password);
}
