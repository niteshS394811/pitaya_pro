using System.ComponentModel.DataAnnotations;

namespace PitayaPro.Api.Contracts.Auth;

/// <summary>
/// Auth request/response contract. Shared with Dipesh Sedhai (mobile) so the login
/// screen can be built against this.
/// </summary>
public class RegisterRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public required string Email { get; init; }

    [Required, MinLength(8), MaxLength(100)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$",
        ErrorMessage = "Password must contain at least one lowercase letter, one uppercase letter and one digit.")]
    public required string Password { get; init; }

    [Required, Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    public required string ConfirmPassword { get; init; }

    [Required, MaxLength(100)]
    public required string FirstName { get; init; }

    [Required, MaxLength(100)]
    public required string LastName { get; init; }

    [Phone, MaxLength(30)]
    public string? PhoneNumber { get; init; }
}

public record RegisterResponse(Guid UserId, string Email, string FirstName, string LastName);

public class LoginRequest
{
    [Required, EmailAddress]
    public required string Email { get; init; }

    [Required]
    public required string Password { get; init; }
}

public record LoginResponse(string AccessToken, DateTimeOffset AccessTokenExpiresAtUtc, string RefreshToken, DateTimeOffset RefreshTokenExpiresAtUtc);

public class RefreshRequest
{
    [Required]
    public required string RefreshToken { get; init; }
}

public record RefreshResponse(string AccessToken, DateTimeOffset AccessTokenExpiresAtUtc, string RefreshToken, DateTimeOffset RefreshTokenExpiresAtUtc);

public class LogoutRequest
{
    [Required]
    public required string RefreshToken { get; init; }
}

public class ForgotPasswordRequest
{
    [Required, EmailAddress]
    public required string Email { get; init; }
}

public class ResetPasswordRequest
{
    [Required, EmailAddress]
    public required string Email { get; init; }

    [Required, RegularExpression(@"^\d{6}$", ErrorMessage = "The code is 6 digits.")]
    public required string Code { get; init; }

    [Required, MinLength(8), MaxLength(100)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$",
        ErrorMessage = "Password must contain at least one lowercase letter, one uppercase letter and one digit.")]
    public required string NewPassword { get; init; }

    [Required, Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
    public required string ConfirmNewPassword { get; init; }
}

public record MessageResponse(string Message);
