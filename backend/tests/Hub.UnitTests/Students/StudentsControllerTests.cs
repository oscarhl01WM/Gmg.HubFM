using System.Security.Claims;
using Hub.Api.Controllers;
using Hub.Business.Authorization;
using Hub.Business.Identity;
using Hub.Business.Students;
using Hub.Models.Enums;
using Hub.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Hub.UnitTests.Students;

public sealed class StudentsControllerTests
{
    [Fact]
    public void ControllerRequiresBothApprovedRolesAndDoesNotCacheResponses()
    {
        var authorization = Assert.Single(typeof(StudentsController).GetCustomAttributes(typeof(AuthorizeAttribute), false).Cast<AuthorizeAttribute>());
        Assert.Equal("SuperAdmin,Coordination", authorization.Roles);
        var cache = Assert.Single(typeof(StudentsController).GetCustomAttributes(typeof(ResponseCacheAttribute), false).Cast<ResponseCacheAttribute>());
        Assert.True(cache.NoStore);
    }

    [Fact]
    public async Task MissingAuthenticatedActorIsRejectedBeforeReadingStudents()
    {
        var data = new TestData();
        var controller = Controller(data, null);

        Assert.IsType<ForbidResult>(await controller.List());
        Assert.Equal(0, data.StudentListReads);
        Assert.Equal(0, data.StateReads);
        Assert.Equal(0, data.ProfileReads);
    }

    [Fact]
    public async Task UnsupportedFilterReturnsBadRequestWithoutReadingDirectory()
    {
        var data = new TestData();
        var controller = Controller(data, data.Actor.Id);

        Assert.IsType<BadRequestObjectResult>(await controller.List("invalid"));
        Assert.Equal(0, data.StudentListReads);
    }

    [Fact]
    public async Task UnknownStudentReturnsNotFoundAfterResolvingServerActor()
    {
        var data = new TestData();
        var controller = Controller(data, data.Actor.Id);

        Assert.IsType<NotFoundResult>(await controller.Get(Guid.NewGuid(), default));
        Assert.Equal(1, data.ActorLookups);
        Assert.Equal(0, data.ProfileReads);
    }

    private static StudentsController Controller(TestData data, Guid? actorId)
    {
        var authorization = new BusinessAuthorizationService(data, data, data, data);
        var service = new StudentDirectoryService(data, data, data, authorization, new BusinessBatchAuthorizationService(authorization));
        var controller = new StudentsController(service);
        var claims = new List<Claim> { new(ClaimTypes.Role, nameof(UserRole.Coordination)) };
        if (actorId is Guid id) claims.Add(new Claim(ClaimTypes.NameIdentifier, id.ToString()));
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test")) }
        };
        return controller;
    }

    private sealed class TestData : IStudentDirectoryRepository, IStudentStateReader, IStudentProfileReader,
        IUserAccountRepository, ICoverageAuthorizationReader, ISecurityEventSink, IClock
    {
        public UserAccount Actor { get; } = new() { Id = Guid.NewGuid(), Email = "coord@example.test", Role = UserRole.Coordination, Status = UserAccountStatus.Active, PasswordHash = "synthetic-hash", CreatedAtUtc = DateTimeOffset.UnixEpoch };
        public int ActorLookups { get; private set; }
        public int StudentListReads { get; private set; }
        public int StateReads { get; private set; }
        public int ProfileReads { get; private set; }
        public DateTimeOffset UtcNow => DateTimeOffset.Parse("2026-01-01T00:00:00Z");

        Task<IReadOnlyList<StudentReference>> IStudentDirectoryRepository.ListAsync(CancellationToken cancellationToken)
        {
            StudentListReads++;
            return Task.FromResult<IReadOnlyList<StudentReference>>([]);
        }
        public Task<StudentReference?> FindAsync(Guid studentId, CancellationToken cancellationToken) => Task.FromResult<StudentReference?>(null);
        public Task<string?> ReadStateAsync(string hubspotDealId, CancellationToken cancellationToken) { StateReads++; return Task.FromResult<string?>("Activo"); }
        public Task<StudentProfile> ReadAsync(string hubspotDealId, string hubspotContactId, CancellationToken cancellationToken)
        { ProfileReads++; return Task.FromResult(new StudentProfile("Nombre", null, null, null, null)); }
        public Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken)
        { ActorLookups++; return Task.FromResult<UserAccount?>(id == Actor.Id ? Actor : null); }
        public Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken) => throw new NotSupportedException();
        Task<IReadOnlyList<UserAccount>> IUserAccountRepository.ListAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<int> CountActiveSuperAdminsAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task AddAsync(UserAccount account, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task UpdateAsync(UserAccount account, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<CoverageAuthorizationMatch?> FindActiveCoverageAsync(Guid delegateAccountId, Guid portfolioOwnerId, DateOnly localDate, CancellationToken cancellationToken) => Task.FromResult<CoverageAuthorizationMatch?>(null);
        public Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
