using QuotesApi.Models;

namespace QuotesApi.Insights;

// DELIBERATELY UNTESTED (day-4 CI check demo). Do not merge.

public sealed record SearchHit(Quote Quote, double Score, string MatchedOn);

/// <summary>Typo-tolerant search over author and text (Levenshtein distance + substring bonus).</summary>
public static class QuoteSearch
{
    public static IReadOnlyList<SearchHit> Search(IEnumerable<Quote> quotes, string? query, int take = 10, double minScore = 0.3)
    {
        ArgumentNullException.ThrowIfNull(quotes);
        if (string.IsNullOrWhiteSpace(query))
        {
            return [];
        }

        if (take < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(take), "Take at least one result.");
        }

        var needle = query.Trim().ToLowerInvariant();
        var hits = new List<SearchHit>();
        foreach (var quote in quotes.Where(q => !q.IsDeleted))
        {
            var authorScore = Score(needle, quote.Author.ToLowerInvariant());
            var textScore = Score(needle, quote.Text.ToLowerInvariant());
            var best = Math.Max(authorScore, textScore);
            if (best >= minScore)
            {
                hits.Add(new SearchHit(quote, Math.Round(best, 3), authorScore >= textScore ? "author" : "text"));
            }
        }

        return hits
            .OrderByDescending(h => h.Score)
            .ThenBy(h => h.Quote.Id)
            .Take(take)
            .ToList();
    }

    public static double Score(string needle, string haystack)
    {
        if (needle.Length == 0 || haystack.Length == 0)
        {
            return 0;
        }

        if (haystack.Contains(needle, StringComparison.Ordinal))
        {
            // Exact substring: strong match, a little better when it covers more of the field.
            return 0.8 + 0.2 * needle.Length / haystack.Length;
        }

        var best = 0.0;
        foreach (var word in haystack.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var distance = Levenshtein(needle, word);
            var longest = Math.Max(needle.Length, word.Length);
            var similarity = 1.0 - (double)distance / longest;
            if (similarity > best)
            {
                best = similarity;
            }
        }

        return best * 0.75;
    }

    public static int Levenshtein(string a, string b)
    {
        if (a.Length == 0)
        {
            return b.Length;
        }

        if (b.Length == 0)
        {
            return a.Length;
        }

        var previous = new int[b.Length + 1];
        var current = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++)
        {
            previous[j] = j;
        }

        for (var i = 1; i <= a.Length; i++)
        {
            current[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);
            }

            (previous, current) = (current, previous);
        }

        return previous[b.Length];
    }

    public static string Highlight(string text, string query, string open = "**", string close = "**")
    {
        if (string.IsNullOrEmpty(text) || string.IsNullOrWhiteSpace(query))
        {
            return text;
        }

        var index = text.IndexOf(query.Trim(), StringComparison.OrdinalIgnoreCase);
        if (index < 0)
        {
            return text;
        }

        var length = query.Trim().Length;
        return text[..index] + open + text.Substring(index, length) + close + text[(index + length)..];
    }
}
