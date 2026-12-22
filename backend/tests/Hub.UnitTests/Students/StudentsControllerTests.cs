using System.Security.Claims;
using Hub.Api.Controllers;
using Hub.Business.Students;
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
    public async Task UnsupportedFilterReturnsBadRequest()
    {
        var controller = ControllerWithRole(nameof(UserRole.SuperAdmin));
        Assert.IsType<BadRequestObjectResult>(await controller.List("invalid"));
    }

    [Fact]
    public async Task UnknownStudentReturnsNotFound()
    {
        var controller = ControllerWithRole(nameof(UserRole.Coordination));
        Assert.IsType<NotFoundResult>(await controller.Get(Guid.NewGuid(), default));
    }

    private static StudentsController ControllerWithRole(string role)
    {
        var fake = new EmptyData();
        var controller = new StudentsController(new StudentDirectoryService(fake, fake, fake));
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "test"))
            }
        };
        return controller;
    }

    private sealed class EmptyData : IStudentDirectoryRepository, IStudentStateReader, IStudentProfileReader
    {
        public Task<IReadOnlyList<StudentReference>> ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<StudentReference>>([]);
        public Task<StudentReference?> FindAsync(Guid studentId, CancellationToken cancellationToken) => Task.FromResult<StudentReference?>(null);
        public Task<string?> ReadStateAsync(string hubspotDealId, CancellationToken cancellationToken) => Task.FromResult<string?>(null);
        public Task<StudentProfile> ReadAsync(string hubspotDealId, string hubspotContactId, CancellationToken cancellationToken) => throw new InvalidOperationException();
    }
}
