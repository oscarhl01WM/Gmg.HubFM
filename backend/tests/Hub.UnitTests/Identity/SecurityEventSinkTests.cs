using Hub.Api.Observability;
using Hub.Business.Identity;
using Hub.Models.Enums;
using Hub.Models.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Hub.UnitTests.Identity;

public sealed class SecurityEventSinkTests
{
    [Fact]
    public async Task WriteAsync_WaitsForDurableAppend()
    {
        var repository = new FakeRepository();
        var sink = new SecurityEventSink(repository, NullLogger<SecurityEventSink>.Instance);
        var securityEvent = new SecurityEvent(Guid.NewGuid(), SecurityEventAction.SignIn,
            SecurityEventOutcome.Succeeded, DateTimeOffset.UnixEpoch);

        await sink.WriteAsync(securityEvent, default);

        Assert.Same(securityEvent, Assert.Single(repository.Events));
        Assert.True(repository.Completed);
    }

    [Fact]
    public async Task WriteAsync_PropagatesPersistenceFailure()
    {
        var repository = new FakeRepository { Failure = new InvalidOperationException("audit unavailable") };
        var sink = new SecurityEventSink(repository, NullLogger<SecurityEventSink>.Instance);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sink.WriteAsync(
            new SecurityEvent(Guid.NewGuid(), SecurityEventAction.BusinessReadDenied,
                SecurityEventOutcome.Denied, DateTimeOffset.UnixEpoch)
            {
                TargetType = "Business",
                TargetId = Guid.NewGuid().ToString("D"),
                AuthorizationBasis = AuthorizationBasis.Denied,
            }, default));
    }

    private sealed class FakeRepository : ISecurityEventRepository
    {
        public List<SecurityEvent> Events { get; } = [];
        public Exception? Failure { get; init; }
        public bool Completed { get; private set; }

        public async Task AppendAsync(SecurityEvent securityEvent, CancellationToken cancellationToken)
        {
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();
            if (Failure is not null) throw Failure;
            Events.Add(securityEvent);
            Completed = true;
        }
    }
}
