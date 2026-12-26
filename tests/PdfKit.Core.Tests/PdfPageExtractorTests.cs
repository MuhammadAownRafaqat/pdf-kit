namespace PdfKit.Core.Tests;

public class PdfPageExtractorTests : TempTestBase
{
    [Fact]
    public void ExtractPages_KeepsTheWrittenOrder()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 4); // widths 200, 210, 220, 230
        var output = P("out-extracted.pdf");

        var result = PdfPageExtractor.ExtractPages(source, output, new[] { 3, 1 });

        Assert.Equal(2, result.PageCount);
        Assert.Equal(new[] { 220.0, 200.0 }, TestPdf.ReadWidths(output));
        Assert.Equal(new[] { 320.0, 300.0 }, TestPdf.ReadHeights(output));
    }

    [Fact]
    public void ExtractPages_WorksFromTypedRanges()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 5);
        var output = P("out-extracted.pdf");
        var pages = PageRangeParser.Parse("2-3, 5", 5);

        var result = PdfPageExtractor.ExtractPages(source, output, pages);

        Assert.Equal(3, result.PageCount);
        Assert.Equal(new[] { 210.0, 220.0, 240.0 }, TestPdf.ReadWidths(output));
    }

    [Fact]
    public void ExtractPages_AllowsTheSamePageTwice()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 4);
        var output = P("out-extracted.pdf");

        PdfPageExtractor.ExtractPages(source, output, new[] { 2, 2 });

        Assert.Equal(new[] { 210.0, 210.0 }, TestPdf.ReadWidths(output));
    }

    [Fact]
    public void ExtractPages_DoesNotChangeTheInput()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 4);
        var before = File.ReadAllBytes(source);

        PdfPageExtractor.ExtractPages(source, P("out-extracted.pdf"), new[] { 1, 3 });

        Assert.Equal(before, File.ReadAllBytes(source));
    }

    [Theory]
    [InlineData(new[] { 5 })]
    [InlineData(new[] { 1, 0 })]
    [InlineData(new[] { -1 })]
    public void ExtractPages_PageOutOfRange_ThrowsAndLeavesNoOutput(int[] pages)
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 4);
        var output = P("out-extracted.pdf");

        var error = Assert.Throws<InvalidPageSelectionException>(() =>
            PdfPageExtractor.ExtractPages(source, output, pages));

        Assert.False(string.IsNullOrWhiteSpace(error.Message));
        Assert.False(File.Exists(output));
    }

    [Fact]
    public void ExtractPages_EmptyList_Throws()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 2);

        Assert.Throws<InvalidPageSelectionException>(() =>
            PdfPageExtractor.ExtractPages(source, P("out.pdf"), Array.Empty<int>()));
    }

    [Fact]
    public void ExtractPages_LockedPdf_NeedsThePassword()
    {
        var locked = TestPdf.CreateLocked(P("locked.pdf"), "secret", pageCount: 4);

        Assert.Throws<PdfPasswordRequiredException>(() =>
            PdfPageExtractor.ExtractPages(locked, P("out1.pdf"), new[] { 1 }));
        Assert.Throws<PdfIncorrectPasswordException>(() =>
            PdfPageExtractor.ExtractPages(locked, P("out2.pdf"), new[] { 1 }, "wrong"));

        var output = P("out3-extracted.pdf");
        var result = PdfPageExtractor.ExtractPages(locked, output, new[] { 4, 2 }, "secret");

        Assert.Equal(2, result.PageCount);
        Assert.Equal(new[] { 230.0, 210.0 }, TestPdf.ReadWidths(output));
        Assert.False(PdfInspector.IsEncrypted(output));
        Assert.False(File.Exists(P("out1.pdf")));
        Assert.False(File.Exists(P("out2.pdf")));
    }

    [Fact]
    public void ExtractPages_OutputSameAsInput_IsRefused()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 2);

        Assert.Throws<PdfKitException>(() => PdfPageExtractor.ExtractPages(source, source, new[] { 1 }));
    }

    [Fact]
    public void ExtractPages_ReportsProgressPerPage()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 4);
        var progress = new ActionProgress(_ => { });

        PdfPageExtractor.ExtractPages(source, P("out-extracted.pdf"), new[] { 1, 2, 3 }, progress: progress);

        Assert.Equal(0, progress.Reports[0].Completed);
        Assert.Equal(3, progress.Reports[0].Total);
        Assert.Equal((3, 3), (progress.Reports[^1].Completed, progress.Reports[^1].Total));
    }

    [Fact]
    public void ExtractPages_Cancelled_ThrowsAndLeavesNoOutput()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 4);
        var output = P("out-extracted.pdf");
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            PdfPageExtractor.ExtractPages(source, output, new[] { 1, 2 }, cancellationToken: cts.Token));

        Assert.False(File.Exists(output));
    }
}
