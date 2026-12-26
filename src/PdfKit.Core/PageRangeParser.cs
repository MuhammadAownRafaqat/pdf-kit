using System.Globalization;
using System.Text;

namespace PdfKit.Core;

/// <summary>
/// Reads page ranges that a user types, for example "1-3, 5, 8-".
/// </summary>
public static class PageRangeParser
{
    /// <summary>
    /// Parses a page list or range text into 1-based page numbers, in the order written.
    /// </summary>
    /// <param name="text">Text such as "1-3, 5, 8-". "8-" means page 8 to the last page. "-3" means page 1 to page 3.</param>
    /// <param name="pageCount">Number of pages in the PDF.</param>
    public static IReadOnlyList<int> Parse(string? text, int pageCount)
    {
        if (pageCount < 1)
            throw new ArgumentOutOfRangeException(nameof(pageCount), "The PDF must have at least one page.");

        if (string.IsNullOrWhiteSpace(text))
            throw new InvalidPageSelectionException("Enter at least one page or range, for example 1-3, 5.");

        var pages = new List<int>();
        var normalized = text
            .Replace('\u2013', '-') // en dash
            .Replace('\u2014', '-') // em dash
            .Replace('\u2212', '-'); // minus sign

        foreach (var rawPart in normalized.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var part = rawPart.Trim();
            if (part.Length == 0)
                continue;

            var dash = part.IndexOf('-');
            if (dash < 0)
            {
                pages.Add(ParsePageNumber(part, pageCount));
                continue;
            }

            if (part.IndexOf('-', dash + 1) >= 0)
                throw new InvalidPageSelectionException($"\"{part}\" is not a page range. Use a form like 2-5.");

            var first = part[..dash].Trim();
            var last = part[(dash + 1)..].Trim();
            var start = first.Length == 0 ? 1 : ParsePageNumber(first, pageCount);
            var end = last.Length == 0 ? pageCount : ParsePageNumber(last, pageCount);

            if (start > end)
                throw new InvalidPageSelectionException($"The range \"{part}\" is backwards. Write the smaller page first, for example {end}-{start}.");

            for (var page = start; page <= end; page++)
                pages.Add(page);
        }

        if (pages.Count == 0)
            throw new InvalidPageSelectionException("Enter at least one page or range, for example 1-3, 5.");

        return pages;
    }

    /// <summary>
    /// Makes a short text for a list of 1-based page numbers, for example "1-3, 5".
    /// </summary>
    public static string Format(IEnumerable<int> pages)
    {
        var list = pages.ToList();
        if (list.Count == 0)
            return string.Empty;

        var builder = new StringBuilder();
        var start = list[0];
        var previous = start;

        void Flush()
        {
            if (builder.Length > 0)
                builder.Append(", ");
            builder.Append(start == previous ? start.ToString(CultureInfo.InvariantCulture) : $"{start}-{previous}");
        }

        foreach (var page in list.Skip(1))
        {
            if (page == previous + 1)
            {
                previous = page;
                continue;
            }

            Flush();
            start = previous = page;
        }

        Flush();
        return builder.ToString();
    }

    private static int ParsePageNumber(string text, int pageCount)
    {
        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var page) || page < 1)
            throw new InvalidPageSelectionException($"\"{text}\" is not a page number. Use numbers like 1, 4 or 2-6.");

        if (page > pageCount)
        {
            var pages = pageCount == 1 ? "1 page" : $"{pageCount} pages";
            throw new InvalidPageSelectionException($"Page {page} does not exist. This PDF has {pages}.");
        }

        return page;
    }
}
