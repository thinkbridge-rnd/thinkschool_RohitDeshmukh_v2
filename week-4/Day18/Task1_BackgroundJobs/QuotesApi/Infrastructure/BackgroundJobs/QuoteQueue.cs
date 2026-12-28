using System.Threading.Channels;

namespace QuotesApi.Infrastructure.BackgroundJobs;

/// <summary>
/// The waiting line between the API and the background worker. The API adds the id of a new quote,
/// the worker takes it out. It lives in memory.
/// </summary>
public sealed class QuoteQueue
{
    // Holds 100 ids at most. When it is full, AddAsync waits for a free place, so memory cannot grow forever.
    private readonly Channel<int> _channel = Channel.CreateBounded<int>(100);

    public ValueTask AddAsync(int quoteId, CancellationToken ct) =>
        _channel.Writer.WriteAsync(quoteId, ct);

    // Gives the ids in the order they were added, and waits when the queue is empty.
    public IAsyncEnumerable<int> ReadAllAsync(CancellationToken ct) =>
        _channel.Reader.ReadAllAsync(ct);

    public int Count => _channel.Reader.Count;

    // No new ids after this. ReadAllAsync still gives out the waiting ones, then ends.
    public void Close() => _channel.Writer.TryComplete();
}
