namespace PdfKit.App.Services;

/// <summary>
/// A page that can take files dropped on the window.
/// </summary>
public interface IFileDropTarget
{
    /// <summary>Returns true when the page can use at least one of the dropped files.</summary>
    bool CanAcceptFiles(IReadOnlyList<string> paths);

    /// <summary>Adds the dropped files to the page.</summary>
    Task AddFilesAsync(IReadOnlyList<string> paths);
}
