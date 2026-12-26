namespace PdfKit.Core.Tests;

public class PdfPageOrganizerTests : TempTestBase
{
    [Fact]
    public void Apply_ReordersAndRemovesPages()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 4); // 200, 210, 220, 230
        var output = P("out-organized.pdf");

        var result = PdfPageOrganizer.Apply(
            source,
            output,
            new[] { new PageArrangement(2), new PageArrangement(0) });

        Assert.Equal(2, result.PageCount);
        Assert.Equal(new[] { 220.0, 200.0 }, TestPdf.ReadWidths(output));
    }

    [Fact]
    public void Apply_RotatesPages()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 4);
        var output = P("out-organized.pdf");

        PdfPageOrganizer.Apply(
            source,
            output,
            new[]
            {
                new PageArrangement(0, 90),
                new PageArrangement(1, 180),
                new PageArrangement(2, 270),
                new PageArrangement(3, 0)
            });

        Assert.Equal(new[] { 90, 180, 270, 0 }, TestPdf.ReadRotations(output));
        Assert.Equal(new[] { 200.0, 210.0, 220.0, 230.0 }, TestPdf.ReadWidths(output));
    }

    [Fact]
    public void Apply_RotationAddsToTheRotationThePageAlreadyHas()
    {
        // Source pages: page 0 is rotated 270, page 1 is rotated 90, page 2 is not rotated.
        var source = TestPdf.CreateWithRotations(P("source.pdf"), 270, 90, 0);
        var output = P("out-organized.pdf");

        PdfPageOrganizer.Apply(
            source,
            output,
            new[]
            {
                new PageArrangement(0, 90),   // 270 + 90 = 360 -> 0
                new PageArrangement(1, 180),  // 90 + 180 = 270
                new PageArrangement(2, -90)   // -90 -> 270
            });

        Assert.Equal(new[] { 0, 270, 270 }, TestPdf.ReadRotations(output));
    }

    [Fact]
    public void Apply_CanRepeatAPageWithDifferentRotation()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 2);
        var output = P("out-organized.pdf");

        PdfPageOrganizer.Apply(
            source,
            output,
            new[] { new PageArrangement(1), new PageArrangement(1, 90) });

        Assert.Equal(new[] { 210.0, 210.0 }, TestPdf.ReadWidths(output));
        Assert.Equal(new[] { 0, 90 }, TestPdf.ReadRotations(output));
    }

    [Fact]
    public void Apply_DoesNotChangeTheInput()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 3);
        var before = File.ReadAllBytes(source);

        PdfPageOrganizer.Apply(source, P("out-organized.pdf"), new[] { new PageArrangement(2), new PageArrangement(0, 90) });

        Assert.Equal(before, File.ReadAllBytes(source));
    }

    [Fact]
    public void Apply_EmptyArrangement_Throws()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 2);

        Assert.Throws<InvalidPageSelectionException>(() =>
            PdfPageOrganizer.Apply(source, P("out.pdf"), Array.Empty<PageArrangement>()));
    }

    [Fact]
    public void Apply_SourcePageOutOfRange_ThrowsAndLeavesNoOutput()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 2);
        var output = P("out-organized.pdf");

        Assert.Throws<InvalidPageSelectionException>(() =>
            PdfPageOrganizer.Apply(source, output, new[] { new PageArrangement(0), new PageArrangement(2) }));

        Assert.False(File.Exists(output));
    }

    [Fact]
    public void Apply_RotationNotMultipleOf90_Throws()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 2);

        Assert.Throws<ArgumentException>(() =>
            PdfPageOrganizer.Apply(source, P("out.pdf"), new[] { new PageArrangement(0, 45) }));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(90, 90)]
    [InlineData(450, 90)]
    [InlineData(360, 0)]
    [InlineData(-90, 270)]
    [InlineData(-450, 270)]
    [InlineData(720, 0)]
    public void NormalizeRotation_ReturnsValueInRange(int input, int expected)
    {
        Assert.Equal(expected, PdfPageOrganizer.NormalizeRotation(input));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(89)]
    [InlineData(-45)]
    public void NormalizeRotation_InvalidValue_Throws(int input)
    {
        Assert.Throws<ArgumentException>(() => PdfPageOrganizer.NormalizeRotation(input));
    }

    [Fact]
    public void Apply_LockedPdf_NeedsThePassword()
    {
        var locked = TestPdf.CreateLocked(P("locked.pdf"), "secret", pageCount: 3);

        Assert.Throws<PdfPasswordRequiredException>(() =>
            PdfPageOrganizer.Apply(locked, P("out1.pdf"), new[] { new PageArrangement(0) }));
        Assert.Throws<PdfIncorrectPasswordException>(() =>
            PdfPageOrganizer.Apply(locked, P("out2.pdf"), new[] { new PageArrangement(0) }, "wrong"));

        var output = P("out3-organized.pdf");
        var result = PdfPageOrganizer.Apply(
            locked,
            output,
            new[] { new PageArrangement(2, 90), new PageArrangement(0) },
            "secret");

        Assert.Equal(2, result.PageCount);
        Assert.Equal(new[] { 220.0, 200.0 }, TestPdf.ReadWidths(output));
        Assert.Equal(new[] { 90, 0 }, TestPdf.ReadRotations(output));
        Assert.False(PdfInspector.IsEncrypted(output));
    }

    [Fact]
    public void Apply_ReportsProgressPerPage()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 4);
        var progress = new ActionProgress(_ => { });

        PdfPageOrganizer.Apply(
            source,
            P("out-organized.pdf"),
            new[] { new PageArrangement(3), new PageArrangement(1, 90) },
            progress: progress);

        Assert.Equal(0, progress.Reports[0].Completed);
        Assert.Equal(2, progress.Reports[0].Total);
        Assert.Equal((2, 2), (progress.Reports[^1].Completed, progress.Reports[^1].Total));
    }

    [Fact]
    public void Apply_CancelledInTheMiddle_ThrowsAndRemovesPartialOutput()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 4);
        var output = P("out-organized.pdf");
        using var cts = new CancellationTokenSource();
        var progress = new ActionProgress(report =>
        {
            if (report.Completed == 1)
                cts.Cancel();
        });

        Assert.Throws<OperationCanceledException>(() =>
            PdfPageOrganizer.Apply(
                source,
                output,
                new[] { new PageArrangement(0), new PageArrangement(1), new PageArrangement(2) },
                progress: progress,
                cancellationToken: cts.Token));

        Assert.False(File.Exists(output));
    }
}
