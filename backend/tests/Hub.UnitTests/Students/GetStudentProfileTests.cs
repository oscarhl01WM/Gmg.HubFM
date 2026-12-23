using Hub.Business.Students;
using Hub.Models.Students;
using Xunit;

namespace Hub.UnitTests.Students;

public sealed class GetStudentProfileTests
{
    [Fact]
    public async Task AuthorizedRequest_ReadsCurrentIdsEachTimeWithoutCaching()
    {
        var dependencies = new Dependencies { Allowed = true };
        var service = new GetStudentProfileService(dependencies, dependencies, dependencies);

        var first = await service.GetAsync("actor", "student", default);
        dependencies.Identity = new StudentIdentity("deal", "new-contact");
        var second = await service.GetAsync("actor", "student", default);

        Assert.Null(first.Error);
        Assert.True(first.CanEditOwnPortfolio);
        Assert.Equal("new-contact", dependencies.LastContactId);
        Assert.Equal(2, dependencies.ProfileReads);
        Assert.Equal(2, dependencies.AuthorizationChecks);
        Assert.Equal("Nombre", second.Profile!.FirstName);
    }

    [Fact]
    public async Task DeniedRequest_DoesNotReadIdentityOrHubSpot()
    {
        var dependencies = new Dependencies { Allowed = false };
        var result = await new GetStudentProfileService(dependencies, dependencies, dependencies)
            .GetAsync("actor", "student", default);

        Assert.Equal(StudentProfileError.Forbidden, result.Error);
        Assert.Equal(0, dependencies.IdentityReads);
        Assert.Equal(0, dependencies.ProfileReads);
    }

    [Fact]
    public async Task MissingIdentity_DoesNotReadHubSpot()
    {
        var dependencies = new Dependencies { Allowed = true, Identity = null };
        var result = await new GetStudentProfileService(dependencies, dependencies, dependencies)
            .GetAsync("actor", "student", default);

        Assert.Equal(StudentProfileError.NotFound, result.Error);
        Assert.Equal(0, dependencies.ProfileReads);
    }

    [Theory]
    [InlineData(false, "coord@example.test", 1)]
    [InlineData(null, "coord@example.test", 1)]
    [InlineData(true, null, 1)]
    [InlineData(true, "coord@example.test", 2)]
    public async Task CoordinatorCannotGrantOwnPortfolio_WhenInactiveUnknownOrAmbiguous(
        bool? active, string? email, int matchingAccounts)
    {
        var dependencies = new Dependencies { Allowed = true, Matches = matchingAccounts,
            Profile = new("Nombre", null, "synthetic-id", null, null, "Área", email, active) };
        var result = await new GetStudentProfileService(dependencies, dependencies, dependencies)
            .GetAsync("actor", "student", default);

        Assert.Null(result.Error);
        Assert.False(result.CanEditOwnPortfolio);
    }

    [Fact]
    public async Task HubSpotFailure_ReturnsUnavailableWithoutInternalDetails()
    {
        var dependencies = new Dependencies { Allowed = true, FailProfile = true };
        var result = await new GetStudentProfileService(dependencies, dependencies, dependencies)
            .GetAsync("actor", "student", default);

        Assert.Equal(StudentProfileError.Unavailable, result.Error);
        Assert.Null(result.Profile);
    }

    [Fact]
    public async Task CancelledRequest_DoesNotAccessProfile()
    {
        var dependencies = new Dependencies { Allowed = true };
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new GetStudentProfileService(dependencies, dependencies, dependencies)
                .GetAsync("actor", "student", cancellation.Token));
        Assert.Equal(0, dependencies.ProfileReads);
    }

    private sealed class Dependencies : IStudentProfileAccess, IStudentIdentityLookup, IStudentProfileReader
    {
        public bool Allowed { get; init; }
        public bool FailProfile { get; init; }
        public int Matches { get; init; } = 1;
        public StudentIdentity? Identity { get; set; } = new("deal", "contact");
        public StudentProfile Profile { get; init; } = new("Nombre", null, "synthetic-id", null, null,
            "Área", "coord@example.test", true);
        public int AuthorizationChecks { get; private set; }
        public int IdentityReads { get; private set; }
        public int ProfileReads { get; private set; }
        public string? LastContactId { get; private set; }

        public Task<bool> CanReadAsync(string actorId, string studentId, CancellationToken cancellationToken)
        {
            AuthorizationChecks++;
            return Task.FromResult(Allowed);
        }

        public Task<string?> GetUsernameAsync(string actorId, CancellationToken cancellationToken) =>
            Task.FromResult<string?>("coord@example.test");

        public Task<int> CountMatchingAccountsAsync(string email, CancellationToken cancellationToken) => Task.FromResult(Matches);

        public Task<StudentIdentity?> FindByStudentIdAsync(string studentId, CancellationToken cancellationToken)
        {
            IdentityReads++;
            return Task.FromResult(Identity);
        }

        public Task<StudentProfile> ReadAsync(string hubspotDealId, string hubspotContactId, CancellationToken cancellationToken)
        {
            ProfileReads++;
            LastContactId = hubspotContactId;
            if (FailProfile) throw new InvalidOperationException("Detalle interno simulado");
            return Task.FromResult(Profile);
        }
    }
}
