using Hub.Models.Enums;

namespace Hub.Models.Identity;

public sealed record SecurityEvent(
    Guid? ActorId,
    SecurityEventAction Action,
    SecurityEventOutcome Outcome,
    DateTimeOffset OccurredAt);
