using System.Security.Claims;
using Hub.Api.Controllers;
using Hub.Business.Identity;
using Hub.Business.Users;
using Hub.Models.Enums;
using Hub.Models.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Hub.UnitTests.Users;

public sealed class CrossPortfolioEditControllerTests
{
    [Fact]
    public void EndpointUsesTheSpecifiedPatchRouteAndSuperAdminPolicy()
    {
        var action = typeof(UsersController).GetMethod(nameof(UsersController.ChangeCrossPortfolioEdit))!;
        var route = Assert.Single(action.GetCustomAttributes(typeof(HttpPatchAttribute), false).Cast<HttpPatchAttribute>());
        Assert.Equal("{id:guid}/cross-portfolio-edit", route.Template);
        var authorize = Assert.Single(typeof(UsersController).GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), false).Cast<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>());
        Assert.Equal(nameof(UserRole.SuperAdmin), authorize.Roles);
    }

    [Fact]
    public async Task MissingActorIdentifierReturnsUnauthorized()
    {
        var controller = CreateController(new TestData());

        var result = await controller.ChangeCrossPortfolioEdit(Guid.NewGuid(), new UsersController.UpdateCrossPortfolioEditRequest(true), default);

        Assert.IsType<UnauthorizedResult>(result);
    }

    [Fact]
    public async Task MissingEnabledValueReturnsBadRequest()
    {
        var data = new TestData();
        var controller = CreateController(data, data.Actor.Id);

        var result = await controller.ChangeCrossPortfolioEdit(data.Target.Id, new UsersController.UpdateCrossPortfolioEditRequest(null), default);

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(data.Events);
    }

    [Fact]
    public async Task IneligibleTargetMapsToConflict()
    {
        var data = new TestData();
        data.Target.Role = UserRole.SuperAdmin;
        var controller = CreateController(data, data.Actor.Id);

        var result = await controller.ChangeCrossPortfolioEdit(data.Target.Id, new UsersController.UpdateCrossPortfolioEditRequest(true), default);

        Assert.IsType<ConflictObjectResult>(result);
        Assert.Single(data.Events);
    }

    [Fact]
    public async Task ActiveCoordinatorPermissionCanBeChangedThroughTheController()
    {
        var data = new TestData();
        var controller = CreateController(data, data.Actor.Id);

        var result = await controller.ChangeCrossPortfolioEdit(data.Target.Id, new UsersController.UpdateCrossPortfolioEditRequest(true), default);

        Assert.IsType<NoContentResult>(result);
        Assert.True(data.Target.CanEditAcrossPortfolios);
        Assert.Single(data.Events);
    }

    [Fact]
    public async Task UserListIncludesTheCrossPortfolioPermissionState()
    {
        var data = new TestData();
        data.Target.CanEditAcrossPortfolios = true;
        var controller = CreateController(data);

        var result = Assert.IsType<OkObjectResult>(await controller.List(default));
        var users = Assert.IsAssignableFrom<IEnumerable<object>>(result.Value);
        var target = Assert.Single(users.Where(user => (Guid)user.GetType().GetProperty("Id")!.GetValue(user)! == data.Target.Id));
        Assert.Equal(true, target.GetType().GetProperty("CanEditAcrossPortfolios")!.GetValue(target));
    }

    private static UsersController CreateController(TestData data, Guid? actorId = null)
    {
        var service = new SetCrossPortfolioEditService(data, data, data, data);
        var controller = new UsersController(data, null!, null!, null!, null!, service);
        Claim[] claims = actorId is Guid id ? [new Claim(ClaimTypes.NameIdentifier, id.ToString())] : Array.Empty<Claim>();
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test")) }
        };
        return controller;
    }

    private sealed class TestData : IUserAccountRepository, IIdentityUnitOfWork, ISecurityEventSink, IClock
    {
        public UserAccount Actor { get; } = new() { Id = Guid.NewGuid(), Email = "admin@example.test", Role = UserRole.SuperAdmin, Status = UserAccountStatus.Active, PasswordHash = "synthetic-hash", CreatedAtUtc = DateTimeOffset.UnixEpoch };
        public UserAccount Target { get; } = new() { Id = Guid.NewGuid(), Email = "coord@example.test", Role = UserRole.Coordination, Status = UserAccountStatus.Active, PasswordHash = "synthetic-hash", CreatedAtUtc = DateTimeOffset.UnixEpoch };
        public List<SecurityEvent> Events { get; } = [];
        public DateTimeOffset UtcNow => DateTimeOffset.Parse("2026-01-01T00:00:00Z");

        public Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult<UserAccount?>(id == Actor.Id ? Actor : id == Target.Id ? Target : null);
        public Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IReadOnlyList<UserAccount>> ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<UserAccount>>([Actor, Target]);
        public Task<int> CountActiveSuperAdminsAsync(CancellationToken cancellationToken) => Task.FromResult(1);
        public Task AddAsync(UserAccount account, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task UpdateAsync(UserAccount account, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<IdentityResult> ExecuteAtomicallyAsync(Func<CancellationToken, Task<IdentityResult>> operation, CancellationToken cancellationToken) => operation(cancellationToken);
        public Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken) { Events.Add(securityEvent); return Task.CompletedTask; }
    }
}
