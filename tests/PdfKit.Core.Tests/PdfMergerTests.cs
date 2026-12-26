namespace PdfKit.Core.Tests;

public class PdfMergerTests : TempTestBase
{
    [Fact]
    public void Merge_JoinsPdfsInGivenOrder()
    {
        var a = TestPdf.CreatePages(P("a.pdf"), 2, firstWidth: 200);
        var b = TestPdf.CreatePages(P("b.pdf"), 1, firstWidth: 300);
        var c = TestPdf.CreatePages(P("c.pdf"), 3, firstWidth: 400);
        var output = P("out-merged.pdf");

        var result = PdfMerger.Merge(
            new[] { new MergeInput(a), new MergeInput(b), new MergeInput(c) },
            output);

        Assert.Equal(output, result.OutputPath);
        Assert.Equal(6, result.PageCount);
        Assert.Equal(new[] { 200.0, 210.0, 300.0, 400.0, 410.0, 420.0 }, TestPdf.ReadWidths(output));
        Assert.Equal(new[] { 300.0, 310.0, 400.0, 500.0, 510.0, 520.0 }, TestPdf.ReadHeights(output));
    }

    [Fact]
    public void Merge_RespectsTheListOrder()
    {
        var a = TestPdf.CreatePages(P("a.pdf"), 2, firstWidth: 200);
        var c = TestPdf.CreatePages(P("c.pdf"), 3, firstWidth: 400);
        var output = P("out-merged.pdf");

        PdfMerger.Merge(new[] { new MergeInput(c), new MergeInput(a) }, output);

        Assert.Equal(new[] { 400.0, 410.0, 420.0, 200.0, 210.0 }, TestPdf.ReadWidths(output));
    }

    [Fact]
    public void Merge_SinglePdf_MakesACopy()
    {
        var a = TestPdf.CreatePages(P("a.pdf"), 2);
        var output = P("out-merged.pdf");

        var result = PdfMerger.Merge(new[] { new MergeInput(a) }, output);

        Assert.Equal(2, result.PageCount);
        Assert.Equal(new[] { 200.0, 210.0 }, TestPdf.ReadWidths(output));
    }

    [Fact]
    public void Merge_DoesNotChangeTheInputs()
    {
        var a = TestPdf.CreatePages(P("a.pdf"), 2, 200);
        var b = TestPdf.CreatePages(P("b.pdf"), 2, 300);
        var beforeA = File.ReadAllBytes(a);
        var beforeB = File.ReadAllBytes(b);

        PdfMerger.Merge(new[] { new MergeInput(a), new MergeInput(b) }, P("out-merged.pdf"));

        Assert.Equal(beforeA, File.ReadAllBytes(a));
        Assert.Equal(beforeB, File.ReadAllBytes(b));
    }

    [Fact]
    public void Merge_WithNoInputs_Throws()
    {
        Assert.Throws<ArgumentException>(() => PdfMerger.Merge(Array.Empty<MergeInput>(), P("out.pdf")));
    }

    [Fact]
    public void Merge_MissingInput_ThrowsClearErrorAndWritesNoOutput()
    {
        var output = P("out-merged.pdf");
        var missing = P("missing.pdf");

        var error = Assert.Throws<PdfKitException>(() => PdfMerger.Merge(new[] { new MergeInput(missing) }, output));

        Assert.Contains("missing.pdf", error.Message);
        Assert.False(File.Exists(output));
    }

    [Fact]
    public void Merge_OutputSameAsInput_IsRefused()
    {
        var a = TestPdf.CreatePages(P("a.pdf"), 2);
        var before = File.ReadAllBytes(a);

        var error = Assert.Throws<PdfKitException>(() => PdfMerger.Merge(new[] { new MergeInput(a) }, a));

        Assert.Contains("never overwrites", error.Message);
        Assert.Equal(before, File.ReadAllBytes(a));
    }

    [Fact]
    public void Merge_ExistingOutput_IsRefusedAndKept()
    {
        var a = TestPdf.CreatePages(P("a.pdf"), 1);
        var output = P("out-merged.pdf");
        File.WriteAllText(output, "keep me");

        Assert.Throws<PdfKitException>(() => PdfMerger.Merge(new[] { new MergeInput(a) }, output));

        Assert.Equal("keep me", File.ReadAllText(output));
    }

