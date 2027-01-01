using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Polly.CircuitBreaker;
using Polly.RateLimiting;
using Polly.Timeout;
using QuotesApi.Infrastructure.Caching;
using QuotesApi.Tests.Unit.Fakes;
using StackExchange.Redis;

namespace QuotesApi.Tests.Unit.Infrastructure;

/// <summary>The real Polly pipeline with a fake Redis that fails or hangs when we tell it to.</summary>
public sealed class ResilientRedisCacheTests
{
    private readonly IDistributedCache _redis = Substitute.For<IDistributedCache>();
    private readonly CapturingLoggerProvider _logs = new();
    private readonly Clock _clock = new();
    private readonly ResilientRedisCache _cache;

    public ResilientRedisCacheTests()
    {
        var logger = LoggerFactory.Create(b => b.AddProvider(_logs)).CreateLogger<ResilientRedisCache>();
        _cache = new ResilientRedisCache(_redis, logger, _clock);
    }

    [Fact]
    public async Task WhenRedisHangs_TheCallStopsAfterHalfASecond()
    {
        // Like the real client, this fake does not listen to the cancellation token.
        _redis.GetAsync("key", default).ReturnsForAnyArgs(new TaskCompletionSource<byte[]?>().Task);

        var get = () => _cache.GetAsync("key").WaitAsync(TimeSpan.FromSeconds(5));

        await get.Should().ThrowAsync<TimeoutRejectedException>();
        await _redis.ReceivedWithAnyArgs(1).GetAsync(default!, default); // a timeout is not tried again
    }

    [Fact]
    public async Task ALostConnection_IsTriedAgain()
    {
        var lost = Task.FromException<byte[]?>(new RedisConnectionException(ConnectionFailureType.SocketClosed, "Connection lost"));
        _redis.GetAsync("key", default).ReturnsForAnyArgs(lost, lost, Task.FromResult<byte[]?>([1]));

        (await _cache.GetAsync("key")).Should().Equal(1);

        _logs.Entries.Select(e => e.Message).Should().SatisfyRespectively(
            m => m.Should().Contain("retry 1"), m => m.Should().Contain("retry 2"));
    }

    [Fact]
    public async Task When100CallsWaitForRedis_TheNextOneIsRejectedAtOnce()
    {
        _redis.GetAsync("key", default).ReturnsForAnyArgs(new TaskCompletionSource<byte[]?>().Task);
        var waiting = Enumerable.Range(0, 100).Select(_ => _cache.GetAsync("key")).ToList();

        await FluentActions.Awaiting(() => _cache.GetAsync("key")).Should().ThrowAsync<RateLimiterRejectedException>();

        await _redis.ReceivedWithAnyArgs(100).GetAsync(default!, default);
        await FluentActions.Awaiting(() => Task.WhenAll(waiting)).Should().ThrowAsync<TimeoutRejectedException>();
    }

    [Fact]
    public async Task After5Failures_TheCircuitOpens_AndRedisIsNotCalled()
    {
        await BreakTheCircuit();

        var get = () => _cache.GetAsync("key");

        await get.Should().ThrowAsync<BrokenCircuitException>();
        await _redis.ReceivedWithAnyArgs(5).GetAsync(default!, default); // the sixth call never reached Redis
    }

    [Fact]
    public async Task After10Seconds_OneGoodCall_ClosesTheCircuit()
    {
        await BreakTheCircuit();
        _redis.GetAsync("key", default).ReturnsForAnyArgs([1]);
        _clock.Now += TimeSpan.FromSeconds(11);

        (await _cache.GetAsync("key")).Should().Equal(1);

        _logs.Entries.Select(e => e.Message).Should().SatisfyRespectively(
            m => m.Should().Contain("OPEN for 10 s"), m => m.Should().Contain("HALF-OPEN"), m => m.Should().Contain("CLOSED"));
    }

    [Fact]
    public async Task After10Seconds_OneBadCall_OpensTheCircuitAgain()
    {
        await BreakTheCircuit();
        _clock.Now += TimeSpan.FromSeconds(11);
        var get = () => _cache.GetAsync("key");

        await get.Should().ThrowAsync<InvalidOperationException>(); // the test call
        await get.Should().ThrowAsync<BrokenCircuitException>();
    }

    private async Task BreakTheCircuit()
    {
        _redis.GetAsync("key", default).ReturnsForAnyArgs(Task.FromException<byte[]?>(new InvalidOperationException("Redis is down")));
        for (var i = 0; i < 5; i++)
            await FluentActions.Awaiting(() => _cache.GetAsync("key")).Should().ThrowAsync<InvalidOperationException>();
    }

    /// <summary>A clock we can move, so no test waits 10 seconds.</summary>
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
