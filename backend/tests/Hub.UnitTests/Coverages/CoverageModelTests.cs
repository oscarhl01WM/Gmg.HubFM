using Hub.Models.Coverages;
using Xunit;

namespace Hub.UnitTests.Coverages;

public sealed class CoverageModelTests
{
    private static readonly DateOnly Start = new(2026, 12, 20);
    private static readonly DateOnly End = new(2026, 12, 21);
    private static readonly DateTimeOffset Created = DateTimeOffset.UnixEpoch;

    [Fact]
    public void Create_AllowsPastAndSingleDayRanges()
    {
        var coverage = new Coverage(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Start, Start, Created);
        Assert.Equal(Start, coverage.StartDate);
        Assert.Equal(Start, coverage.EndDate);
        Assert.Null(coverage.RevokedAtUtc);
    }

    [Fact]
    public void Create_RejectsSameParticipantsAndInvalidRange()
    {
        var id = Guid.NewGuid();
        Assert.Throws<ArgumentException>(() => new Coverage(id, id, Guid.NewGuid(), Start, End, Created));
        Assert.Throws<ArgumentException>(() => new Coverage(id, Guid.NewGuid(), Guid.NewGuid(), End, Start, Created));
    }

    [Fact]
    public void ChangeDates_PreservesPartiesAndCreationTime()
    {
        var owner = Guid.NewGuid();
        var delegated = Guid.NewGuid();
        var coverage = new Coverage(owner, delegated, Guid.NewGuid(), Start, End, Created);
        coverage.ChangeDates(Start.AddDays(-5), End.AddDays(5));
        Assert.Equal(owner, coverage.CoveredAccountId);
        Assert.Equal(delegated, coverage.DelegateAccountId);
        Assert.Equal(Created, coverage.CreatedAtUtc);
        Assert.Equal(Start.AddDays(-5), coverage.StartDate);
    }

    [Fact]
    public void RevokedCoverage_CannotBeEditedOrRevokedAgain()
    {
        var coverage = new Coverage(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Start, End, Created);
        var actor = Guid.NewGuid();
        coverage.Revoke(actor, Created.AddHours(1));
        Assert.Equal(actor, coverage.RevokedByAccountId);
        Assert.Throws<InvalidOperationException>(() => coverage.ChangeDates(Start, End));
        Assert.Throws<InvalidOperationException>(() => coverage.Revoke(actor, Created.AddHours(2)));
    }
    [Fact]
    public void Create_RejectsEmptyAccountIdentifiers()
    {
        Assert.Throws<ArgumentException>(() => new Coverage(Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), Start, End, Created));
        Assert.Throws<ArgumentException>(() => new Coverage(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), Start, End, Created));
        Assert.Throws<ArgumentException>(() => new Coverage(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, Start, End, Created));
    }

    [Fact]
    public void History_RecordsThePreviousAndNewDates()
    {
        var coverage = new Coverage(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Start, End, Created);
        coverage.ChangeDates(Start.AddDays(1), End.AddDays(2));
        var change = CoverageChange.Create(coverage, Guid.NewGuid(), Guid.NewGuid(), Created,
            CoverageChangeAction.DatesChanged, Start, End);
        Assert.Equal(coverage.Id, change.CoverageId);
        Assert.Equal(Start, change.PreviousStartDate);
        Assert.Equal(End, change.PreviousEndDate);
        Assert.Equal(Start.AddDays(1), change.NewStartDate);
        Assert.Equal(End.AddDays(2), change.NewEndDate);
    }
}
