using QuotesApi.Domain.Quotes;

namespace QuotesApi.Infrastructure.Messaging;

/// <summary>One row = "tell Service Bus about this quote". Saved together with the quote.</summary>
public sealed class OutboxMessage
{
    public long Id { get; init; }
    public int QuoteId { get; init; }

    // A new quote has no id yet. EF saves the quote first and then fills in QuoteId.
    public Quote? Quote { get; init; }

    public DateTime CreatedAt { get; init; }

    /// <summary>Null = not sent yet.</summary>
    public DateTime? SentAt { get; set; }
}
