namespace PdfKit.Core.Tests;

public class ImagesToPdfConverterTests : TempTestBase
{
    // landscape.png = 240 x 120, portrait.png = 120 x 240, square.png = 100 x 100, photo.jpg = 16 x 8
    private string LandscapePng() => TestImages.CreatePng(P("landscape.png"), 240, 120);

    private string PortraitPng() => TestImages.CreatePng(P("portrait.png"), 120, 240);

    private string SquarePng() => TestImages.CreatePng(P("square.png"), 100, 100);

    private string LandscapeJpg() => TestImages.CreateJpeg(P("photo.jpg"));

    [Fact]
    public void Convert_MakesOnePagePerImageInOrder()
    {
        var output = P("out.pdf");
        var images = new[] { LandscapePng(), PortraitPng(), LandscapeJpg() };

        var result = ImagesToPdfConverter.Convert(images, output, new ImageToPdfOptions { PageSize = ImagePageSize.A4, FitMode = ImageFitMode.Fit });

        Assert.Equal(output, result.OutputPath);
        Assert.Equal(3, result.PageCount);

        var widths = TestPdf.ReadWidths(output);
        var heights = TestPdf.ReadHeights(output);

        // Landscape images get a landscape A4 page, portrait images a portrait A4 page.
        Assert.Equal(ImageLayout.A4LongSide, widths[0], 1);
        Assert.Equal(ImageLayout.A4ShortSide, heights[0], 1);
        Assert.Equal(ImageLayout.A4ShortSide, widths[1], 1);
        Assert.Equal(ImageLayout.A4LongSide, heights[1], 1);
        Assert.Equal(ImageLayout.A4LongSide, widths[2], 1);
        Assert.Equal(ImageLayout.A4ShortSide, heights[2], 1);

        for (var i = 0; i < 3; i++)
            Assert.True(TestPdf.HasImageXObject(output, i), $"Page {i + 1} must contain the image.");
    }

    [Fact]
    public void Convert_LetterSize_PortraitSquareImage()
    {
        var output = P("out.pdf");

        ImagesToPdfConverter.Convert(
            new[] { SquarePng() },
            output,
            new ImageToPdfOptions { PageSize = ImagePageSize.Letter, FitMode = ImageFitMode.Fit });

        Assert.Equal(612.0, TestPdf.ReadWidths(output)[0], 1);
        Assert.Equal(792.0, TestPdf.ReadHeights(output)[0], 1);
        Assert.True(TestPdf.HasImageXObject(output, 0));
    }

    [Theory]
    [InlineData(ImageFitMode.Fit)]
    [InlineData(ImageFitMode.Fill)]
    [InlineData(ImageFitMode.Stretch)]
    public void Convert_AllFitModes_WriteImagesOnEveryPage(ImageFitMode fitMode)
    {
        var output = P($"out-{fitMode}.pdf");
        var images = new[] { LandscapePng(), PortraitPng(), LandscapeJpg() };

        var result = ImagesToPdfConverter.Convert(images, output, new ImageToPdfOptions { FitMode = fitMode });

        Assert.Equal(3, result.PageCount);
        for (var i = 0; i < 3; i++)
            Assert.True(TestPdf.HasImageXObject(output, i));
    }

    [Fact]
    public void Convert_FitAndFillProduceDifferentFiles()
    {
        var image = LandscapePng();
        var fitOutput = P("fit.pdf");
        var fillOutput = P("fill.pdf");
        var stretchOutput = P("stretch.pdf");

        ImagesToPdfConverter.Convert(new[] { image }, fitOutput, new ImageToPdfOptions { FitMode = ImageFitMode.Fit });
        ImagesToPdfConverter.Convert(new[] { image }, fillOutput, new ImageToPdfOptions { FitMode = ImageFitMode.Fill });
        ImagesToPdfConverter.Convert(new[] { image }, stretchOutput, new ImageToPdfOptions { FitMode = ImageFitMode.Stretch });

        var fit = File.ReadAllBytes(fitOutput);
        Assert.False(fit.SequenceEqual(File.ReadAllBytes(fillOutput)));
        Assert.False(fit.SequenceEqual(File.ReadAllBytes(stretchOutput)));
    }