    [Fact]
    public void Merge_LockedPdf_NeedsThePassword()
    {
        var a = TestPdf.CreatePages(P("a.pdf"), 1, 200);
        var locked = TestPdf.CreateLocked(P("locked.pdf"), "secret", 2);

        var required = Assert.Throws<PdfPasswordRequiredException>(() =>
            PdfMerger.Merge(new[] { new MergeInput(a), new MergeInput(locked) }, P("out1.pdf")));
        Assert.Contains("locked.pdf", required.Message);
        Assert.False(File.Exists(P("out1.pdf")));

        var wrong = Assert.Throws<PdfIncorrectPasswordException>(() =>
            PdfMerger.Merge(new[] { new MergeInput(a), new MergeInput(locked, "nope") }, P("out2.pdf")));
        Assert.Contains("locked.pdf", wrong.Message);
        Assert.False(File.Exists(P("out2.pdf")));

        var output = P("out3-merged.pdf");
        var result = PdfMerger.Merge(
            new[] { new MergeInput(a), new MergeInput(locked, "secret") },
            output);

        Assert.Equal(3, result.PageCount);
        Assert.Equal(new[] { 200.0, 200.0, 210.0 }, TestPdf.ReadWidths(output));

        // The merged file is not locked, even when an input was locked.
        Assert.False(PdfInspector.IsEncrypted(output));
    }

    [Fact]
    public void Merge_CorruptInput_ReportsDamagedFileAndLeavesNoOutput()
    {
        var good = TestPdf.CreatePages(P("good.pdf"), 1);
        var corrupt = P("broken.pdf");
        File.WriteAllText(corrupt, "this is not a pdf");
        var output = P("out-merged.pdf");

        var error = Assert.Throws<PdfFileCorruptException>(() =>
            PdfMerger.Merge(new[] { new MergeInput(good), new MergeInput(corrupt) }, output));

        Assert.Contains("broken.pdf", error.Message);
        Assert.False(File.Exists(output));
    }

    [Fact]
    public void Merge_ReportsProgressForEveryInput()
    {
        var a = TestPdf.CreatePages(P("a.pdf"), 1);
        var b = TestPdf.CreatePages(P("b.pdf"), 1, 300);
        var c = TestPdf.CreatePages(P("c.pdf"), 1, 400);
        var progress = new ActionProgress(_ => { });

        PdfMerger.Merge(
            new[] { new MergeInput(a), new MergeInput(b), new MergeInput(c) },
            P("out-merged.pdf"),
            progress);

        Assert.NotEmpty(progress.Reports);
        Assert.Equal(0, progress.Reports[0].Completed);
        Assert.Equal(3, progress.Reports[0].Total);
        Assert.Equal((3, 3), (progress.Reports[^1].Completed, progress.Reports[^1].Total));
        Assert.All(progress.Reports, report => Assert.InRange(report.Percentage, 0, 100));
        Assert.Contains(progress.Reports, report => report.Message.Contains("b.pdf"));
    }

    [Fact]
    public void Merge_CancelledBeforeStart_ThrowsAndLeavesNoOutput()
    {
        var a = TestPdf.CreatePages(P("a.pdf"), 2);
        var output = P("out-merged.pdf");
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            PdfMerger.Merge(new[] { new MergeInput(a) }, output, cancellationToken: cts.Token));

        Assert.False(File.Exists(output));
    }

    [Fact]
    public void Merge_CancelledInTheMiddle_ThrowsAndRemovesPartialOutput()
    {
        var a = TestPdf.CreatePages(P("a.pdf"), 1);
        var b = TestPdf.CreatePages(P("b.pdf"), 1, 300);
        var c = TestPdf.CreatePages(P("c.pdf"), 1, 400);
        var output = P("out-merged.pdf");
        using var cts = new CancellationTokenSource();

        var progress = new ActionProgress(report =>
        {
            if (report.Completed == 1)
                cts.Cancel();
        });

        Assert.Throws<OperationCanceledException>(() =>
            PdfMerger.Merge(
                new[] { new MergeInput(a), new MergeInput(b), new MergeInput(c) },
                output,
                progress,
                cts.Token));

        Assert.False(File.Exists(output));
    }
}
