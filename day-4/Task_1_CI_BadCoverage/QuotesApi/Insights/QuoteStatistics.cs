using System.Globalization;
using QuotesApi.Models;

namespace QuotesApi.Insights;

// DELIBERATELY UNTESTED (day-4 CI check demo): this whole folder ships with zero tests,
// so the coverage gate in CI must fail. Do not merge.

public sealed record AuthorStat(string Author, int QuoteCount, double AverageWords, DateTime FirstQuote, DateTime LastQuote);

public sealed record QuoteStatsSummary(
    int TotalQuotes,
    int DeletedQuotes,
    int DistinctAuthors,
    double AverageWordsPerQuote,
    int LongestQuoteWords,
    int ShortestQuoteWords,
    string? MostQuotedAuthor,
    IReadOnlyList<AuthorStat> TopAuthors,
    IReadOnlyDictionary<string, int> QuotesPerMonth,
    IReadOnlyDictionary<string, int> LengthBuckets);

/// <summary>Numbers about the quote collection: per author, per month, by length.</summary>
public static class QuoteStatistics
{
    private static readonly char[] WordSeparators = [' ', '\t', '\n', '\r', ',', '.', ';', ':', '!', '?', '"', '(', ')'];

    public static int CountWords(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return 0;
        }

        return text.Split(WordSeparators, StringSplitOptions.RemoveEmptyEntries).Length;
    }

    public static QuoteStatsSummary Summarize(IEnumerable<Quote> quotes, int topAuthors = 5)
    {
        ArgumentNullException.ThrowIfNull(quotes);
        if (topAuthors < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(topAuthors), "Ask for at least one author.");
        }

        var all = quotes.ToList();
        var live = all.Where(q => !q.IsDeleted).ToList();
        var deleted = all.Count - live.Count;

        if (live.Count == 0)
        {
            return new QuoteStatsSummary(0, deleted, 0, 0, 0, 0, null, [],
                new Dictionary<string, int>(), new Dictionary<string, int>());
        }

        var words = live.Select(q => CountWords(q.Text)).ToList();
        var authors = RankAuthors(live).ToList();

        return new QuoteStatsSummary(
            TotalQuotes: live.Count,
            DeletedQuotes: deleted,
            DistinctAuthors: authors.Count,
            AverageWordsPerQuote: Math.Round(words.Average(), 2),
            LongestQuoteWords: words.Max(),
            ShortestQuoteWords: words.Min(),
            MostQuotedAuthor: authors.FirstOrDefault()?.Author,
            TopAuthors: authors.Take(topAuthors).ToList(),
            QuotesPerMonth: PerMonth(live),
            LengthBuckets: Buckets(words));
    }

    public static IEnumerable<AuthorStat> RankAuthors(IEnumerable<Quote> quotes)
    {
        return quotes
            .GroupBy(q => NormalizeAuthor(q.Author), StringComparer.OrdinalIgnoreCase)
            .Select(g => new AuthorStat(
                g.Key,
                g.Count(),
                Math.Round(g.Average(q => CountWords(q.Text)), 2),
                g.Min(q => q.CreatedAt),
                g.Max(q => q.CreatedAt)))
            .OrderByDescending(a => a.QuoteCount)
            .ThenBy(a => a.Author, StringComparer.OrdinalIgnoreCase);
    }

    public static string NormalizeAuthor(string? author)
    {
        if (string.IsNullOrWhiteSpace(author))
        {
            return "Unknown";
        }

        var trimmed = author.Trim();
        if (trimmed.StartsWith("- ", StringComparison.Ordinal) || trimmed.StartsWith("— ", StringComparison.Ordinal))
        {
            trimmed = trimmed[2..].Trim();
        }

        if (trimmed.Equals("anon", StringComparison.OrdinalIgnoreCase)
            || trimmed.Equals("anonymous", StringComparison.OrdinalIgnoreCase)
            || trimmed.Equals("unknown", StringComparison.OrdinalIgnoreCase))
        {
            return "Unknown";
        }

        var culture = CultureInfo.InvariantCulture.TextInfo;
        return trimmed.All(c => !char.IsLetter(c) || char.IsLower(c)) ? culture.ToTitleCase(trimmed) : trimmed;
    }

    public static IReadOnlyDictionary<string, int> PerMonth(IEnumerable<Quote> quotes)
    {
        var result = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var quote in quotes)
        {
            var key = quote.CreatedAt.ToString("yyyy-MM", CultureInfo.InvariantCulture);
            result[key] = result.TryGetValue(key, out var n) ? n + 1 : 1;
        }

        return result;
    }

    public static IReadOnlyDictionary<string, int> Buckets(IEnumerable<int> wordCounts)
    {
        var buckets = new Dictionary<string, int>
        {
            ["tiny (1-5)"] = 0,
            ["short (6-15)"] = 0,
            ["medium (16-40)"] = 0,
            ["long (41-100)"] = 0,
            ["essay (100+)"] = 0,
        };

        foreach (var count in wordCounts)
        {
            var key = count switch
            {
                <= 5 => "tiny (1-5)",
                <= 15 => "short (6-15)",
                <= 40 => "medium (16-40)",
                <= 100 => "long (41-100)",
                _ => "essay (100+)",
            };
            buckets[key]++;
        }

        return buckets;
    }

    public static double Median(IReadOnlyList<int> values)
    {
        if (values.Count == 0)
        {
            return 0;
        }

        var sorted = values.OrderBy(v => v).ToList();
        var middle = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2.0;
    }

    public static IReadOnlyList<(string Word, int Count)> TopWords(IEnumerable<Quote> quotes, int take = 10, int minLength = 4)
    {
        var stopWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "that", "this", "with", "from", "have", "your", "what", "when", "will", "they", "there", "their", "which", "would", "about",
        };

        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var quote in quotes.Where(q => !q.IsDeleted))
        {
            foreach (var raw in quote.Text.Split(WordSeparators, StringSplitOptions.RemoveEmptyEntries))
            {
                var word = raw.Trim('\'', '-').ToLowerInvariant();
                if (word.Length < minLength || stopWords.Contains(word) || word.All(char.IsDigit))
                {
                    continue;
                }

                counts[word] = counts.TryGetValue(word, out var n) ? n + 1 : 1;
            }
        }

        return counts
            .OrderByDescending(kv => kv.Value)
            .ThenBy(kv => kv.Key, StringComparer.Ordinal)
            .Take(take)
            .Select(kv => (kv.Key, kv.Value))
            .ToList();
    }
}
