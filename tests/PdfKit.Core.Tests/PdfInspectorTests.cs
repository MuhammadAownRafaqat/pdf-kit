namespace PdfKit.Core.Tests;

public class PdfInspectorTests : TempTestBase
{
    [Fact]
    public void Inspect_PlainPdf_ReturnsFacts()
    {
        var path = TestPdf.CreatePages(P("plain.pdf"), 4);

        var info = PdfInspector.Inspect(path);

        Assert.Equal(4, info.PageCount);
        Assert.False(info.IsEncrypted);
        Assert.Equal("plain.pdf", info.FileName);
        Assert.Equal(Path.GetFullPath(path), info.FilePath);
        Assert.Equal(new FileInfo(path).Length, info.FileSizeBytes);
    }

    [Fact]
    public void Inspect_LockedPdf_ReportsEncryptionAndNeedsPassword()
    {
        var locked = TestPdf.CreateLocked(P("locked.pdf"), "secret", pageCount: 4);

        Assert.True(PdfInspector.IsEncrypted(locked));
        Assert.Throws<PdfPasswordRequiredException>(() => PdfInspector.Inspect(locked));
        Assert.Throws<PdfIncorrectPasswordException>(() => PdfInspector.Inspect(locked, "wrong"));

        var info = PdfInspector.Inspect(locked, "secret");
        Assert.Equal(4, info.PageCount);
        Assert.True(info.IsEncrypted);
    }

    [Fact]
    public void IsEncrypted_PlainPdf_IsFalse()
    {
        var path = TestPdf.CreatePages(P("plain.pdf"), 2);

        Assert.False(PdfInspector.IsEncrypted(path));
    }

    [Fact]
    public void Inspect_MissingFile_IsNotReportedAsCorrupt()
    {
        var error = Assert.Throws<PdfKitException>(() => PdfInspector.Inspect(P("missing.pdf")));

        Assert.IsNotType<PdfFileCorruptException>(error);
        Assert.Contains("missing.pdf", error.Message);
    }

    [Fact]
    public void Inspect_NotAPdf_ThrowsCorruptWithFileName()
    {
        var path = P("notes.pdf");
        File.WriteAllText(path, "just some text");

        var error = Assert.Throws<PdfFileCorruptException>(() => PdfInspector.Inspect(path));

        Assert.Contains("notes.pdf", error.Message);
        Assert.Contains("damaged", error.Message);
    }

    [Fact]
    public void Inspect_EmptyFile_ThrowsCorrupt()
    {
        var path = P("empty.pdf");
        File.WriteAllBytes(path, Array.Empty<byte>());

        Assert.Throws<PdfFileCorruptException>(() => PdfInspector.Inspect(path));
    }

    [Fact]
    public void Inspect_PdfHeaderWithGarbage_ThrowsCorruptOrPdfKitError()
    {
        // Has a valid header, so the reader tries to parse it and fails.
        var path = P("garbage.pdf");
        File.WriteAllText(path, "%PDF-1.4\n1 0 obj\n<< /Type /Catalog >>\nthis is not a valid file");

        var error = Assert.ThrowsAny<PdfKitException>(() => PdfInspector.Inspect(path));

        Assert.Contains("garbage.pdf", error.Message);
    }

    [Fact]
    public void IsEncrypted_CorruptFile_ThrowsCorrupt()
    {
        var path = P("broken.pdf");
        File.WriteAllText(path, "nope");

        Assert.Throws<PdfFileCorruptException>(() => PdfInspector.IsEncrypted(path));
    }
}
