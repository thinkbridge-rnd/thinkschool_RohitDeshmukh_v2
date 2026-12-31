using QuotesApi.Domain.Quotes;

namespace QuotesApi.Infrastructure.Messaging;

/// <summary>One row = "tell Service Bus about this quote". It is saved in the same transaction as the quote.</summary>
public sealed class OutboxMessage
{
    public long Id { get; init; }
    public int QuoteId { get; init; }

    // A new quote has no id until it is saved. EF saves the quote first and then fills in QuoteId from here.
    public Quote? Quote { get; init; }

    public DateTime CreatedAt { get; init; }

    /// <summary>Null = not sent yet. The relay fills it in after Service Bus has accepted the message.</summary>
    public DateTime? SentAt { get; set; }
}
