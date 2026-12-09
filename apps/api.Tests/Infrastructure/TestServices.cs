using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GroceryList.Api.Tests.Infrastructure;

/// <summary>Service overrides for the API under test.</summary>
internal static class TestServices
{
    public static void Configure(IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.RemoveAll<ICurrentUser>();
        services.AddScoped<ICurrentUser, TestCurrentUser>();

        services.AddSingleton<IStartupFilter, TestEndpoints>();
    }
}

/// <summary>
/// Reads the user id from a test-only header, so tests running in parallel can each act as their own user.
/// </summary>
internal sealed class TestCurrentUser(IHttpContextAccessor http) : ICurrentUser
{
    public const string Header = "X-Test-User-Id";

    public Guid UserId =>
        Guid.TryParse(http.HttpContext?.Request.Headers[Header].ToString(), out var id)
            ? id
            : throw new InvalidOperationException($"This request needs a user: use ApiFixture.ClientFor(userId), which sets {Header}.");
}

/// <summary>
/// Endpoints that exist only in tests, added after the app's own pipeline so they
/// run behind the same middleware (request id, exception handler) as real endpoints.
/// </summary>
internal sealed class TestEndpoints : IStartupFilter
{
    public const string Throw = "/__test/throw";

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        next(app);
        app.Map(Throw, branch => branch.Run(_ => throw new InvalidOperationException("Thrown by a test endpoint.")));
    };
}
