using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace PdfKit.App.Services;

/// <summary>
/// Asks for the password of a locked PDF.
/// </summary>
public static class PasswordDialog
{
    /// <returns>The password, or null when the user cancels.</returns>
    public static async Task<string?> ShowAsync(XamlRoot root, string fileName, bool retry)
    {
        var panel = new StackPanel { Spacing = 12, MinWidth = 320 };
        var message = new TextBlock
        {
            Text = retry
                ? "That password is not correct. Try again."
                : $"\"{fileName}\" is locked. Enter its password to open it.",
            TextWrapping = TextWrapping.Wrap
        };
        var box = new PasswordBox
        {
            PlaceholderText = "Password",
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        var error = new TextBlock
        {
            Text = "Enter a password first.",
            Visibility = Visibility.Collapsed,
            TextWrapping = TextWrapping.Wrap
        };

        panel.Children.Add(message);
        panel.Children.Add(box);
        panel.Children.Add(error);

        var dialog = new ContentDialog
        {
            XamlRoot = root,
            Title = retry ? "Wrong password" : "Password needed",
            Content = panel,
            PrimaryButtonText = retry ? "Try again" : "Unlock",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary
        };

        dialog.PrimaryButtonClick += (_, args) =>
        {
            if (string.IsNullOrEmpty(box.Password))
            {
                args.Cancel = true;
                error.Visibility = Visibility.Visible;
            }
        };

        var result = await dialog.ShowAsync();
        return result == ContentDialogResult.Primary ? box.Password : null;
    }
}
