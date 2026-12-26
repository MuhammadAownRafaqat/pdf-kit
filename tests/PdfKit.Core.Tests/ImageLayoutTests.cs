namespace PdfKit.Core.Tests;

public class ImageLayoutTests
{
    [Fact]
    public void Fit_LandscapeImage_GetsLandscapeA4PageAndKeepsAspectRatio()
    {
        var p = ImageLayout.Compute(ImagePageSize.A4, 240, 120, ImageFitMode.Fit, 24);

        Assert.Equal(ImageLayout.A4LongSide, p.PageWidth, 3);
        Assert.Equal(ImageLayout.A4ShortSide, p.PageHeight, 3);
        Assert.Equal(24, p.ImageX, 3);
        Assert.Equal(99.165, p.ImageY, 3); // centered vertically
        Assert.Equal(ImageLayout.A4LongSide - 48, p.ImageWidth, 3);
        Assert.Equal(p.ImageWidth / 2, p.ImageHeight, 3); // 240 x 120 keeps 2:1
        Assert.Equal(p.PageWidth / 2, p.ImageX + p.ImageWidth / 2, 6);  // centered
        Assert.Equal(p.PageHeight / 2, p.ImageY + p.ImageHeight / 2, 6); // centered
    }

    [Fact]
    public void Fit_PortraitImage_GetsPortraitA4Page()
    {
        var p = ImageLayout.Compute(ImagePageSize.A4, 120, 240, ImageFitMode.Fit, 24);

        Assert.Equal(ImageLayout.A4ShortSide, p.PageWidth, 3);
        Assert.Equal(ImageLayout.A4LongSide, p.PageHeight, 3);
        Assert.Equal(24, p.ImageY, 3);
        Assert.Equal(ImageLayout.A4LongSide - 48, p.ImageHeight, 3);
        Assert.Equal(p.ImageHeight / 2, p.ImageWidth, 3);
    }

    [Fact]
    public void Fit_SquareImageOnLetter_IsLimitedByWidth()
    {
        var p = ImageLayout.Compute(ImagePageSize.Letter, 100, 100, ImageFitMode.Fit, 0);

        Assert.Equal(612, p.PageWidth, 3);
        Assert.Equal(792, p.PageHeight, 3);
        Assert.Equal(612, p.ImageWidth, 3);
        Assert.Equal(612, p.ImageHeight, 3);
        Assert.Equal(0, p.ImageX, 3);
        Assert.Equal(90, p.ImageY, 3);
    }

    [Fact]
    public void Fit_StaysInsideMargins()
    {
        var p = ImageLayout.Compute(ImagePageSize.A4, 1000, 1000, ImageFitMode.Fit, 50);

        Assert.True(p.ImageX >= 50 - 1e-6);
        Assert.True(p.ImageY >= 50 - 1e-6);
        Assert.True(p.ImageX + p.ImageWidth <= p.PageWidth - 50 + 1e-6);
        Assert.True(p.ImageY + p.ImageHeight <= p.PageHeight - 50 + 1e-6);
    }

    [Fact]
    public void Fill_CoversWholePageAndCropsOverflow()
    {
        var p = ImageLayout.Compute(ImagePageSize.A4, 240, 120, ImageFitMode.Fill, 24);

        Assert.Equal(ImageLayout.A4LongSide, p.PageWidth, 3);
        Assert.Equal(ImageLayout.A4ShortSide, p.PageHeight, 3);
        Assert.Equal(p.PageHeight, p.ImageHeight, 3);      // scaled to cover height
        Assert.Equal(p.ImageHeight * 2, p.ImageWidth, 3);  // 2:1 ratio kept
        Assert.Equal(0, p.ImageY, 3);
        Assert.True(p.ImageWidth > p.PageWidth);           // wider than the page, so it is cropped
        Assert.Equal(p.PageWidth / 2, p.ImageX + p.ImageWidth / 2, 6);
    }

    [Fact]
    public void Fill_IgnoresMargins()
    {
        var withMargin = ImageLayout.Compute(ImagePageSize.Letter, 300, 200, ImageFitMode.Fill, 72);
        var noMargin = ImageLayout.Compute(ImagePageSize.Letter, 300, 200, ImageFitMode.Fill, 0);

        Assert.Equal(noMargin, withMargin);
    }

    [Fact]
    public void Stretch_UsesTheContentBoxAndIgnoresAspectRatio()
    {
        var p = ImageLayout.Compute(ImagePageSize.A4, 240, 120, ImageFitMode.Stretch, 24);

        Assert.Equal(ImageLayout.A4LongSide, p.PageWidth, 3);
        Assert.Equal(ImageLayout.A4ShortSide, p.PageHeight, 3);
        Assert.Equal(24, p.ImageX, 3);
        Assert.Equal(24, p.ImageY, 3);
        Assert.Equal(ImageLayout.A4LongSide - 48, p.ImageWidth, 3);
        Assert.Equal(ImageLayout.A4ShortSide - 48, p.ImageHeight, 3);
    }

    [Fact]
    public void HugeMargin_StillLeavesADrawingArea()
    {
        var p = ImageLayout.Compute(ImagePageSize.A4, 100, 100, ImageFitMode.Fit, 100000);

        Assert.True(p.ImageWidth > 0);
        Assert.True(p.ImageHeight > 0);
        Assert.True(p.ImageX >= 0);
        Assert.True(p.ImageY >= 0);
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(100, 0)]
    [InlineData(-5, 100)]
    public void InvalidPixelSize_Throws(int width, int height)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ImageLayout.Compute(ImagePageSize.A4, width, height, ImageFitMode.Fit, 24));
    }

    [Theory]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void InvalidMargin_Throws(double margin)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ImageLayout.Compute(ImagePageSize.A4, 100, 100, ImageFitMode.Fit, margin));
    }
}
