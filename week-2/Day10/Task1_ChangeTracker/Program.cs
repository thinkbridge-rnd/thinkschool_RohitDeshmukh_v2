using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using Microsoft.EntityFrameworkCore;

// dotnet run -c Release -> runs the benchmark, then the tracking demo.
BenchmarkRunner.Run<ReadBenchmarks>();
await Demo.Run();

[MemoryDiagnoser]                                          // adds the Allocated column
[SimpleJob(warmupCount: 3, iterationCount: 15)]            // BenchmarkDotNet does warm-up + repeats + statistics for us
public class ReadBenchmarks
{
    [GlobalSetup]
    public void Seed() => Db.Seed(10_000);

    [Benchmark(Baseline = true)]
    public async Task<int> Tracking()
    {
        await using var db = new QuotesContext();
        return (await db.Quotes.ToListAsync()).Count;                       // default: every row is tracked
    }

    [Benchmark]
    public async Task<int> AsNoTracking()
    {
        await using var db = new QuotesContext();
        return (await db.Quotes.AsNoTracking().ToListAsync()).Count;        // nothing is tracked
    }
}

public static class Demo
{
    public static async Task Run()
    {
        Db.Seed(10);

        await using (var db = new QuotesContext())
        {
            var q = await db.Quotes.FirstAsync();
            Console.WriteLine($"Tracking:     entries={db.ChangeTracker.Entries().Count()}, state={db.Entry(q).State}");
            q.Text += " (edited)";
            Console.WriteLine($"After edit:   state={db.Entry(q).State}, SaveChanges wrote {await db.SaveChangesAsync()} row(s)");

            var a = await db.Quotes.FirstAsync(x => x.Id == 1);
            var b = await db.Quotes.FirstAsync(x => x.Id == 1);
            Console.WriteLine($"Tracking:     same instance for the same row? {ReferenceEquals(a, b)}");
        }

        await using (var db = new QuotesContext())
        {
            var q = await db.Quotes.AsNoTracking().FirstAsync();
            q.Text += " (edited)";
            Console.WriteLine($"AsNoTracking: entries={db.ChangeTracker.Entries().Count()}, state={db.Entry(q).State}, SaveChanges wrote {await db.SaveChangesAsync()} row(s) (edit lost)");

            var a = await db.Quotes.AsNoTracking().FirstAsync(x => x.Id == 1);
            var b = await db.Quotes.AsNoTracking().FirstAsync(x => x.Id == 1);
            Console.WriteLine($"AsNoTracking: same instance for the same row? {ReferenceEquals(a, b)}");
        }
    }
}

public class Quote
{
    public int Id { get; set; }
    public string Author { get; set; } = "";
    public string Text { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public class QuotesContext : DbContext
{
    public DbSet<Quote> Quotes => Set<Quote>();
    protected override void OnConfiguring(DbContextOptionsBuilder o) => o.UseSqlite($"Data Source={Db.Path}");
}

public static class Db
{
    public static readonly string Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "tracker-benchmark.db");

    public static void Seed(int rows)
    {
        if (File.Exists(Path)) File.Delete(Path);
        using var db = new QuotesContext();
        db.Database.EnsureCreated();
        db.Quotes.AddRange(Enumerable.Range(1, rows).Select(i => new Quote
        {
            Author = $"Author {i % 100}",
            Text = $"Quote number {i} " + new string('x', 150),
            CreatedAt = DateTime.UtcNow.AddMinutes(-i)
        }));
        db.SaveChanges();
    }
}
