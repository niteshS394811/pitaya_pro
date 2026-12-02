using Microsoft.AspNetCore.Identity;

namespace PitayaPro.Core.Identity;

/// <summary>
/// Identity entity backing register/login. PP-006 (Nitesh) owns its authoritative shape
/// once the ERD questions in PP-005 are resolved - expect farm-related fields (e.g.
/// FarmId) to be added there.
/// </summary>
public class AppUser : IdentityUser<Guid>
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
