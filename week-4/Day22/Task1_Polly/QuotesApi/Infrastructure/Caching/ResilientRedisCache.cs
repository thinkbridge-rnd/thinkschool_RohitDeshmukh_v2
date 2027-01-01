using Microsoft.Extensions.Caching.Distributed;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using StackExchange.Redis;

namespace QuotesApi.Infrastructure.Caching;

/// <summary>
/// Redis behind a Polly pipeline. HybridCache uses this class and does not know about it. When a call fails or
/// the circuit is open, HybridCache gets an exception, logs it and reads the quotes from the database instead.
/// </summary>
public sealed class ResilientRedisCache(IDistributedCache redis, ILogger<ResilientRedisCache> logger, TimeProvider? time = null)
    : IDistributedCache
{
    private readonly ResiliencePipeline _pipeline = BuildPipeline(logger, time);

    // Polly runs these from the outside in: bulkhead, retry, circuit breaker, timeout.
    // The timeout is inside the breaker so that a timeout counts as a failure.
    private static ResiliencePipeline BuildPipeline(ILogger logger, TimeProvider? time) =>
        new ResiliencePipelineBuilder { TimeProvider = time }
            // Bulkhead: at most 100 calls at once. Call number 101 does not wait, it goes to the database.
            .AddConcurrencyLimiter(permitLimit: 100)
            // Only a lost connection is tried again. After a timeout the user has already waited enough.
            // This is safe because every call here is idempotent: reading or writing the same key twice gives the same result.
            .AddRetry(new RetryStrategyOptions
            {
                ShouldHandle = new PredicateBuilder().Handle<RedisConnectionException>(),
                MaxRetryAttempts = 2,
                BackoffType = DelayBackoffType.Exponential,
                Delay = TimeSpan.FromMilliseconds(50), // about 50 ms, then 100 ms
                UseJitter = true,
                OnRetry = args =>
                {
                    logger.LogWarning("Redis connection lost: retry {Retry} after {Delay} ms", args.AttemptNumber + 1, (int)args.RetryDelay.TotalMilliseconds);
                    return default;
                },
            })
            .AddCircuitBreaker(new CircuitBreakerStrategyOptions
            {
                // Open when at least 5 calls were made in 10 seconds and half of them failed.
                MinimumThroughput = 5,
                FailureRatio = 0.5,
                SamplingDuration = TimeSpan.FromSeconds(10),
                // Stay open for 10 seconds, then let one call through to test Redis.
                BreakDuration = TimeSpan.FromSeconds(10),
                OnOpened = args =>
                {
                    logger.LogError("Redis circuit OPEN for {Seconds} s: Redis is skipped", args.BreakDuration.TotalSeconds);
                    return default;
                },
                OnHalfOpened = _ =>
                {
                    logger.LogWarning("Redis circuit HALF-OPEN: one call tests Redis");
                    return default;
                },
                OnClosed = _ =>
                {
                    logger.LogInformation("Redis circuit CLOSED: Redis is used again");
                    return default;
                },
            })
            // Redis normally answers in a few milliseconds.
            .AddTimeout(TimeSpan.FromMilliseconds(500))
            .Build();

    // Polly's timeout only cancels the token, and the Redis client does not listen to it while it waits.
    // WaitAsync stops our waiting when the token is cancelled.
    public Task<byte[]?> GetAsync(string key, CancellationToken token = default) =>
        _pipeline.ExecuteAsync(async ct => await redis.GetAsync(key, ct).WaitAsync(ct), token).AsTask();

    public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default) =>
        _pipeline.ExecuteAsync(async ct => await redis.SetAsync(key, value, options, ct).WaitAsync(ct), token).AsTask();

    public Task RefreshAsync(string key, CancellationToken token = default) =>
        _pipeline.ExecuteAsync(async ct => await redis.RefreshAsync(key, ct).WaitAsync(ct), token).AsTask();

    public Task RemoveAsync(string key, CancellationToken token = default) =>
        _pipeline.ExecuteAsync(async ct => await redis.RemoveAsync(key, ct).WaitAsync(ct), token).AsTask();

    // The interface also needs these. HybridCache never calls them, and the timeout cannot stop them.
    public byte[]? Get(string key) => _pipeline.Execute(() => redis.Get(key));
    public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => _pipeline.Execute(() => redis.Set(key, value, options));
    public void Refresh(string key) => _pipeline.Execute(() => redis.Refresh(key));
    public void Remove(string key) => _pipeline.Execute(() => redis.Remove(key));
}
