using Hub.Api.Controllers;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Hub.UnitTests;

public sealed class HealthControllerTests
{
    [Fact]
    public void Get_ReturnsHealthyStatus()
    {
        var controller = new HealthController();

        var action = controller.Get();

        var result = Assert.IsType<OkObjectResult>(action.Result);
        var status = Assert.IsType<HealthStatus>(result.Value);
        Assert.Equal("healthy", status.Status);
    }
}

