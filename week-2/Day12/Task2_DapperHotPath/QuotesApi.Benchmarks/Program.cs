// Times the two implementations of the hot read (EF Core handler vs Dapper handler) in-process against SQL Server.
// A new DbContext per call, like a real request. The two are run in alternating rounds so neither gets a warmer cache.
//   Database__Password=... dotnet run -c Release --project QuotesApi.Benchmarks -- <collectionId> [calls per round] [rounds]
using System.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using QuotesApi.Application.Collections.Queries;
using QuotesApi.Data;

var collectionId = Guid.Parse(args[0]);
var calls = args.Length > 1 ? int.Parse(args[1]) : 2000;
var rounds = args.Length > 2 ? int.Parse(args[2]) : 5;

var connectionString = new SqlConnectionStringBuilder
{
    DataSource = "localhost,1433",
    InitialCatalog = Environment.GetEnvironmentVariable("BENCH_DB") ?? "QuotesDapper",
    UserID = "sa",
    Password = Environment.GetEnvironmentVariable("Database__Password"),
    TrustServerCertificate = true,
}.ConnectionString;
var options = new DbContextOptionsBuilder<QuotesDbContext>().UseSqlServer(connectionString).Options;

async Task<int> EfCall()
{
    await using var db = new QuotesDbContext(options);
    return (await new GetCollectionQuotesHandler(db).Handle(new GetCollectionQuotesQuery(collectionId), default))!.Count;
}

async Task<int> DapperCall()
{
    await using var db = new QuotesDbContext(options);
    return (await new GetCollectionQuotesDapperHandler(db).Handle(new GetCollectionQuotesDapperQuery(collectionId), default))!.Count;
}

var ef = await EfCall();
var dapper = await DapperCall();
Console.WriteLine($"Rows returned: EF {ef}, Dapper {dapper}");
if (ef != dapper) throw new InvalidOperationException("The two handlers disagree.");

async Task<(double p50, double p99, double mean, double bytesPerCall)> Measure(Func<Task<int>> call)
{
    var ticks = new long[calls];
    GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
    var allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
    for (var i = 0; i < calls; i++)
    {
        var start = Stopwatch.GetTimestamp();
        await call();
        ticks[i] = Stopwatch.GetTimestamp() - start;
    }
    var allocated = GC.GetTotalAllocatedBytes(precise: true) - allocatedBefore;
    Array.Sort(ticks);
    double Ms(long t) => t * 1000.0 / Stopwatch.Frequency;
    return (Ms(ticks[calls / 2]), Ms(ticks[(int)(calls * 0.99)]), ticks.Select(Ms).Average(), allocated / (double)calls);
}

// warm up: JIT, connection pool, SQL Server plan cache
for (var i = 0; i < 300; i++) { await EfCall(); await DapperCall(); }

var efRounds = new List<(double p50, double p99, double mean, double bytes)>();
var dapperRounds = new List<(double p50, double p99, double mean, double bytes)>();
for (var r = 1; r <= rounds; r++)
{
    efRounds.Add(await Measure(EfCall));
    dapperRounds.Add(await Measure(DapperCall));
    Console.WriteLine($"round {r}: EF p50 {efRounds[^1].p50:0.00} ms | Dapper p50 {dapperRounds[^1].p50:0.00} ms");
}

double Median(IEnumerable<double> xs) { var a = xs.OrderBy(x => x).ToArray(); return a[a.Length / 2]; }
Console.WriteLine();
Console.WriteLine($"{calls} calls x {rounds} rounds, 50 quotes per call (median of the rounds)");
Console.WriteLine($"{"",-8} {"p50 ms",8} {"p99 ms",8} {"mean ms",8} {"KB/call",9}");
Console.WriteLine($"{"EF",-8} {Median(efRounds.Select(x => x.p50)),8:0.00} {Median(efRounds.Select(x => x.p99)),8:0.00} {Median(efRounds.Select(x => x.mean)),8:0.00} {Median(efRounds.Select(x => x.bytes)) / 1024,9:0.0}");
Console.WriteLine($"{"Dapper",-8} {Median(dapperRounds.Select(x => x.p50)),8:0.00} {Median(dapperRounds.Select(x => x.p99)),8:0.00} {Median(dapperRounds.Select(x => x.mean)),8:0.00} {Median(dapperRounds.Select(x => x.bytes)) / 1024,9:0.0}");
