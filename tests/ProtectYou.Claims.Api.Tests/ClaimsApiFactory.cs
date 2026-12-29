using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using ProtectYou.Claims.Application.Abstractions;
using ProtectYou.Claims.Infrastructure.Documents;
using ProtectYou.Claims.Infrastructure.Persistence;

namespace ProtectYou.Claims.Api.Tests;

internal sealed class ClaimsApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection;
    private readonly string _documentRoot;

    public ClaimsApiFactory()
    {
        _connection = new SqliteConnection($"Data Source=claims-api-tests-{Guid.NewGuid():N};Mode=Memory;Cache=Shared");
        _connection.Open();
        _documentRoot = Path.Combine(Path.GetTempPath(), "protectyou-claims-api-tests", Guid.NewGuid().ToString("N"));
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureLogging(logging => logging.ClearProviders());
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ClaimsDbContext>();
            services.RemoveAll<DbContextOptions<ClaimsDbContext>>();
            services.AddDbContext<ClaimsDbContext>(options => options.UseSqlite(_connection));
            services.RemoveAll<IClaimDocumentStorage>();
            services.AddSingleton<IClaimDocumentStorage>(new LocalClaimDocumentStorage(_documentRoot));
        });
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _connection.DisposeAsync();
        if (Directory.Exists(_documentRoot)) Directory.Delete(_documentRoot, recursive: true);
    }
}
