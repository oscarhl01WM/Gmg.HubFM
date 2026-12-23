using System.Security.Claims;
using System.Text.Json;
using Hub.Api.Controllers;
using Hub.Business.Authorization;
using Hub.Business.Identity;
using Hub.Business.Students;
using Hub.Models.Identity;
using Hub.Models.Enums;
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
    public async Task InvalidRoleIsRejectedBeforeReading()
    {
        var controller = ControllerWithRole("otro");
        Assert.IsType<ForbidResult>(await controller.List());
    }

    [Fact]
    public async Task MissingAuthenticatedActorIsRejectedBeforeReadingStudents()
    {
        var data = new FakeData([]);
        var controller = ControllerWithRole("sin-actor", data);

        Assert.IsType<ForbidResult>(await controller.List());
        Assert.Equal(0, data.StateReads);
        Assert.Equal(0, data.ProfileReads);
    }

    [Fact]
    public async Task ListPassesColumnFiltersToTheService()
    {
        var student = new StudentReference(Guid.NewGuid(), "deal-a", "contact-a");
        var data = new FakeData([student]);
        data.States["deal-a"] = "Activo";
        var controller = ControllerWithRole(nameof(UserRole.SuperAdmin), data);

        var response = Assert.IsType<OkObjectResult>(await controller.List(filters: new Dictionary<string, string> { ["name"] = "no coincide" }));

        Assert.Empty(Assert.IsType<StudentDirectoryPage>(response.Value).Items);
    }

    [Fact]
    public async Task UnsupportedFilterReturnsBadRequest()
    {
        var controller = ControllerWithRole(nameof(UserRole.SuperAdmin));
        Assert.IsType<BadRequestObjectResult>(await controller.List("invalid"));
    }

    [Fact]
    public async Task CoordinationUsesEmailFromAuthenticatedSessionAndDoesNotExposeOwnerId()
    {
        var student = new StudentReference(Guid.NewGuid(), "deal-a", "contact-a");
        var data = new FakeData([student]);
        data.States["deal-a"] = "Activo";
        data.Profiles["deal-a"] = new StudentProfile("Nombre", "Apellido", "cédula sintética", "contacto@example.test",
            "8000", "Área", null, true, "Coordinación", "owner-interno");
        var controller = ControllerWithRole(nameof(UserRole.Coordination), data, "coord@example.test");

        var response = Assert.IsType<OkObjectResult>(await controller.List());
        var result = Assert.IsType<StudentDirectoryPage>(response.Value);
        var payload = JsonSerializer.Serialize(result);

        Assert.Equal("coord@example.test", Assert.Single(data.OwnerLookupEmails));
        Assert.Equal("Coordinación", result.SelectedCoordination);
        Assert.DoesNotContain("owner-interno", payload);
        Assert.DoesNotContain("coord@example.test", payload);
        Assert.DoesNotContain("contacto@example.test", payload);
        Assert.DoesNotContain("8000", payload);
    }

    [Fact]
    public async Task CoordinationWithoutAuthenticatedEmailReturnsUnavailable()
    {
        var data = new FakeData([new StudentReference(Guid.NewGuid(), "deal-a", "contact-a")]);
        var controller = ControllerWithRole(nameof(UserRole.Coordination), data);

        var result = Assert.IsType<ObjectResult>(await controller.List());

        Assert.Equal(StatusCodes.Status503ServiceUnavailable, result.StatusCode);
    }

    [Fact]
    public async Task ProfileIncludesContactFieldsWithoutCrmIdentifiers()
    {
        var student = new StudentReference(Guid.NewGuid(), "deal-a", "contact-a");
        var data = new FakeData([student]);
        data.States["deal-a"] = "Activo";
        data.Profiles["deal-a"] = new StudentProfile("Nombre", "Apellido", "cédula sintética", "contacto@example.test",
            "8000", "Área", null, null, "Coordinación", "owner-interno");
        var controller = ControllerWithRole(nameof(UserRole.SuperAdmin), data);

        var response = Assert.IsType<OkObjectResult>(await controller.Get(student.Id, default));
        var result = Assert.IsType<StudentProfileItem>(response.Value);
        var payload = JsonSerializer.Serialize(result);

        Assert.Equal("Nombre Apellido", result.Name);
        Assert.Equal("contacto@example.test", result.Email);
        Assert.Equal("8000", result.Phone);
        Assert.DoesNotContain("owner-interno", payload);
        Assert.DoesNotContain("deal-a", payload);
        Assert.DoesNotContain("contact-a", payload);
    }

    [Fact]
    public async Task UnknownStudentReturnsNotFound()
    {
        var controller = ControllerWithRole(nameof(UserRole.Coordination), email: "coord@example.test");
        Assert.IsType<NotFoundResult>(await controller.Get(Guid.NewGuid(), default));
    }

    private static StudentsController ControllerWithRole(string role, FakeData? data = null, string? email = null)
    {
        data ??= new FakeData([]);
        var authorization = new BusinessAuthorizationService(data, data, data, data);
        var service = new StudentDirectoryService(data, data, data, data, authorization, new BusinessBatchAuthorizationService(authorization));
        var controller = new StudentsController(service);
        data.ActorRole = Enum.TryParse<UserRole>(role, out var parsed) ? parsed : (UserRole)99;
        var claims = new List<Claim> { new(ClaimTypes.Role, role) };
        if (role != "sin-actor") claims.Add(new Claim(ClaimTypes.NameIdentifier, data.ActorId.ToString()));
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"))
        };
        if (email is not null) context.Items["AuthenticatedEmail"] = email;
        controller.ControllerContext = new ControllerContext { HttpContext = context };
        return controller;
    }

    private sealed class FakeData(IReadOnlyList<StudentReference> items) : IStudentDirectoryRepository,
        IStudentStateReader, IStudentProfileReader, IStudentOwnerLookup, IUserAccountRepository,
        ICoverageAuthorizationReader, ISecurityEventSink, IClock
    {
        public Guid ActorId { get; } = Guid.NewGuid();
        public UserRole ActorRole { get; set; }
        public DateTimeOffset UtcNow => DateTimeOffset.UnixEpoch;
        public int StateReads { get; private set; }
        public int ProfileReads { get; private set; }
        public List<SecurityEvent> Events { get; } = [];
        public Dictionary<string, string?> States { get; } = new();
        public Dictionary<string, StudentProfile> Profiles { get; } = new();
        public List<string> OwnerLookupEmails { get; } = [];
        public Task<IReadOnlyList<StudentReference>> ListAsync(CancellationToken cancellationToken) => Task.FromResult(items);
        public Task<StudentReference?> FindAsync(Guid studentId, CancellationToken cancellationToken) => Task.FromResult(items.SingleOrDefault(item => item.Id == studentId));
        public Task<string?> ReadStateAsync(string hubspotDealId, CancellationToken cancellationToken)
        { StateReads++; return Task.FromResult(States.GetValueOrDefault(hubspotDealId)); }
        public Task<StudentProfile> ReadAsync(string hubspotDealId, string hubspotContactId, CancellationToken cancellationToken)
        { ProfileReads++; return Task.FromResult(Profiles.GetValueOrDefault(hubspotDealId) ?? new StudentProfile("Nombre", "Apellido", null,
                null, null, null, null, null)); }
        public Task<StudentProfile> ReadDirectoryAsync(string hubspotDealId, string hubspotContactId, CancellationToken cancellationToken) =>
            ReadAsync(hubspotDealId, hubspotContactId, cancellationToken);
        public Task<StudentOwner?> FindByEmailAsync(string email, CancellationToken cancellationToken)
        {
            OwnerLookupEmails.Add(email);
            return Task.FromResult<StudentOwner?>(new("owner-interno", "Coordinación", email));
        }
        public Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult<UserAccount?>(id != ActorId ? null : new UserAccount
        { Id = ActorId, Email = "coord@example.test", Role = ActorRole, Status = UserAccountStatus.Active, PasswordHash = "synthetic-hash", CreatedAtUtc = UtcNow });
        Task<UserAccount?> IUserAccountRepository.FindByEmailAsync(string email, CancellationToken cancellationToken) => throw new NotSupportedException();
        Task<IReadOnlyList<UserAccount>> IUserAccountRepository.ListAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<int> CountActiveSuperAdminsAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task AddAsync(UserAccount account, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task UpdateAsync(UserAccount account, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<CoverageAuthorizationMatch?> FindActiveCoverageAsync(Guid delegateAccountId, Guid portfolioOwnerId, DateOnly localDate, CancellationToken cancellationToken) => Task.FromResult<CoverageAuthorizationMatch?>(null);
        public Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken)
        { Events.Add(securityEvent); return Task.CompletedTask; }
    }
}
