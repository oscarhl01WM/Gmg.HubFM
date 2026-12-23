using Hub.Api.Controllers;
using Hub.Business.Coverages;
using Hub.Models.Enums;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace Hub.UnitTests.Coverages;

public sealed class CoveragesControllerTests
{
    [Fact]
    public async Task CreateWithoutActorIsUnauthorized()
    {
        var fixture = new CoverageTestFixture();
        var controller = new CoveragesController(fixture.Service)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };
        var result = await controller.Create(new CreateCoverageRequest(Guid.NewGuid(), Guid.NewGuid(),
            new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 2)), default);
        Assert.IsType<UnauthorizedResult>(result);
        Assert.Empty(fixture.Coverages);
    }
    [Fact]
    public async Task CreateReturnsCreatedForValidSessionAndBadRequestForInvalidDates()
    {
        var f = new CoverageTestFixture();
        var actor = f.AddAccount();
        var delegated = f.AddAccount();
        var controller = Controller(f, actor.Id);
        var created = await controller.Create(new(null, delegated.Id, new(2026, 1, 1), new(2026, 1, 2)), default);
        Assert.IsType<CreatedAtActionResult>(created);
        var invalid = await controller.Create(new(null, delegated.Id, new(2026, 1, 2), new(2026, 1, 1)), default);
        Assert.IsType<BadRequestObjectResult>(invalid);
    }

    [Fact]
    public async Task CreateRejectsAnotherPortfolioAndInactiveDelegate()
    {
        var f = new CoverageTestFixture();
        var actor = f.AddAccount();
        var owner = f.AddAccount();
        var delegated = f.AddAccount(status: UserAccountStatus.Deactivated);
        var controller = Controller(f, actor.Id);
        Assert.IsType<ForbidResult>(await controller.Create(new(owner.Id, delegated.Id, new(2026, 1, 1), new(2026, 1, 2)), default));
        Assert.IsType<ConflictObjectResult>(await controller.Create(new(null, delegated.Id, new(2026, 1, 1), new(2026, 1, 2)), default));
        Assert.Empty(f.Coverages);
    }

    [Fact]
    public void MutationBodiesRejectUnknownFields()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<UpdateCoverageDatesRequest>("{\"startDate\":\"2026-01-01\",\"endDate\":\"2026-01-02\",\"version\":\"AQ==\",\"delegateAccountId\":\"unexpected\"}", options));
    }

    [Fact]
    public async Task UnknownCoverageReturnsNotFound()
    {
        var f = new CoverageTestFixture();
        var actor = f.AddAccount();
        Assert.IsType<NotFoundResult>(await Controller(f, actor.Id).Get(Guid.NewGuid(), default));
        Assert.Equal(SecurityEventOutcome.Denied, Assert.Single(f.Events).Outcome);
    }

    [Fact]
    public async Task StaleVersionReturnsConflictWithoutChangingDates()
    {
        var f = new CoverageTestFixture();
        var actor = f.AddAccount();
        var delegated = f.AddAccount();
        var created = await f.Service.CreateAsync(actor.Id, new(null, delegated.Id, new(2026, 1, 1), new(2026, 1, 2)), default);
        var result = await Controller(f, actor.Id).UpdateDates(created.Value!.Id, new(new(2026, 1, 1), new(2026, 1, 3), "Ag=="), default);
        Assert.IsType<ConflictObjectResult>(result);
        Assert.Equal(new DateOnly(2026, 1, 2), Assert.Single(f.Coverages).EndDate);
    }
    private static CoveragesController Controller(CoverageTestFixture f, Guid actorId) => new(f.Service)
    {
        ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, actorId.ToString())], "test")),
            },
        },
    };
}
