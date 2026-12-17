using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

// dotnet run   -> prints the SQL EF generates for each query (LogTo). Seed first, THEN turn logging on.
Db.Seed(1_000);
QuotesContext.Log = true;
await using var db = new QuotesContext();

Console.WriteLine("\n1. ORIGINAL: whole entity (all 5 columns)");
await db.Quotes.Where(q => q.Author == "Author 3").ToListAsync();

Console.WriteLine("\n2. PROJECTION: only the columns the DTO needs");
await db.Quotes.Where(q => q.Author == "Author 3").Select(q => new QuoteListItem(q.Id, q.Author)).ToListAsync();

Console.WriteLine("\n3. ACCIDENTAL CLIENT-SIDE EVALUATION: filter AFTER ToList (no WHERE in the SQL!)");
var bad = (await db.Quotes.ToListAsync()).Where(q => q.Author == "Author 3").ToList();
Console.WriteLine($"-> the database sent ALL rows; C# kept {bad.Count}");

Console.WriteLine("\n4. FIX: filter BEFORE ToList (WHERE is back in the SQL)");
var good = await db.Quotes.Where(q => q.Author == "Author 3").ToListAsync();
Console.WriteLine($"-> the database sent only {good.Count} rows");

Console.WriteLine("\n5. NOT TRANSLATABLE: your own C# method inside Where -> EF throws");
try { await db.Quotes.Where(q => Helpers.IsPopular(q.Author)).ToListAsync(); }
catch (InvalidOperationException e) { Console.WriteLine("InvalidOperationException: " + (e.Message.Contains("could not be translated") ? "the LINQ expression 'Helpers.IsPopular(q.Author)' could not be translated to SQL" : e.Message)); }

Console.WriteLine("\n6. ToQueryString(): the SQL without running the query");
Console.WriteLine(db.Quotes.Where(q => q.Author == "Author 3").Select(q => new QuoteListItem(q.Id, q.Author)).ToQueryString());

// types go AFTER the top-level statements
public record QuoteListItem(int Id, string Author);

public static class Helpers { public static bool IsPopular(string author) => author.EndsWith("3"); }

public class Quote
{
    public int Id { get; set; }
    public string Author { get; set; } = "";
    public string Text { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public bool IsDeleted { get; set; }
}

public class QuotesContext : DbContext
{
    public static bool Log;     // off while seeding so the INSERTs don't flood the output
    public DbSet<Quote> Quotes => Set<Quote>();

    protected override void OnConfiguring(DbContextOptionsBuilder o) => o
        .UseSqlite("Data Source=qt.db")
        .LogTo(m => { if (Log) Console.WriteLine(m); }, new[] { RelationalEventId.CommandExecuted }, LogLevel.Information)
        .EnableSensitiveDataLogging();   // dev only: writes parameter values into the log
}

public static class Db
{
    public static void Seed(int rows)
    {
        using var db = new QuotesContext();
        db.Database.EnsureDeleted();
        db.Database.EnsureCreated();
        db.Quotes.AddRange(Enumerable.Range(1, rows).Select(i => new Quote
        {
            Author = $"Author {i % 10}",
            Text = $"Quote number {i} " + new string('x', 150),
            CreatedAt = DateTime.UtcNow.AddMinutes(-i)
        }));
        db.SaveChanges();
    }
}
