using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace PdfKit.App;

/// <summary>
/// Application entry point.
/// </summary>
public partial class App : Application
{
    public static MainWindow? MainWindow { get; private set; }

    public App()
    {
        InitializeComponent();
        UnhandledException += OnUnhandledException;
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        MainWindow = new MainWindow();
        MainWindow.Activate();
    }

    /// <summary>
    /// Shows a readable message instead of closing when an unexpected error occurs.
    /// </summary>
    private static void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        _ = ShowUnexpectedErrorAsync(e.Exception);
    }

    private static async Task ShowUnexpectedErrorAsync(Exception exception)
    {
        try
        {
            var root = (MainWindow?.Content as UIElement)?.XamlRoot;
            if (root is null)
                return;

            var dialog = new ContentDialog
            {
                XamlRoot = root,
                Title = "Something went wrong",
                Content = "PDF Kit hit an unexpected problem. Your files were not changed.\n\n" + exception.Message,
                CloseButtonText = "OK"
            };
            await dialog.ShowAsync();
        }
        catch
        {
            // There is nothing else we can do here.
        }
    }
}