    [Fact]
    public void Convert_DoesNotChangeTheImages()
    {
        var image = LandscapePng();
        var before = File.ReadAllBytes(image);

        ImagesToPdfConverter.Convert(new[] { image }, P("out.pdf"));

        Assert.Equal(before, File.ReadAllBytes(image));
    }

    [Fact]
    public void Convert_WithNoImages_Throws()
    {
        Assert.Throws<ArgumentException>(() => ImagesToPdfConverter.Convert(Array.Empty<string>(), P("out.pdf")));
    }

    [Fact]
    public void Convert_OtherFileTypes_AreRefused()
    {
        var text = P("notes.txt");
        File.WriteAllText(text, "hello");

        var error = Assert.Throws<PdfKitException>(() => ImagesToPdfConverter.Convert(new[] { text }, P("out.pdf")));

        Assert.Contains("notes.txt", error.Message);
        Assert.Contains("JPG or PNG", error.Message);
        Assert.False(File.Exists(P("out.pdf")));
    }

    [Fact]
    public void Convert_DamagedImage_ReportsTheFileNameAndLeavesNoOutput()
    {
        var good = LandscapePng();
        var broken = P("broken.png");
        File.WriteAllText(broken, "this is not a png");
        var output = P("out.pdf");

        var error = Assert.Throws<PdfKitException>(() =>
            ImagesToPdfConverter.Convert(new[] { good, broken }, output));

        Assert.Contains("broken.png", error.Message);
        Assert.False(File.Exists(output));
    }

    [Fact]
    public void Convert_DamagedJpeg_ReportsTheFileName()
    {
        var broken = P("broken.jpg");
        File.WriteAllBytes(broken, new byte[] { 0xFF, 0xD8, 0xFF, 0x00, 0x01, 0x02, 0x03 });

        var error = Assert.Throws<PdfKitException>(() =>
            ImagesToPdfConverter.Convert(new[] { broken }, P("out.pdf")));

        Assert.Contains("broken.jpg", error.Message);
        Assert.False(File.Exists(P("out.pdf")));
    }

    [Fact]
    public void Convert_MissingImage_ReportsTheFileName()
    {
        var missing = P("missing.jpg");

        var error = Assert.Throws<PdfKitException>(() => ImagesToPdfConverter.Convert(new[] { missing }, P("out.pdf")));

        Assert.Contains("missing.jpg", error.Message);
        Assert.False(File.Exists(P("out.pdf")));
    }

    [Fact]
    public void Convert_OutputSameAsImage_IsRefused()
    {
        var image = LandscapePng();
        var before = File.ReadAllBytes(image);

        Assert.Throws<PdfKitException>(() => ImagesToPdfConverter.Convert(new[] { image }, image));

        Assert.Equal(before, File.ReadAllBytes(image));
    }

    [Fact]
    public void Convert_ExistingOutput_IsRefusedAndKept()
    {
        var output = P("out.pdf");
        File.WriteAllText(output, "keep me");

        Assert.Throws<PdfKitException>(() => ImagesToPdfConverter.Convert(new[] { LandscapePng() }, output));

        Assert.Equal("keep me", File.ReadAllText(output));
    }

    [Fact]
    public void Convert_ReportsProgressPerImage()
    {
        var progress = new ActionProgress(_ => { });

        ImagesToPdfConverter.Convert(
            new[] { LandscapePng(), PortraitPng(), LandscapeJpg() },
            P("out.pdf"),
            progress: progress);

        Assert.Equal(0, progress.Reports[0].Completed);
        Assert.Equal(3, progress.Reports[0].Total);
        Assert.Equal((3, 3), (progress.Reports[^1].Completed, progress.Reports[^1].Total));
    }

    [Fact]
    public void Convert_Cancelled_ThrowsAndLeavesNoOutput()
    {
        var output = P("out.pdf");
        using var cts = new CancellationTokenSource();
        var progress = new ActionProgress(report =>
        {
            if (report.Completed == 1)
                cts.Cancel();
        });

        Assert.Throws<OperationCanceledException>(() =>
            ImagesToPdfConverter.Convert(
                new[] { LandscapePng(), PortraitPng(), LandscapeJpg() },
                output,
                progress: progress,
                cancellationToken: cts.Token));

        Assert.False(File.Exists(output));
    }
}
