namespace PdfKit.Core.Tests;

public class PdfPasswordToolTests : TempTestBase
{
    [Fact]
    public void Protect_MakesAPasswordProtectedCopyAndKeepsTheInput()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 3);
        var before = File.ReadAllBytes(source);
        var output = P("out-protected.pdf");

        var result = PdfPasswordTool.Protect(source, output, "secret");

        Assert.Equal(output, result.OutputPath);
        Assert.Equal(3, result.PageCount);

        // The input is not changed and is still open without a password.
        Assert.Equal(before, File.ReadAllBytes(source));
        Assert.False(PdfInspector.IsEncrypted(source));

        // The output needs the password.
        Assert.True(PdfInspector.IsEncrypted(output));
        Assert.Contains("/Encrypt", System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(output)));
        Assert.Throws<PdfPasswordRequiredException>(() => PdfInspector.Inspect(output));
        Assert.Throws<PdfIncorrectPasswordException>(() => PdfInspector.Inspect(output, "wrong"));

        var info = PdfInspector.Inspect(output, "secret");
        Assert.Equal(3, info.PageCount);
        Assert.True(info.IsEncrypted);
        Assert.Equal(new[] { 200.0, 210.0, 220.0 }, TestPdf.ReadWidths(output, "secret"));
    }

    [Fact]
    public void Protect_WithSeparateOwnerPassword_OpensWithEitherPassword()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 2);
        var output = P("out-protected.pdf");

        PdfPasswordTool.Protect(source, output, newPassword: "user-pass", ownerPassword: "owner-pass");

        Assert.Equal(2, PdfInspector.Inspect(output, "user-pass").PageCount);
        Assert.Equal(2, PdfInspector.Inspect(output, "owner-pass").PageCount);
        Assert.Throws<PdfIncorrectPasswordException>(() => PdfInspector.Inspect(output, "other-pass"));
        Assert.Equal(new[] { 200.0, 210.0 }, TestPdf.ReadWidths(output, "user-pass"));
        Assert.Equal(new[] { 200.0, 210.0 }, TestPdf.ReadWidths(output, "owner-pass"));
    }

    [Fact]
    public void Protect_EmptyPassword_IsRefused()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 2);

        var error = Assert.Throws<PdfKitException>(() => PdfPasswordTool.Protect(source, P("out.pdf"), string.Empty));

        Assert.Contains("password", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(File.Exists(P("out.pdf")));
    }

    [Fact]
    public void Protect_AlreadyLockedInput_NeedsItsCurrentPassword()
    {
        var locked = TestPdf.CreateLocked(P("locked.pdf"), "old-pass", 2);

        Assert.Throws<PdfPasswordRequiredException>(() =>
            PdfPasswordTool.Protect(locked, P("out1.pdf"), "new-pass"));
        Assert.Throws<PdfIncorrectPasswordException>(() =>
            PdfPasswordTool.Protect(locked, P("out2.pdf"), "new-pass", currentPassword: "bad-pass"));
        Assert.False(File.Exists(P("out1.pdf")));
        Assert.False(File.Exists(P("out2.pdf")));

        var output = P("out3-protected.pdf");
        PdfPasswordTool.Protect(locked, output, "new-pass", currentPassword: "old-pass");

        Assert.Equal(2, PdfInspector.Inspect(output, "new-pass").PageCount);
        Assert.Throws<PdfIncorrectPasswordException>(() => PdfInspector.Inspect(output, "old-pass"));
        Assert.Equal(new[] { 200.0, 210.0 }, TestPdf.ReadWidths(output, "new-pass"));
        Assert.Equal(2, PdfInspector.Inspect(locked, "old-pass").PageCount);
    }

    [Fact]
    public void Protect_OutputSameAsInput_IsRefused()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 2);

        Assert.Throws<PdfKitException>(() => PdfPasswordTool.Protect(source, source, "secret"));
        Assert.False(PdfInspector.IsEncrypted(source));
    }

    [Fact]
    public void Unprotect_RemovesThePassword()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 3);
        var locked = P("locked.pdf");
        PdfPasswordTool.Protect(source, locked, "secret");
        var lockedBefore = File.ReadAllBytes(locked);
        var output = P("out-unlocked.pdf");

        var result = PdfPasswordTool.Unprotect(locked, output, "secret");

        Assert.Equal(3, result.PageCount);
        Assert.Equal(lockedBefore, File.ReadAllBytes(locked));
        Assert.False(PdfInspector.IsEncrypted(output));
        Assert.DoesNotContain("/Encrypt", System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(output)));
        Assert.Equal(3, PdfInspector.Inspect(output).PageCount);
        Assert.Equal(new[] { 200.0, 210.0, 220.0 }, TestPdf.ReadWidths(output));
    }

    [Fact]
    public void Unprotect_OwnerPasswordAlsoWorks()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 2);
        var locked = P("locked.pdf");
        PdfPasswordTool.Protect(source, locked, newPassword: "user-pass", ownerPassword: "owner-pass");
        var output = P("out-unlocked.pdf");

        PdfPasswordTool.Unprotect(locked, output, "owner-pass");

        Assert.False(PdfInspector.IsEncrypted(output));
        Assert.Equal(new[] { 200.0, 210.0 }, TestPdf.ReadWidths(output));
    }

    [Fact]
    public void Unprotect_WrongOrMissingPassword_ThrowsAndLeavesNoOutput()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 2);
        var locked = P("locked.pdf");
        PdfPasswordTool.Protect(source, locked, "secret");

        Assert.Throws<PdfPasswordRequiredException>(() => PdfPasswordTool.Unprotect(locked, P("out1.pdf"), string.Empty));
        Assert.Throws<PdfIncorrectPasswordException>(() => PdfPasswordTool.Unprotect(locked, P("out2.pdf"), "wrong"));

        Assert.False(File.Exists(P("out1.pdf")));
        Assert.False(File.Exists(P("out2.pdf")));
    }

    [Fact]
    public void Unprotect_UnencryptedInput_MakesAPlainCopy()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 2);
        var output = P("out-unlocked.pdf");

        PdfPasswordTool.Unprotect(source, output, string.Empty);

        Assert.False(PdfInspector.IsEncrypted(output));
        Assert.Equal(new[] { 200.0, 210.0 }, TestPdf.ReadWidths(output));
    }

    [Fact]
    public void Protect_ThenUnprotect_KeepsAllPages()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 5, firstWidth: 300);
        var locked = P("locked.pdf");
        var unlocked = P("unlocked.pdf");

        PdfPasswordTool.Protect(source, locked, "a good password");
        PdfPasswordTool.Unprotect(locked, unlocked, "a good password");

        Assert.Equal(new[] { 300.0, 310.0, 320.0, 330.0, 340.0 }, TestPdf.ReadWidths(unlocked));
        Assert.False(PdfInspector.IsEncrypted(unlocked));
    }

    [Fact]
    public void Protect_ReportsProgressAndCanBeCancelled()
    {
        var source = TestPdf.CreatePages(P("source.pdf"), 4);
        var progress = new ActionProgress(_ => { });
        var output = P("out-protected.pdf");

        PdfPasswordTool.Protect(source, output, "secret", progress: progress);

        Assert.Equal(0, progress.Reports[0].Completed);
        Assert.Equal(4, progress.Reports[0].Total);
        Assert.Equal((4, 4), (progress.Reports[^1].Completed, progress.Reports[^1].Total));

        var cancelledOutput = P("out-cancelled.pdf");
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            PdfPasswordTool.Protect(source, cancelledOutput, "secret", cancellationToken: cts.Token));

        Assert.False(File.Exists(cancelledOutput));
    }
}
