using System.Diagnostics;
using MediatR;

namespace QuotesApi.Application;

/// <summary>
/// A MediatR pipeline behavior: it wraps every command and query. Written once, it logs which request ran and how long
/// it took, so no handler needs its own stopwatch. (Validation, transactions or caching go in the same place.)
/// </summary>
public sealed class RequestTimingBehavior<TRequest, TResponse>(ILogger<RequestTimingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var started = Stopwatch.GetTimestamp();
        try
        {
            return await next(ct);
        }
        finally
        {
            logger.LogInformation(
                "MediatR {Request} handled in {ElapsedMs:0.0} ms", typeof(TRequest).Name, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        }
    }
}
