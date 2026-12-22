using System.Security.Claims;
using System.Text.Json;
using Hub.Api.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Hub.UnitTests.Identity;

public sealed class SessionControllerTests
{
    [Fact]
    public void Current_ReturnsAuthenticatedEmailRoleAndPasswordChangeStatus()
    {
        var context = new DefaultHttpContext();
        context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, "SuperAdmin")], "test"));
        context.Items["AuthenticatedEmail"] = "person@example.test";
        context.Items["MustChangePassword"] = true;
        var controller = new SessionController(null!, null!, null!, null!) { ControllerContext = new ControllerContext { HttpContext = context } };

        var result = Assert.IsType<OkObjectResult>(controller.Current());
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(result.Value));
        Assert.Equal("person@example.test", json.RootElement.GetProperty("email").GetString());
        Assert.Equal("SuperAdmin", json.RootElement.GetProperty("role").GetString());
        Assert.True(json.RootElement.GetProperty("mustChangePassword").GetBoolean());
        Assert.Equal(3, json.RootElement.EnumerateObject().Count());
    }
}
