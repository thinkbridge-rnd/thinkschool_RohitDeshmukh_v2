namespace QuotesApi.Infrastructure.Messaging;

/// <summary>One row = this subscription has finished this message. The two together are the primary key.</summary>
public sealed class ProcessedMessage
{
    public required string Subscription { get; init; }
    public required string MessageId { get; init; }
    public DateTime ProcessedAt { get; init; }
}
