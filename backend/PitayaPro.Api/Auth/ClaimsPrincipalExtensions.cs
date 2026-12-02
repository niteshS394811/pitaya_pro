using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace PitayaPro.Api.Auth;

public static class ClaimsPrincipalExtensions
{
    /// <summary>The authenticated user's id from the JWT "sub" claim, or null if missing/malformed.</summary>
    public static Guid? GetUserId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(raw, out var id) ? id : null;
    }
}
