using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PitayaPro.Core.Farms;
using PitayaPro.Core.Identity;
using PitayaPro.Core.Flowering;
using PitayaPro.Core.Inputs;
using PitayaPro.Core.LabTests;
using PitayaPro.Core.PestsDisease;

namespace PitayaPro.Infrastructure.Data;

/// <summary>
/// Application DbContext: ASP.NET Identity + RefreshTokens + the farm schema.
/// (Name kept as-is so nobody else's code breaks; rename to PitayaProDbContext later if the team wants.)
/// Entity mappings live in Data/Configurations, one file per table.
/// </summary>
public class PitayaProIdentityDbContext(DbContextOptions<PitayaProIdentityDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<PasswordResetCode> PasswordResetCodes => Set<PasswordResetCode>();

    // ---- Sprint 1 ----
    public DbSet<Farm> Farms => Set<Farm>();
    public DbSet<FarmBlock> FarmBlocks => Set<FarmBlock>();

    // ---- Sprint 2 ----
    public DbSet<Variety> Varieties => Set<Variety>();
    public DbSet<Plant> Plants => Set<Plant>();
    public DbSet<PlantObservation> PlantObservations => Set<PlantObservation>();

    // ---- Sprint 3 ----
    public DbSet<WeatherRecord> WeatherRecords => Set<WeatherRecord>();

    // ---- Sprint 4 (also add: using PitayaPro.Core.Flowering;) ----
    public DbSet<FloweringEvent> FloweringEvents => Set<FloweringEvent>();
    public DbSet<FruitResult> FruitResults => Set<FruitResult>();

    // ---- Data model v2 ----
    public DbSet<BlockRow> BlockRows => Set<BlockRow>();
    public DbSet<WeatherRemark> WeatherRemarks => Set<WeatherRemark>();
    public DbSet<FertiliserProduct> FertiliserProducts => Set<FertiliserProduct>();
    public DbSet<FertiliserApplication> FertiliserApplications => Set<FertiliserApplication>();
    public DbSet<PruningRecord> PruningRecords => Set<PruningRecord>();
    public DbSet<TestRecord> TestRecords => Set<TestRecord>();
    public DbSet<TestResult> TestResults => Set<TestResult>();

    // ---- Sprint 6: client feedback (rows/posts, pests and disease, row pH tests) ----
    public DbSet<PestObservation> PestObservations => Set<PestObservation>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Identity refresh tokens
        builder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(t => t.Id);

            entity.HasIndex(t => t.TokenHash)
                .IsUnique();

            entity.Property(t => t.TokenHash)
                .IsRequired();

            entity.HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Picks up every IEntityTypeConfiguration<T> in this assembly (users, farms, farm_blocks,
        // password reset codes, ...).
        builder.ApplyConfigurationsFromAssembly(typeof(PitayaProIdentityDbContext).Assembly);
    }
}
