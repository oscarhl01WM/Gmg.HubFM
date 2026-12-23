using Hub.Models.Enums;
using Hub.Models.Identity;
using Xunit;

namespace Hub.UnitTests.Identity;

public sealed class SecurityEventTests
{
    [Fact]
    public void Event_HasStableIdentityAndSupportsOptionalActorAndTarget()
    {
        var securityEvent = new SecurityEvent(
            null,
            SecurityEventAction.SignIn,
            SecurityEventOutcome.Denied,
            DateTimeOffset.UnixEpoch);

        Assert.NotEqual(Guid.Empty, securityEvent.Id);
        Assert.Null(securityEvent.ActorAccountId);
        Assert.Null(securityEvent.TargetType);
        Assert.Null(securityEvent.TargetId);
        Assert.Null(securityEvent.AuthorizationBasis);
        securityEvent.Validate();
    }

    [Fact]
    public void DeniedCollectionRead_RequiresTargetTypeAndAuthorizationBasisButAllowsMissingTargetId()
    {
        var securityEvent = new SecurityEvent(
            Guid.NewGuid(),
            SecurityEventAction.BusinessReadDenied,
            SecurityEventOutcome.Denied,
            DateTimeOffset.UnixEpoch)
        {
            TargetType = "BusinessCollection",
            AuthorizationBasis = AuthorizationBasis.Denied,
            Reason = "NoPermission",
        };

        securityEvent.Validate();
        Assert.Null(securityEvent.TargetId);
    }

    [Fact]
    public void RecordDecision_RequiresTargetIdAndAuthorizationBasis()
    {
        var securityEvent = new SecurityEvent(
            Guid.NewGuid(),
            SecurityEventAction.BusinessMutationDecision,
            SecurityEventOutcome.Denied,
            DateTimeOffset.UnixEpoch)
        {
            TargetType = "Business",
            AuthorizationBasis = AuthorizationBasis.Denied,
        };

        Assert.Throws<ArgumentException>(securityEvent.Validate);
    }

    [Fact]
    public void AuthorizationDecision_RequiresBasis()
    {
        var securityEvent = new SecurityEvent(
            Guid.NewGuid(),
            SecurityEventAction.BusinessReadDenied,
            SecurityEventOutcome.Denied,
            DateTimeOffset.UnixEpoch)
        {
            TargetType = "Business",
        };

        Assert.Throws<ArgumentException>(securityEvent.Validate);
    }
    [Fact]
    public void NewCoverageDecision_RequiresCoverageId()
    {
        var item = new SecurityEvent(Guid.NewGuid(), SecurityEventAction.BusinessMutationDecision,
            SecurityEventOutcome.Succeeded, DateTimeOffset.UnixEpoch)
        {
            TargetType = "Business", TargetId = "record", AuthorizationBasis = AuthorizationBasis.ActiveCoverage,
        };
        item.Validate(); // Una lectura histórica no requiere reconstruir el ID ausente.
        Assert.Throws<ArgumentException>(item.ValidateForWrite);
        (item with { CoverageId = Guid.NewGuid() }).ValidateForWrite();
    }

    [Fact]
    public void OtherBases_CannotClaimCoverage()
    {
        var item = new SecurityEvent(Guid.NewGuid(), SecurityEventAction.BusinessMutationDecision,
            SecurityEventOutcome.Succeeded, DateTimeOffset.UnixEpoch)
        {
            TargetType = "Business", TargetId = "record", AuthorizationBasis = AuthorizationBasis.OwnPortfolio,
            CoverageId = Guid.NewGuid(),
        };
        Assert.Throws<ArgumentException>(item.ValidateForWrite);
    }
}
