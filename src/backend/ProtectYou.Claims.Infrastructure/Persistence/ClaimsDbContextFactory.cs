using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ProtectYou.Claims.Infrastructure.Persistence;

public sealed class ClaimsDbContextFactory : IDesignTimeDbContextFactory<ClaimsDbContext>
{
    public ClaimsDbContext CreateDbContext(string[] args)
    {
        var databasePath = LocalPaths.Resolve("App_Data/claims.db");
        Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
        var connectionString = $"Data Source={databasePath}";
        var options = new DbContextOptionsBuilder<ClaimsDbContext>().UseSqlite(connectionString).Options;
        return new ClaimsDbContext(options);
    }
}
