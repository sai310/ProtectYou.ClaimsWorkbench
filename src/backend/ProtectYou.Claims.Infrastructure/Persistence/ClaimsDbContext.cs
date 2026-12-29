using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ProtectYou.Claims.Domain.Activity;
using ProtectYou.Claims.Domain.Claimants;
using ProtectYou.Claims.Domain.Claims;
using ProtectYou.Claims.Domain.Documents;
using ProtectYou.Claims.Domain.Notes;
using ProtectYou.Claims.Domain.Policies;
using ProtectYou.Claims.Domain.ValueObjects;

namespace ProtectYou.Claims.Infrastructure.Persistence;

internal static class ClaimsValueConverters
{
    public static readonly ValueConverter<DateTimeOffset, long> UtcDateTimeOffset = new(
        value => value.UtcDateTime.Ticks,
        ticks => new DateTimeOffset(new DateTime(ticks, DateTimeKind.Utc)));
}

public sealed class ClaimsDbContext(DbContextOptions<ClaimsDbContext> options) : DbContext(options)
{
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<Claimant> Claimants => Set<Claimant>();
    public DbSet<Policy> Policies => Set<Policy>();
    public DbSet<ClaimNote> ClaimNotes => Set<ClaimNote>();
    public DbSet<ClaimActivity> ClaimActivities => Set<ClaimActivity>();
    public DbSet<ClaimDocument> ClaimDocuments => Set<ClaimDocument>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new ClaimantConfiguration());
        modelBuilder.ApplyConfiguration(new PolicyConfiguration());
        modelBuilder.ApplyConfiguration(new ClaimConfiguration());
        modelBuilder.ApplyConfiguration(new ClaimNoteConfiguration());
        modelBuilder.ApplyConfiguration(new ClaimActivityConfiguration());
        modelBuilder.ApplyConfiguration(new ClaimDocumentConfiguration());
    }
}

internal sealed class ClaimantConfiguration : IEntityTypeConfiguration<Claimant>
{
    public void Configure(EntityTypeBuilder<Claimant> builder)
    {
        builder.ToTable("Claimants");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FullName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(320);
        builder.Property(x => x.Phone).HasMaxLength(50);
    }
}

internal sealed class PolicyConfiguration : IEntityTypeConfiguration<Policy>
{
    public void Configure(EntityTypeBuilder<Policy> builder)
    {
        builder.ToTable("Policies");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PolicyReference).HasMaxLength(100).IsRequired();
        builder.HasIndex(x => x.PolicyReference).IsUnique();
    }
}

internal sealed class ClaimConfiguration : IEntityTypeConfiguration<Claim>
{
    public void Configure(EntityTypeBuilder<Claim> builder)
    {
        builder.ToTable("Claims");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.ClaimReference).IsUnique();
        builder.Property(x => x.ClaimReference).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Summary).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.AssignedAdjuster).HasMaxLength(200).IsRequired();
        builder.Property(x => x.ReportedAt).HasConversion(ClaimsValueConverters.UtcDateTimeOffset);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasOne<Claimant>().WithMany().HasForeignKey(x => x.ClaimantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Policy>().WithMany().HasForeignKey(x => x.PolicyId).OnDelete(DeleteBehavior.Restrict);

        builder.OwnsOne(x => x.OutstandingLiability, exposure =>
        {
            exposure.Property(x => x.Amount).HasColumnName("OutstandingLiabilityAmount").HasPrecision(18, 2).IsRequired();
            exposure.OwnsOne(x => x.Currency, currency =>
            {
                currency.Property(x => x.Value).HasField("<Value>k__BackingField")
                    .UsePropertyAccessMode(PropertyAccessMode.FieldDuringConstruction)
                    .HasColumnName("OutstandingLiabilityCurrencyCode").HasMaxLength(3).IsRequired();
            });
        });
        builder.Navigation(x => x.OutstandingLiability).IsRequired();
    }
}

internal sealed class ClaimNoteConfiguration : IEntityTypeConfiguration<ClaimNote>
{
    public void Configure(EntityTypeBuilder<ClaimNote> builder)
    {
        builder.ToTable("ClaimNotes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Body).HasMaxLength(8000).IsRequired();
        builder.Property(x => x.AuthorDisplayName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.CreatedAt).HasConversion(ClaimsValueConverters.UtcDateTimeOffset);
        builder.HasOne<Claim>().WithMany().HasForeignKey(x => x.ClaimId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.ClaimId, x.CreatedAt });
    }
}

internal sealed class ClaimActivityConfiguration : IEntityTypeConfiguration<ClaimActivity>
{
    public void Configure(EntityTypeBuilder<ClaimActivity> builder)
    {
        builder.ToTable("ClaimActivities");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(40).IsRequired();
        builder.Property(x => x.Summary).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.ActorDisplayName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.OccurredAt).HasConversion(ClaimsValueConverters.UtcDateTimeOffset);
        builder.HasOne<Claim>().WithMany().HasForeignKey(x => x.ClaimId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.ClaimId, x.OccurredAt });
    }
}

internal sealed class ClaimDocumentConfiguration : IEntityTypeConfiguration<ClaimDocument>
{
    public void Configure(EntityTypeBuilder<ClaimDocument> builder)
    {
        builder.ToTable("ClaimDocuments", table => table.HasCheckConstraint("CK_ClaimDocuments_Size", $"SizeBytes >= 0 AND SizeBytes <= {ClaimDocument.MaximumSizeBytes}"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.OriginalFilename).HasMaxLength(255).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(255).IsRequired();
        builder.Property(x => x.CreatedAt).HasConversion(ClaimsValueConverters.UtcDateTimeOffset);
        builder.HasIndex(x => x.StorageKey).IsUnique();
        builder.HasOne<Claim>().WithMany().HasForeignKey(x => x.ClaimId).OnDelete(DeleteBehavior.Cascade);
    }
}
