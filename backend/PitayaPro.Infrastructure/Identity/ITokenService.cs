namespace PitayaPro.Infrastructure.Identity;

public record GeneratedToken(string Token, DateTimeOffset ExpiresAtUtc);

public interface ITokenService
{
    /// <summary>Signed JWT access token carrying the user's id, email and roles.</summary>
    GeneratedToken CreateAccessToken(Guid userId, string email, IEnumerable<string> roles);

    /// <summary>Opaque, cryptographically random refresh token (not a JWT).</summary>
    GeneratedToken CreateRefreshToken();

    /// <summary>SHA-256 hash of a raw refresh token, as stored in the database.</summary>
    string HashRefreshToken(string rawToken);
}
