using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace PdfKit.Core.Tests;

/// <summary>
/// Base class for tests that need their own temporary folder.
/// </summary>
public abstract class TempTestBase : IDisposable
{
    protected TempTestBase()
    {
        Dir = Path.Combine(Path.GetTempPath(), "pdfkit-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Dir);
    }

    protected string Dir { get; }

    protected string P(string fileName) => Path.Combine(Dir, fileName);

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(Dir))
                Directory.Delete(Dir, recursive: true);
        }
        catch
        {
            // Cleanup of the temp folder must not hide a test result.
        }

        GC.SuppressFinalize(this);
    }
}

/// <summary>
/// Reports progress directly on the calling thread, so tests can act on it.
/// </summary>
public sealed class ActionProgress : IProgress<OperationProgress>
{
    private readonly Action<OperationProgress> _action;

    public ActionProgress(Action<OperationProgress> action) => _action = action;

    public List<OperationProgress> Reports { get; } = new();

    public void Report(OperationProgress value)
    {
        Reports.Add(value);
        _action(value);
    }
}

/// <summary>
/// Makes test PDFs and reads facts back from them.
/// Page identity = page width. Page i is 200 + i * 10 points wide and 100 points taller than wide.
/// </summary>
internal static class TestPdf
{
    public static string Create(string path, params double[] widths)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        using var document = new PdfDocument();
        foreach (var width in widths)
        {
            var page = document.AddPage();
            page.Width = XUnit.FromPoint(width);
            page.Height = XUnit.FromPoint(width + 100);
        }

        document.Save(path);
        return path;
    }

    public static string CreatePages(string path, int pageCount, double firstWidth = 200, double step = 10)
        => Create(path, Enumerable.Range(0, pageCount).Select(i => firstWidth + i * step).ToArray());

    public static string CreateWithRotations(string path, params int[] rotations)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        using var document = new PdfDocument();
        for (var i = 0; i < rotations.Length; i++)
        {
            var page = document.AddPage();
            var width = 200 + i * 10;
            page.Width = XUnit.FromPoint(width);
            page.Height = XUnit.FromPoint(width + 100);
            page.Rotate = rotations[i];
            using var gfx = XGraphics.FromPdfPage(page);
            gfx.DrawRectangle(XBrushes.LightGray, 5, 5, 30, 30);
        }

        document.Save(path);
        return path;
    }

    public static string CreateLocked(string path, string password, int pageCount = 2)
    {
        CreatePages(path, pageCount);
        var protectedPath = path + ".locked";
        PdfPasswordTool.Protect(path, protectedPath, password);
        File.Delete(path);
        File.Move(protectedPath, path);
        return path;
    }

    public static List<double> ReadWidths(string path, string? password = null)
    {
        using var document = OpenImport(path, password);
        var widths = new List<double>();
        for (var i = 0; i < document.PageCount; i++)
            widths.Add(Math.Round(document.Pages[i].Width.Point, 2));
        return widths;
    }

    public static List<double> ReadHeights(string path, string? password = null)
    {
        using var document = OpenImport(path, password);
        var heights = new List<double>();
        for (var i = 0; i < document.PageCount; i++)
            heights.Add(Math.Round(document.Pages[i].Height.Point, 2));
        return heights;
    }

    public static List<int> ReadRotations(string path, string? password = null)
    {
        using var document = OpenImport(path, password);
        var rotations = new List<int>();
        for (var i = 0; i < document.PageCount; i++)
            rotations.Add(document.Pages[i].Rotate);
        return rotations;
    }

    private static PdfDocument OpenImport(string path, string? password)
        => PdfReader.Open(path, string.IsNullOrEmpty(password) ? null : password, PdfDocumentOpenMode.Import, passwordProvider: null);

    public static bool HasImageXObject(string path, int pageIndex)
    {
        using var document = PdfReader.Open(path, PdfDocumentOpenMode.Import);
        var page = document.Pages[pageIndex];
        var resources = page.Elements.GetDictionary("/Resources");
        if (resources is null)
            return false;

        var xobjects = resources.Elements.GetDictionary("/XObject");
        if (xobjects is null)
            return false;

        foreach (var key in xobjects.Elements.Keys)
        {
            var xobject = xobjects.Elements.GetDictionary(key);
            if (xobject is not null && xobject.Elements.GetName("/Subtype") == "/Image")
                return true;
        }

        return false;
    }
}
