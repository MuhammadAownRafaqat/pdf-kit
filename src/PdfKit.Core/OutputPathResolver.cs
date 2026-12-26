namespace PdfKit.Core;

/// <summary>
/// Chooses output file names. PDF Kit always writes a new file and never overwrites an input.
/// </summary>
public static class OutputPathResolver
{
    public const string MergeSuffix = "-merged";
    public const string ExtractSuffix = "-extracted";
    public const string OrganizeSuffix = "-organized";
    public const string ProtectSuffix = "-protected";
    public const string UnprotectSuffix = "-unlocked";

    /// <summary>
    /// Builds a free output path next to the source file, or in the chosen folder.
    /// If the name is taken, a number is added: "report-merged (2).pdf".
    /// </summary>
    /// <param name="sourcePath">File that gives the name and the default folder.</param>
    /// <param name="suffix">Text added before the extension, for example "-merged". Can be empty.</param>
    /// <param name="outputDirectory">Chosen folder, or null to use the folder of the source file.</param>
    /// <param name="extension">Output extension with the dot.</param>
    public static string CreateOutputPath(string sourcePath, string suffix, string? outputDirectory = null, string extension = ".pdf")
    {
        if (string.IsNullOrWhiteSpace(sourcePath))
            throw new ArgumentException("A source file path is required.", nameof(sourcePath));

        suffix ??= string.Empty;
        extension ??= ".pdf";
        if (extension.Length > 0 && extension[0] != '.')
            extension = "." + extension;

        var fullSource = Path.GetFullPath(sourcePath);
        var sourceDirectory = Path.GetDirectoryName(fullSource)
            ?? throw new ArgumentException("The source file must have a folder.", nameof(sourcePath));
        var stem = Path.GetFileNameWithoutExtension(fullSource);
        if (string.IsNullOrEmpty(stem))
            stem = "document";

        var directory = string.IsNullOrWhiteSpace(outputDirectory) ? sourceDirectory : Path.GetFullPath(outputDirectory);
        Directory.CreateDirectory(directory);

        for (var number = 1; ; number++)
        {
            var suffixPart = number == 1 ? suffix : $"{suffix} ({number})";
            var candidate = Path.Combine(directory, stem + suffixPart + extension);
            if (!PathsEqual(candidate, fullSource) && !File.Exists(candidate) && !Directory.Exists(candidate))
                return candidate;
        }
    }

    /// <summary>
    /// Checks that an explicit output path is free and is not one of the inputs. Creates the folder if needed.
    /// </summary>
    /// <returns>The full output path.</returns>
    public static string EnsureOutputAvailable(string outputPath, IEnumerable<string> inputPaths)
    {
        if (string.IsNullOrWhiteSpace(outputPath))
            throw new ArgumentException("An output file path is required.", nameof(outputPath));

        var fullOutput = Path.GetFullPath(outputPath);

        foreach (var inputPath in inputPaths)
        {
            if (!string.IsNullOrWhiteSpace(inputPath) && PathsEqual(fullOutput, inputPath))
                throw new PdfKitException("PDF Kit never overwrites the input file. Choose a different output name.");
        }

        if (Directory.Exists(fullOutput))
            throw new PdfKitException($"\"{Path.GetFileName(fullOutput)}\" is a folder. Choose a file name for the output.");

        if (File.Exists(fullOutput))
            throw new PdfKitException($"The file \"{Path.GetFileName(fullOutput)}\" already exists. Choose a different output name.");

        var directory = Path.GetDirectoryName(fullOutput);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        return fullOutput;
    }

    internal static bool PathsEqual(string first, string second)
    {
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        return string.Equals(Path.GetFullPath(first), Path.GetFullPath(second), comparison);
    }
}
