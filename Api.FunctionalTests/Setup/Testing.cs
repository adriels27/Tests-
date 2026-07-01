using Api.Infrastructure.Data;
using Aspire.Hosting.Testing;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Respawn;

namespace Api.FunctionalTests;

[SetUpFixture]
public class Testing
{
    private static DistributedApplication? _appHost;
    private static string _connectionString = string.Empty;
    private static ApiWebApplicationFactory? _factory;
    private static IServiceScopeFactory _scopeFactory = null!;
    private static Respawner? _respawner;

    [OneTimeSetUp]
    public static async Task RunBeforeAnyTests()
    {
        var appBuilder =
            await DistributedApplicationTestingBuilder.CreateAsync<Projects.Api_Tests_AppHost>();
        _appHost = await appBuilder.BuildAsync();
        await _appHost.StartAsync();

        _connectionString = await _appHost.GetConnectionStringAsync("bdtest");
        if (
            !string.IsNullOrEmpty(_connectionString)
            && !_connectionString.Contains(
                "TrustServerCertificate",
                StringComparison.OrdinalIgnoreCase
            )
        )
        {
            _connectionString = $"{_connectionString};TrustServerCertificate=True;";
        }

        _factory = new ApiWebApplicationFactory(_connectionString);
        _scopeFactory = _factory.Services.GetRequiredService<IServiceScopeFactory>();

        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var retries = 60;
        while (retries > 0)
        {
            try
            {
                await context.Database.MigrateAsync();
                break;
            }
            catch (Exception) when (retries > 1)
            {
                retries--;
                await Task.Delay(2000);
            }
        }

        var respawnerRetries = 10;
        while (respawnerRetries > 0)
        {
            try
            {
                _respawner = await Respawner.CreateAsync(
                    _connectionString,
                    new RespawnerOptions { TablesToIgnore = ["__EFMigrationsHistory"] }
                );
                break;
            }
            catch (Exception) when (respawnerRetries > 1)
            {
                respawnerRetries--;
                await Task.Delay(2000);
            }
        }
    }

    [OneTimeTearDown]
    public static async Task RunAfterAllTests()
    {
        if (_factory != null)
        {
            await _factory.DisposeAsync();
        }

        if (_appHost != null)
        {
            await _appHost.DisposeAsync();
        }
    }

    public static async Task ResetStateAsync()
    {
        if (_respawner != null)
        {
            await _respawner.ResetAsync(_connectionString);
        }
    }

    public static HttpClient CreateHttpClient()
    {
        return _factory!.CreateClient();
    }

    public static async Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request)
    {
        using var scope = _scopeFactory.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        return await mediator.Send(request);
    }
}

public class ApiWebApplicationFactory : WebApplicationFactory<AppDbContext>
{
    private readonly string _connectionString;

    public ApiWebApplicationFactory(string connectionString)
    {
        _connectionString = connectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:bd", _connectionString);
    }
}
