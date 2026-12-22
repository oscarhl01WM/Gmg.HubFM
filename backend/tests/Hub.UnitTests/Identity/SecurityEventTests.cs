using Hub.Models.Enums;
using Hub.Api.Observability;
using Hub.Models.Identity;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Hub.UnitTests.Identity;

public sealed class SecurityEventTests
{
    [Fact]
    public void Write_ValidEvent_RecordsRequiredContextInUtc()
    {
        var logger = new CaptureLogger<SecurityEventSink>();
        var sink = new SecurityEventSink(logger);
        var actorId = Guid.Parse("9c3dd64b-fd09-4e2a-a1ee-8ab4aaac8272");
        var occurredAt = new DateTimeOffset(2026, 12, 21, 12, 0, 0, TimeSpan.FromHours(-6));

        sink.Write(new SecurityEvent(
            actorId,
            SecurityEventAction.AccountCreated,
            SecurityEventOutcome.Succeeded,
            occurredAt));

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.Equal(actorId, entry.Properties["ActorId"]);
        Assert.Equal(SecurityEventAction.AccountCreated, entry.Properties["Action"]);
        Assert.Equal(SecurityEventOutcome.Succeeded, entry.Properties["Outcome"]);
        Assert.Equal(occurredAt.ToUniversalTime(), entry.Properties["OccurredAtUtc"]);
    }

    [Fact]
    public void Write_EventWithoutActor_RecordsOnlyNonSecretFields()
    {
        var logger = new CaptureLogger<SecurityEventSink>();
        var sink = new SecurityEventSink(logger);

        sink.Write(new SecurityEvent(
            null,
            SecurityEventAction.PasswordRecoveryRequested,
            SecurityEventOutcome.Succeeded,
            DateTimeOffset.UnixEpoch));

        var entry = Assert.Single(logger.Entries);
        Assert.Null(entry.Properties["ActorId"]);
        Assert.DoesNotContain(entry.Properties.Keys, key =>
            key.Contains("password", StringComparison.OrdinalIgnoreCase)
            || key.Contains("token", StringComparison.OrdinalIgnoreCase)
            || key.Contains("credential", StringComparison.OrdinalIgnoreCase)
            || key.Contains("link", StringComparison.OrdinalIgnoreCase)
            || key.Contains("email", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Write_NullEvent_ThrowsArgumentNullException()
    {
        var sink = new SecurityEventSink(new CaptureLogger<SecurityEventSink>());

        Assert.Throws<ArgumentNullException>(() => sink.Write(null!));
    }

    private sealed class CaptureLogger<T> : ILogger<T>
    {
        public List<LogEntry> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var values = Assert.IsAssignableFrom<IReadOnlyList<KeyValuePair<string, object?>>>(state);
            Entries.Add(new LogEntry(logLevel, values.ToDictionary(item => item.Key, item => item.Value)));
        }
    }

    private sealed record LogEntry(LogLevel Level, Dictionary<string, object?> Properties);
}
