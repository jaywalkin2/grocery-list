using GroceryList.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(GroceryList.Api.Tests.Infrastructure.ApiFixture))]

namespace GroceryList.Api.Tests.Infrastructure;

/// <summary>
/// One Postgres container and one API host for the whole test run.
///
/// Tests stay independent without truncating tables: every query is owner-scoped,
/// so each test creates its own user and only ever sees its own data.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    // Same major version as docker-compose.yml.
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18").Build();
    private ApiFactory? _factory;

    public ApiFactory Factory => _factory ?? throw new InvalidOperationException("The fixture hasn't started.");

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();

        // Applying migrations here is fine: the rule is only that the app never does it at startup.
        // It also proves the migrations apply cleanly to an empty database.
        await using (var db = CreateDbContext())
        {
            await db.Database.MigrateAsync();
        }

        _factory = new ApiFactory(_postgres.GetConnectionString());
    }

    public async ValueTask DisposeAsync()
    {
        if (_factory is not null) await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    /// <summary>A context on the test database, for arranging data and checking it directly.</summary>
    public AppDbContext CreateDbContext() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseNpgsql(_postgres.GetConnectionString())
        .UseSnakeCaseNamingConvention()
        .Options);

    /// <summary>Inserts a new user straight into the database and returns its id.</summary>
    public async Task<Guid> CreateUserAsync(CancellationToken ct = default)
    {
        var id = Guid.CreateVersion7();
        await using var db = CreateDbContext();
        db.Users.Add(new User
        {
            Id = id,
            Email = $"{id:N}@example.test",
            PasswordHash = "!",
            CreatedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync(ct);
        return id;
    }

    /// <summary>
    /// A client whose requests are made as the given user.
    /// Phase 3 changes this to log in and send a real JWT; the tests stay the same.
    /// </summary>
    public HttpClient ClientFor(Guid userId)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestCurrentUser.Header, userId.ToString());
        return client;
    }

    /// <summary>A client with no user, for public endpoints.</summary>
    public HttpClient AnonymousClient() => Factory.CreateClient();
}

public sealed class ApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Not Development: appsettings.Development.json holds the dev database's connection string.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", connectionString);
        // Keep test output readable: only warnings and errors from the app.
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
        builder.ConfigureTestServices(TestServices.Configure);
    }
}
