namespace PdfKit.Core.Tests;

public class OutputPathResolverTests : TempTestBase
{
    [Fact]
    public void CreateOutputPath_PutsNewFileNextToSource()
    {
        var source = P("report.pdf");
        File.WriteAllText(source, "x");

        var output = OutputPathResolver.CreateOutputPath(source, OutputPathResolver.MergeSuffix);

        Assert.Equal(P("report-merged.pdf"), output);
    }

    [Fact]
    public void CreateOutputPath_AddsNumberWhenNameExists()
    {
        var source = P("report.pdf");
        File.WriteAllText(source, "x");
        File.WriteAllText(P("report-merged.pdf"), "x");

        var second = OutputPathResolver.CreateOutputPath(source, OutputPathResolver.MergeSuffix);
        Assert.Equal(P("report-merged (2).pdf"), second);

        File.WriteAllText(second, "x");
        var third = OutputPathResolver.CreateOutputPath(source, OutputPathResolver.MergeSuffix);
        Assert.Equal(P("report-merged (3).pdf"), third);
    }

    [Fact]
    public void CreateOutputPath_UsesChosenFolderAndCreatesIt()
    {
        var source = P("report.pdf");
        File.WriteAllText(source, "x");
        var folder = P(Path.Combine("out", "nested"));

        var output = OutputPathResolver.CreateOutputPath(source, OutputPathResolver.ExtractSuffix, folder);

        Assert.Equal(Path.Combine(folder, "report-extracted.pdf"), output);
        Assert.True(Directory.Exists(folder));
    }

    [Fact]
    public void CreateOutputPath_KeepsExtraDotsInName()
    {
        var source = P("invoice.2026.march.pdf");
        File.WriteAllText(source, "x");

        var output = OutputPathResolver.CreateOutputPath(source, OutputPathResolver.OrganizeSuffix);

        Assert.Equal(P("invoice.2026.march-organized.pdf"), output);
    }

    [Fact]
    public void CreateOutputPath_ChangesExtensionForImages()
    {
        var source = P("holiday.jpg");
        File.WriteAllText(source, "x");

        var output = OutputPathResolver.CreateOutputPath(source, string.Empty, extension: ".pdf");

        Assert.Equal(P("holiday.pdf"), output);
    }

    [Fact]
    public void CreateOutputPath_NeverReturnsTheInputPath()
    {
        var source = P("notes.pdf");
        File.WriteAllText(source, "x");

        var output = OutputPathResolver.CreateOutputPath(source, string.Empty);

        Assert.NotEqual(source, output);
        Assert.Equal(P("notes (2).pdf"), output);
    }

    [Fact]
    public void EnsureOutputAvailable_RejectsInputPath()
    {
        var input = P("in.pdf");
        File.WriteAllText(input, "x");

        var error = Assert.Throws<PdfKitException>(() => OutputPathResolver.EnsureOutputAvailable(input, new[] { input }));
        Assert.Contains("never overwrites", error.Message);
    }

    [Fact]
    public void EnsureOutputAvailable_RejectsExistingFile()
    {
        var input = P("in.pdf");
        var output = P("out.pdf");
        File.WriteAllText(input, "x");
        File.WriteAllText(output, "keep me");

        Assert.Throws<PdfKitException>(() => OutputPathResolver.EnsureOutputAvailable(output, new[] { input }));
        Assert.Equal("keep me", File.ReadAllText(output));
    }

    [Fact]
    public void EnsureOutputAvailable_RejectsFolderWithFileName()
    {
        var folder = P("out.pdf");
        Directory.CreateDirectory(folder);

        Assert.Throws<PdfKitException>(() => OutputPathResolver.EnsureOutputAvailable(folder, Array.Empty<string>()));
    }

    [Fact]
    public void EnsureOutputAvailable_ReturnsFullPathAndCreatesFolder()
    {
        var output = P(Path.Combine("new", "file.pdf"));

        var result = OutputPathResolver.EnsureOutputAvailable(output, Array.Empty<string>());

        Assert.Equal(output, result);
        Assert.True(Directory.Exists(Path.GetDirectoryName(output)));
    }
}
