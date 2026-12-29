using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProtectYou.Claims.Application.Abstractions;
using ProtectYou.Claims.Application.Services;
using ProtectYou.Claims.Infrastructure.Documents;

namespace ProtectYou.Claims.Infrastructure.Persistence;

public static class ClaimsInfrastructureExtensions
{
    public static IServiceCollection AddClaimsInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("ClaimsDatabase") ?? "Data Source=App_Data/claims.db";
        var connectionBuilder = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(connectionString);
        if (connectionBuilder.DataSource != ":memory:" && !Path.IsPathRooted(connectionBuilder.DataSource))
            connectionBuilder.DataSource = LocalPaths.Resolve(connectionBuilder.DataSource);
        connectionString = connectionBuilder.ToString();
        var databasePath = connectionBuilder.DataSource;
        if (databasePath != ":memory:" && !string.IsNullOrWhiteSpace(databasePath))
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(databasePath))!);

        var documentRoot = LocalPaths.Resolve(configuration["DocumentStorage:RootPath"] ?? "App_Data/documents");
        Directory.CreateDirectory(documentRoot);
        services.AddDbContext<ClaimsDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<ClaimsRepository>();
        services.AddScoped<IClaimRepository>(provider => provider.GetRequiredService<ClaimsRepository>());
        services.AddScoped<IClaimsReadRepository>(provider => provider.GetRequiredService<ClaimsRepository>());
        services.AddSingleton<IClaimDocumentStorage>(_ => new LocalClaimDocumentStorage(documentRoot));
        services.AddScoped<IClaimsQueryService, ClaimsQueryService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IClaimStatusService, ClaimStatusService>();
        services.AddScoped<IClaimNotesActivityService, ClaimNotesActivityService>();
        services.AddScoped<IClaimDocumentsService, ClaimDocumentsService>();
        services.AddScoped<ClaimsDatabaseInitializer>();
        return services;
    }
}

public sealed class ClaimsDatabaseInitializer(ClaimsDbContext db)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await db.Database.MigrateAsync(cancellationToken);
    }
}

internal static class LocalPaths
{
    public static string Resolve(string relativePath)
    {
        foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            var directory = new DirectoryInfo(start);
            while (directory is not null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "ProtectYou.Claims.sln")))
                    return Path.GetFullPath(Path.Combine(directory.FullName, relativePath));
                directory = directory.Parent;
            }
        }

        return Path.GetFullPath(relativePath);
    }
}
