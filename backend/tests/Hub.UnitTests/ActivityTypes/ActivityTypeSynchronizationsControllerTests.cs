using Hub.Api.Controllers;
using Hub.Business.ActivityTypes;
using Hub.Models.ActivityTypes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Hub.UnitTests.ActivityTypes;

public sealed class ActivityTypeSynchronizationsControllerTests
{
    [Fact]
    public async Task RequiresSuperAdminAndReturnsEmptyResult()
    {
        var attribute = Assert.Single(typeof(ActivityTypeSynchronizationsController).GetCustomAttributes(typeof(AuthorizeAttribute), true));
        Assert.Equal("SuperAdmin", ((AuthorizeAttribute)attribute).Roles);
        var controller = new ActivityTypeSynchronizationsController(new SynchronizeActivityTypesService(new Reader(), new Repository()));
        var response = Assert.IsType<OkObjectResult>(await controller.Synchronize(default));
        Assert.Equal("empty", Assert.IsType<ActivityTypeSyncResult>(response.Value).Status);
    }

    [Fact]
    public async Task ProviderFailureIsRepresentedAsSafeResult()
    {
        var item = new ActivityType(Guid.NewGuid(), "Tipo", "tipo", "text");
        var controller = new ActivityTypeSynchronizationsController(new SynchronizeActivityTypesService(new Reader(), new Repository(item)));
        var response = Assert.IsType<OkObjectResult>(await controller.Synchronize(default));
        var result = Assert.IsType<ActivityTypeSyncResult>(response.Value);
        Assert.Equal("failed", result.Status);
        Assert.Equal(1, result.Total);
        Assert.Equal("hubspot_unavailable", Assert.Single(result.Errors).Code);
    }

    private sealed class Reader : IActivityTypePropertyReader
    {
        public Task<PropertyLookupResult> FindAsync(string internalName, CancellationToken cancellationToken) =>
            Task.FromResult(new PropertyLookupResult(PropertyLookupStatus.Unavailable, null));
    }
    private sealed class Repository(ActivityType? item = null) : IActivityTypeRepository
    {
        public Task<IReadOnlyList<ActivityType>> ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<ActivityType>>(item is null ? [] : [item]);
        public Task<ActivityType?> FindByIdAsync(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<ActivityTypeWriteResult> CreateAsync(ActivityType activityType, IReadOnlyList<string> remotePropertyInternalNames, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<ActivityTypeWriteResult> UpdateAsync(ActivityType activityType, byte[] expectedVersion, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
