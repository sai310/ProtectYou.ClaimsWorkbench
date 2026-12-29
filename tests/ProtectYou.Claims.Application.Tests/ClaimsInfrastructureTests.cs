using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ProtectYou.Claims.Application.Contracts;
using ProtectYou.Claims.Application.Services;
using ProtectYou.Claims.Domain.Claims;
using ProtectYou.Claims.Domain.ValueObjects;
using ProtectYou.Claims.Infrastructure.Documents;
using ProtectYou.Claims.Infrastructure.Persistence;

namespace ProtectYou.Claims.Application.Tests;

public sealed class ClaimsInfrastructureTests
{
    [Fact]
    public async Task MigrationAndRepository_PersistRelationshipsAndGroupExposureByCurrency()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ClaimsDbContext>().UseSqlite(connection).Options;
        await using var db = new ClaimsDbContext(options);

        await db.Database.MigrateAsync();

        Assert.Equal(4, await db.Claims.CountAsync());
        Assert.Equal(4, await db.Claimants.CountAsync());
        Assert.Equal(4, await db.Policies.CountAsync());
        var repository = new ClaimsRepository(db);
        var dashboard = await repository.GetDashboardAsync(CancellationToken.None);
        Assert.Equal(1, dashboard.OpenCount);
        Assert.Equal(2, dashboard.InReviewCount);
        Assert.Equal(1, dashboard.ClosedCount);
        Assert.Equal(new[] { "EUR", "INR", "USD" }, dashboard.ExposureByCurrency.Select(x => x.CurrencyCode));
        Assert.Equal(12000m, dashboard.ExposureByCurrency.Single(x => x.CurrencyCode == "EUR").Amount);
        Assert.Equal(185000m, dashboard.ExposureByCurrency.Single(x => x.CurrencyCode == "INR").Amount);
        Assert.Equal(23000m, dashboard.ExposureByCurrency.Single(x => x.CurrencyCode == "USD").Amount);

        var page = await repository.SearchAsync(new ClaimSearchQuery(null, ClaimStatus.InReview, null), CancellationToken.None);
        Assert.Equal(2, page.TotalCount);
        Assert.All(page.Items, item => Assert.Equal(ClaimStatus.InReview, item.Status));
        var detail = await repository.GetDetailAsync(page.Items[0].Id, CancellationToken.None);
        Assert.NotNull(detail);
        Assert.NotNull(detail!.Claimant.FullName);
        Assert.NotNull(detail.Policy);
    }

    [Fact]
    public async Task ClaimantForeignKey_RejectsClaimWithMissingClaimant()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ClaimsDbContext>().UseSqlite(connection).Options;
        await using var db = new ClaimsDbContext(options);
        await db.Database.MigrateAsync();
        db.Claims.Add(CreateClaim(Guid.NewGuid()));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task ClaimVersion_IsOptimisticConcurrencyToken()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ClaimsDbContext>().UseSqlite(connection).Options;
        await using (var setup = new ClaimsDbContext(options))
        {
            await setup.Database.MigrateAsync();
        }

        await using var first = new ClaimsDbContext(options);
        await using var second = new ClaimsDbContext(options);
        var claimA = await first.Claims.SingleAsync(x => x.ClaimReference == "CLM-DEMO-2401");
        var claimB = await second.Claims.SingleAsync(x => x.ClaimReference == "CLM-DEMO-2401");
        claimA.TransitionTo(ClaimStatus.InReview);
        claimB.TransitionTo(ClaimStatus.InReview);

        await new ClaimsRepository(first).SaveChangesAsync(CancellationToken.None);
        await Assert.ThrowsAsync<ProtectYou.Claims.Application.Contracts.ApplicationConcurrencyException>(
            () => new ClaimsRepository(second).SaveChangesAsync(CancellationToken.None));
    }

    [Fact]
    public async Task LocalDocumentStorage_WritesReadsAndReportsMissingFiles()
    {
        var root = Path.Combine(Path.GetTempPath(), "protectyou-claims-tests", Guid.NewGuid().ToString("N"));
        var storage = new LocalClaimDocumentStorage(root);
        var key = Guid.NewGuid();
        var bytes = new byte[] { 4, 8, 15, 16, 23, 42 };
        await storage.WriteAsync(key, new MemoryStream(bytes), bytes.Length, CancellationToken.None);

        await using (var stored = await storage.OpenReadAsync(key, CancellationToken.None))
        {
            Assert.NotNull(stored);
            using var output = new MemoryStream();
            await stored!.CopyToAsync(output);
            Assert.Equal(bytes, output.ToArray());
        }
        Assert.Null(await storage.OpenReadAsync(Guid.NewGuid(), CancellationToken.None));
        await storage.DeleteAsync(key, CancellationToken.None);
        Directory.Delete(root, recursive: true);
    }

    [Fact]
    public async Task LocalDocumentStorage_RejectsOversizeOrMismatchedContentAndRemovesPartialFile()
    {
        var root = Path.Combine(Path.GetTempPath(), "protectyou-claims-tests", Guid.NewGuid().ToString("N"));
        var storage = new LocalClaimDocumentStorage(root);
        var key = Guid.NewGuid();
        await Assert.ThrowsAsync<ApplicationValidationException>(() =>
            storage.WriteAsync(key, new MemoryStream(new byte[] { 1, 2 }), 1, CancellationToken.None));
        Assert.Null(await storage.OpenReadAsync(key, CancellationToken.None));
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }

    [Fact]
    public async Task ClaimsQueryService_RejectsInvalidPaging()
    {
        var service = new ClaimsQueryService(null!);

        await Assert.ThrowsAsync<ApplicationValidationException>(() =>
            service.SearchAsync(new ClaimSearchQuery(null, null, null, Page: 0)));
        await Assert.ThrowsAsync<ApplicationValidationException>(() =>
            service.SearchAsync(new ClaimSearchQuery(null, null, null, PageSize: 101)));
    }

    private static Claim CreateClaim(Guid claimantId) => new(
        Guid.NewGuid(), "CLM-ORPHAN", ClaimType.Motor, "Fictional test", DateTimeOffset.UtcNow,
        "adjuster.test", claimantId, null, new LiabilityExposure(10m, CurrencyCode.Create("USD")));
}
