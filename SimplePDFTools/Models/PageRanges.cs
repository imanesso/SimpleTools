namespace SimpleTools.Models;

/// <summary>Pages <see cref="First"/> to <see cref="Last"/>, both included, counted from 1.</summary>
public sealed record PageRange(int First, int Last)
{
    public int Count => Last - First + 1;

    public IEnumerable<int> Pages => Enumerable.Range(First, Count);

    public override string ToString() => First == Last ? $"{First}" : $"{First}-{Last}";
}

/// <summary>Reads and writes page lists like "1-3, 5, 8-10".</summary>
public static class PageRanges
{
    /// <summary>
    /// Parses text like "1-3, 5, 8-10" for a PDF with <paramref name="pageCount"/> pages.
    /// Ranges are kept in the order typed; "5-3" means 3-5. Returns an error message
    /// instead when the text can't be used.
    /// </summary>
    public static (List<PageRange> Ranges, string? Error) Parse(string? text, int pageCount)
    {
        var ranges = new List<PageRange>();
        foreach (var raw in (text ?? "").Split([',', ';']))
        {
            var part = raw.Trim();
            if (part.Length == 0) continue;

            var bounds = part.Split(['-', '–', '—'], StringSplitOptions.TrimEntries);
            if (bounds.Length > 2 || !bounds.All(b => int.TryParse(b, out _)))
            {
                return ([], $"\"{part}\" is not a page or a range like 3-5.");
            }

            var numbers = bounds.Select(int.Parse).ToList();
            foreach (var page in numbers)
            {
                if (page < 1) return ([], $"There is no page {page}: pages start at 1.");
                if (page > pageCount) return ([], $"There is no page {page}: this PDF has {Pages(pageCount)}.");
            }
            ranges.Add(new PageRange(numbers.Min(), numbers.Max()));
        }
        return (ranges, null);
    }

    /// <summary>Writes pages as short ranges, in page order: { 1, 2, 3, 5 } gives "1-3, 5".</summary>
    public static string Format(IEnumerable<int> pages) => string.Join(", ", ToRanges(pages));

    /// <summary>Groups pages into ranges in page order, dropping duplicates.</summary>
    public static List<PageRange> ToRanges(IEnumerable<int> pages)
    {
        var ranges = new List<PageRange>();
        foreach (var page in pages.Distinct().Order())
        {
            if (ranges.Count > 0 && ranges[^1].Last == page - 1) ranges[^1] = ranges[^1] with { Last = page };
            else ranges.Add(new PageRange(page, page));
        }
        return ranges;
    }

    /// <summary>"1 page" or "12 pages".</summary>
    public static string Pages(int count) => count == 1 ? "1 page" : $"{count} pages";
}
