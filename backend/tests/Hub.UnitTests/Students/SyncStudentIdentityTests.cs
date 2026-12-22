using Hub.Business.Students;
using Hub.Models.Students;
using Xunit;

namespace Hub.UnitTests.Students;

public sealed class SyncStudentIdentityTests
{
    [Fact]
    public async Task NewDeal_IsCreatedAndRepeatDoesNotUpdate()
    {
        var repository = new MemoryIdentityRepository();
        var service = new SyncStudentIdentityService(repository);

        Assert.Equal(StudentSyncOutcome.Created, await service.SynchronizeAsync("deal-a", ["contact-a"], default));
        Assert.Equal(StudentSyncOutcome.Unchanged, await service.SynchronizeAsync("deal-a", ["contact-a"], default));
        Assert.Equal(1, repository.Creates);
        Assert.Equal(0, repository.ContactUpdates);
    }

    [Fact]
    public async Task ChangedContact_UpdatesOnlyContactOfSameDeal()
    {
        var repository = new MemoryIdentityRepository();
        var service = new SyncStudentIdentityService(repository);
        await service.SynchronizeAsync("deal-a", ["contact-a"], default);

        var outcome = await service.SynchronizeAsync("deal-a", ["contact-b"], default);
        var stored = await repository.FindByDealIdAsync("deal-a", default);

        Assert.Equal(StudentSyncOutcome.ContactUpdated, outcome);
        Assert.Equal("deal-a", stored!.HubspotDealId);
        Assert.Equal("contact-b", stored.HubspotContactId);
        Assert.Equal(1, repository.ContactUpdates);
    }

    [Fact]
    public async Task DifferentDeals_CanShareContact()
    {
        var repository = new MemoryIdentityRepository();
        var service = new SyncStudentIdentityService(repository);
        await service.SynchronizeAsync("deal-a", ["contact-a"], default);
        await service.SynchronizeAsync("deal-b", ["contact-a"], default);

        Assert.Equal(2, repository.Creates);
        Assert.NotNull(await repository.FindByDealIdAsync("deal-a", default));
        Assert.NotNull(await repository.FindByDealIdAsync("deal-b", default));
    }

    [Fact]
    public async Task DuplicateAssociationLabels_CountAsOneContact()
    {
        var repository = new MemoryIdentityRepository();
        var service = new SyncStudentIdentityService(repository);

        var outcome = await service.SynchronizeAsync("deal-a", ["contact-a", "contact-a"], default);

        Assert.Equal(StudentSyncOutcome.Created, outcome);
        Assert.Equal(1, repository.Creates);
    }

    public static TheoryData<string[]> InvalidContacts => new()
    {
        Array.Empty<string>(),
        new[] { "contact-a", "contact-b" },
        new[] { "" },
        new[] { "contact-a", " " }
    };

    [Theory]
    [MemberData(nameof(InvalidContacts))]
    public async Task InvalidAssociations_DoNotChangeExistingIdentity(string[] contacts)
    {
        var repository = new MemoryIdentityRepository();
        var service = new SyncStudentIdentityService(repository);
        await service.SynchronizeAsync("deal-a", ["original"], default);

        var outcome = await service.SynchronizeAsync("deal-a", contacts, default);

        Assert.Equal(StudentSyncOutcome.Failed, outcome);
        Assert.Equal("original", (await repository.FindByDealIdAsync("deal-a", default))!.HubspotContactId);
        Assert.Equal(1, repository.Calls);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task InvalidDeal_DoesNotCallRepository(string? dealId)
    {
        var repository = new MemoryIdentityRepository();
        var service = new SyncStudentIdentityService(repository);
        Assert.Equal(StudentSyncOutcome.Failed, await service.SynchronizeAsync(dealId, ["contact"], default));
        Assert.Equal(0, repository.Calls);
    }

    private sealed class MemoryIdentityRepository : IStudentIdentityRepository
    {
        private readonly Dictionary<string, StudentIdentity> records = new(StringComparer.Ordinal);
        public int Calls { get; private set; }
        public int Creates { get; private set; }
        public int ContactUpdates { get; private set; }

        public Task<StudentIdentity?> FindByDealIdAsync(string hubspotDealId, CancellationToken cancellationToken)
        {
            records.TryGetValue(hubspotDealId, out var identity);
            return Task.FromResult(identity);
        }

        public Task<StudentSyncOutcome> SynchronizeAsync(StudentIdentity identity, CancellationToken cancellationToken)
        {
            Calls++;
            if (!records.TryGetValue(identity.HubspotDealId, out var previous))
            {
                records.Add(identity.HubspotDealId, identity);
                Creates++;
                return Task.FromResult(StudentSyncOutcome.Created);
            }

            if (previous.HubspotContactId == identity.HubspotContactId)
            {
                return Task.FromResult(StudentSyncOutcome.Unchanged);
            }

            records[identity.HubspotDealId] = identity;
            ContactUpdates++;
            return Task.FromResult(StudentSyncOutcome.ContactUpdated);
        }
    }
}
