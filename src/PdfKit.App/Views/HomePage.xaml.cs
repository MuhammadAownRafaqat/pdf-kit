using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using PdfKit.App.ViewModels;
using Windows.Storage;
using Windows.System;

namespace PdfKit.App.Views;

/// <summary>Home screen with the tool tiles, recent files and the About panel.</summary>
public sealed partial class HomePage : Page
{
    public HomePage()
    {
        InitializeComponent();
    }

    public HomeViewModel ViewModel { get; } = new();

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        ViewModel.Refresh();
    }

    private void MergeTile_Click(object sender, RoutedEventArgs e) => OpenTool("Merge");

    private void ExtractTile_Click(object sender, RoutedEventArgs e) => OpenTool("Extract");

    private void OrganizeTile_Click(object sender, RoutedEventArgs e) => OpenTool("Organize");

    private void ImagesTile_Click(object sender, RoutedEventArgs e) => OpenTool("Images");

    private void PasswordTile_Click(object sender, RoutedEventArgs e) => OpenTool("Password");

    private static void OpenTool(string tag) => App.MainWindow?.Navigate(tag);

    private async void RecentList_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is not RecentFileViewModel item)
            return;

        try
        {
            var file = await StorageFile.GetFileFromPathAsync(item.Path);
            if (await Launcher.LaunchFileAsync(file))
                return;
        }
        catch
        {
            // The file was moved or deleted. Tell the user below.
        }

        ViewModel.RemoveRecent(item.Path);
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = "File not found",
            Content = $"\"{item.FileName}\" was moved or deleted. It was removed from the list.",
            CloseButtonText = "OK"
        };
        await dialog.ShowAsync();
    }
}
