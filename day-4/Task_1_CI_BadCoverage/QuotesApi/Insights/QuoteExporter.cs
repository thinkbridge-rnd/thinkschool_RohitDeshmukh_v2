using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using QuotesApi.Models;

namespace QuotesApi.Insights;

// DELIBERATELY UNTESTED (day-4 CI check demo). Do not merge.

public enum ExportFormat
{
    Csv,
    Markdown,
    JsonLines,
    Html,
    PlainText,
}

/// <summary>Turns quotes into downloadable text in several formats.</summary>
public static class QuoteExporter
{
    public static string ContentType(ExportFormat format) => format switch
    {
        ExportFormat.Csv => "text/csv",
        ExportFormat.Markdown => "text/markdown",
        ExportFormat.JsonLines => "application/x-ndjson",
        ExportFormat.Html => "text/html",
        ExportFormat.PlainText => "text/plain",
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown export format."),
    };

    public static string FileExtension(ExportFormat format) => format switch
    {
        ExportFormat.Csv => ".csv",
        ExportFormat.Markdown => ".md",
        ExportFormat.JsonLines => ".jsonl",
        ExportFormat.Html => ".html",
        ExportFormat.PlainText => ".txt",
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown export format."),
    };

    public static bool TryParseFormat(string? value, out ExportFormat format)
    {
        format = ExportFormat.Csv;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        switch (value.Trim().TrimStart('.').ToLowerInvariant())
        {
            case "csv":
                format = ExportFormat.Csv;
                return true;
            case "md":
            case "markdown":
                format = ExportFormat.Markdown;
                return true;
            case "jsonl":
            case "ndjson":
                format = ExportFormat.JsonLines;
                return true;
            case "html":
            case "htm":
                format = ExportFormat.Html;
                return true;
            case "txt":
            case "text":
                format = ExportFormat.PlainText;
                return true;
            default:
                return false;
        }
    }

    public static string Export(IEnumerable<Quote> quotes, ExportFormat format, bool includeDeleted = false)
    {
        ArgumentNullException.ThrowIfNull(quotes);
        var rows = quotes.Where(q => includeDeleted || !q.IsDeleted).OrderBy(q => q.Id).ToList();

        return format switch
        {
            ExportFormat.Csv => ToCsv(rows),
            ExportFormat.Markdown => ToMarkdown(rows),
            ExportFormat.JsonLines => ToJsonLines(rows),
            ExportFormat.Html => ToHtml(rows),
            ExportFormat.PlainText => ToPlainText(rows),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown export format."),
        };
    }

    public static string ToCsv(IReadOnlyList<Quote> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine("id,author,text,created_at,deleted");
        foreach (var q in rows)
        {
            sb.Append(q.Id.ToString(CultureInfo.InvariantCulture)).Append(',')
              .Append(CsvField(q.Author)).Append(',')
              .Append(CsvField(q.Text)).Append(',')
              .Append(q.CreatedAt.ToString("O", CultureInfo.InvariantCulture)).Append(',')
              .AppendLine(q.IsDeleted ? "true" : "false");
        }

        return sb.ToString();
    }

    public static string CsvField(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        // Guard against CSV/formula injection when the file is opened in a spreadsheet.
        if (value[0] is '=' or '+' or '-' or '@')
        {
            value = "'" + value;
        }

        var needsQuotes = value.IndexOfAny([',', '"', '\n', '\r']) >= 0;
        return needsQuotes ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
    }

    public static string ToMarkdown(IReadOnlyList<Quote> rows)
    {
        if (rows.Count == 0)
        {
            return "_No quotes._" + Environment.NewLine;
        }

        var sb = new StringBuilder();
        sb.AppendLine("| # | Author | Quote | Added |");
        sb.AppendLine("|---|--------|-------|-------|");
        foreach (var q in rows)
        {
            sb.Append("| ").Append(q.Id)
              .Append(" | ").Append(MarkdownCell(q.Author))
              .Append(" | ").Append(MarkdownCell(q.Text))
              .Append(" | ").Append(q.CreatedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
              .AppendLine(" |");
        }

        return sb.ToString();
    }

    public static string MarkdownCell(string value) =>
        value.Replace("\\", "\\\\").Replace("|", "\\|").Replace("\r", string.Empty).Replace("\n", "<br>");

    public static string ToJsonLines(IReadOnlyList<Quote> rows)
    {
        var sb = new StringBuilder();
        foreach (var q in rows)
        {
            sb.AppendLine(JsonSerializer.Serialize(new
            {
                id = q.Id,
                author = q.Author,
                text = q.Text,
                createdAt = q.CreatedAt,
                deleted = q.IsDeleted,
            }));
        }

        return sb.ToString();
    }

    public static string ToHtml(IReadOnlyList<Quote> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html><head><meta charset=\"utf-8\"><title>Quotes</title></head><body>");
        if (rows.Count == 0)
        {
            sb.AppendLine("<p>No quotes.</p>");
        }
        else
        {
            sb.AppendLine("<ul>");
            foreach (var q in rows)
            {
                sb.Append("<li><blockquote>").Append(WebUtility.HtmlEncode(q.Text)).Append("</blockquote>")
                  .Append("<cite>").Append(WebUtility.HtmlEncode(q.Author)).AppendLine("</cite></li>");
            }

            sb.AppendLine("</ul>");
        }

        sb.AppendLine("</body></html>");
        return sb.ToString();
    }

    public static string ToPlainText(IReadOnlyList<Quote> rows)
    {
        var sb = new StringBuilder();
        foreach (var q in rows)
        {
            sb.Append('"').Append(q.Text).AppendLine("\"");
            sb.Append("    - ").AppendLine(q.Author);
            sb.AppendLine();
        }

        return sb.ToString();
    }
}
