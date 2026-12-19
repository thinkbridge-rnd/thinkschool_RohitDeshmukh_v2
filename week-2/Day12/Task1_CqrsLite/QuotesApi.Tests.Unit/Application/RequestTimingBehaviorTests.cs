using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using QuotesApi.Application;

namespace QuotesApi.Tests.Unit.Application;

public class RequestTimingBehaviorTests
{
    private sealed record Ping(string Text) : IRequest<string>;

    [Fact]
    public async Task Handle_PassesTheRequestOnAndReturnsTheHandlersAnswerUnchanged()
    {
        // Arrange
        var behavior = new RequestTimingBehavior<Ping, string>(NullLogger<RequestTimingBehavior<Ping, string>>.Instance);

        // Act
        var answer = await behavior.Handle(new Ping("hi"), _ => Task.FromResult("pong"), CancellationToken.None);

        // Assert
        answer.Should().Be("pong");
    }

    [Fact]
    public async Task Handle_WhenTheHandlerThrows_TheSameExceptionStillReachesTheCaller()
    {
        // Arrange
        var behavior = new RequestTimingBehavior<Ping, string>(NullLogger<RequestTimingBehavior<Ping, string>>.Instance);

        // Act
        var act = () => behavior.Handle(new Ping("hi"), _ => throw new InvalidOperationException("boom"), CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("boom");
    }
}
