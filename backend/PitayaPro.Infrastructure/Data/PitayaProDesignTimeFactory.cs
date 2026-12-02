using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PitayaPro.Infrastructure.Data;

/// <summary>
/// Used only by the `dotnet ef` tooling. Guarantees migrations are always generated with the
/// Npgsql provider, regardless of what Program.cs would pick at runtime (it falls back to the
/// in-memory provider when no connection string is configured).
///
/// - `migrations add` never connects, so the fallback string below is fine for it.
/// - `database update` / `migrations script` against a real DB need the env var:
///     export ConnectionStrings__DefaultConnection="Host=...;Port=...;Database=...;Username=...;Password=..."
/// </summary>
public class PitayaProDesignTimeFactory : IDesignTimeDbContextFactory<PitayaProIdentityDbContext>
{
    public PitayaProIdentityDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=design_time_only;Username=postgres;Password=postgres";

        var options = new DbContextOptionsBuilder<PitayaProIdentityDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new PitayaProIdentityDbContext(options);
    }
}
