using QuotesApi.Application;

using QuotesApi.Domain.Quotes;
using QuotesApi.Domain.Users;
using QuotesApi.Infrastructure.Options;
using QuotesApi.Infrastructure.Auth;
using QuotesApi.Infrastructure.Http;
using QuotesApi.Infrastructure.Observability;

namespace QuotesApi.Infrastructure.Time;

/// <summary>
/// Production clock. Stateless, so it is safe to share as a singleton: every read of
/// UtcNow asks the OS for the current time; nothing is captured at construction.
/// </summary>
public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
