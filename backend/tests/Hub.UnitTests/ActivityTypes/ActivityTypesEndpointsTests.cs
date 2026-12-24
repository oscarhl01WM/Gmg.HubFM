using Hub.Api.ActivityTypes;
using Hub.Api.Controllers;
using Hub.Business.ActivityTypes;
using Hub.Models.ActivityTypes;
using System.Net;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Hub.UnitTests.ActivityTypes;

public sealed class ActivityTypesEndpointsTests
{
    [Fact]
    public void ControllerRequiresSuperAdmin()
    {
        var authorization = Assert.Single(typeof(ActivityTypesController).GetCustomAttributes(typeof(AuthorizeAttribute), true));
        Assert.Equal("SuperAdmin", ((AuthorizeAttribute)authorization).Roles);
    }

    [Fact]
    public void ControllerDoesNotExposeAnOperationToChangeTheOriginOfAnExistingProperty()
    {
        var methods = typeof(ActivityTypesController).GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly);
        Assert.DoesNotContain(methods, method => method.GetCustomAttributes(typeof(HttpPutAttribute), true).Length > 0 ||
            method.GetCustomAttributes(typeof(HttpPatchAttribute), true).Length > 0);
    }

    [Fact]
    public async Task AuthorizationChallengesAnonymousAndForbidsOtherRoles()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization();
        using var provider = services.BuildServiceProvider();
        var evaluator = new PolicyEvaluator(provider.GetRequiredService<IAuthorizationService>());
        var policy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().RequireRole("SuperAdmin").Build();
        var anonymous = new DefaultHttpContext { RequestServices = provider };
        var challenged = await evaluator.AuthorizeAsync(policy, AuthenticateResult.NoResult(), anonymous, null);
        Assert.True(challenged.Challenged);

        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, "Coordination")], "test"));
        var authenticated = new DefaultHttpContext { RequestServices = provider, User = user };
        var ticket = AuthenticateResult.Success(new AuthenticationTicket(user, "test"));
        var forbidden = await evaluator.AuthorizeAsync(policy, ticket, authenticated, null);
        Assert.True(forbidden.Forbidden);
    }

    [Fact]
    public async Task LookupUsesMetadataClientAndReturnsProperty()
    {
        var handler = new MetadataHandler();
        var reader = new HubSpotPropertyClient(new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") });
        var repository = new Repository();
        var controller = new ActivityTypesController(new CreateActivityTypeService(reader, repository), new ActivityTypeQueryService(repository));

        var result = Assert.IsType<OkObjectResult>(await controller.FindProperty("campo", default));

        Assert.Equal("campo", Assert.IsType<HubSpotPropertyMetadata>(result.Value).InternalName);
        Assert.Equal("/crm/v3/properties/deals/campo", handler.Path);
    }

    [Theory]
    [InlineData(PropertyLookupStatus.InvalidInput, 400)]
    [InlineData(PropertyLookupStatus.NotFound, 404)]
    [InlineData(PropertyLookupStatus.Unsupported, 422)]
    [InlineData(PropertyLookupStatus.InvalidResponse, 502)]
    [InlineData(PropertyLookupStatus.Unavailable, 503)]
    public async Task LookupReturnsSafeErrors(PropertyLookupStatus status, int expected)
    {
        var controller = Controller(new Reader { Status = status }, new Repository());
        var result = Assert.IsAssignableFrom<ObjectResult>(await controller.FindProperty("campo", default));
        Assert.Equal(expected, result.StatusCode);
        Assert.DoesNotContain("token", result.Value!.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreatesListsAndReadsUsingPublicContracts()
    {
        var repository = new Repository();
        var controller = Controller(new Reader(), repository);
        var empty = Assert.IsType<OkObjectResult>(await controller.List(default));
        Assert.Empty(Assert.IsAssignableFrom<IReadOnlyList<ActivityTypeSummary>>(empty.Value));

        var created = Assert.IsType<CreatedAtActionResult>(await controller.Create(new() { InternalName = "campo" }, default));
        var detail = Assert.IsType<ActivityTypeDetail>(created.Value);
        Assert.Equal("campo", detail.InternalName);
        Assert.Equal(nameof(ActivityTypesController.FindById), created.ActionName);
        var list = Assert.IsType<OkObjectResult>(await controller.List(default));
        Assert.Single(Assert.IsAssignableFrom<IReadOnlyList<ActivityTypeSummary>>(list.Value));
        Assert.IsType<OkObjectResult>(await controller.FindById(detail.Id, default));
        Assert.IsType<NotFoundObjectResult>(await controller.FindById(Guid.NewGuid(), default));
    }

    [Fact]
    public async Task DuplicateCreationReturnsConflict()
    {
        var controller = Controller(new Reader(), new Repository { WriteResult = ActivityTypeWriteResult.DuplicateRemoteProperty });
        Assert.IsType<ConflictObjectResult>(await controller.Create(new() { InternalName = "campo" }, default));
    }

    private static ActivityTypesController Controller(Reader reader, Repository repository) =>
        new(new CreateActivityTypeService(reader, repository), new ActivityTypeQueryService(repository));

    private sealed class MetadataHandler : HttpMessageHandler
    {
        public string? Path { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Path = request.RequestUri?.AbsolutePath;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"name\":\"campo\",\"label\":\"Campo\",\"type\":\"string\",\"fieldType\":\"text\"}", Encoding.UTF8, "application/json")
            });
        }
    }

    private sealed class Reader : IActivityTypePropertyReader
    {
        public int Calls { get; private set; }
        public PropertyLookupStatus Status { get; init; } = PropertyLookupStatus.Found;
        public Task<PropertyLookupResult> FindAsync(string internalName, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(Status == PropertyLookupStatus.Found
                ? new PropertyLookupResult(Status, new("campo", "Campo", "text", null))
                : new PropertyLookupResult(Status, null));
        }
    }

    private sealed class Repository : IActivityTypeRepository
    {
        private ActivityType? item;
        public ActivityTypeWriteResult WriteResult { get; init; } = ActivityTypeWriteResult.Saved;
        public Task<IReadOnlyList<ActivityType>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ActivityType>>(item is null ? [] : [item]);
        public Task<ActivityType?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(item?.Id == id ? item : null);
        public Task<ActivityTypeWriteResult> CreateAsync(ActivityType activityType, IReadOnlyList<string> remotePropertyInternalNames, CancellationToken cancellationToken)
        {
            if (WriteResult == ActivityTypeWriteResult.Saved) item = activityType;
            return Task.FromResult(WriteResult);
        }
        public Task<ActivityTypeWriteResult> UpdateAsync(ActivityType activityType, byte[] expectedVersion, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
