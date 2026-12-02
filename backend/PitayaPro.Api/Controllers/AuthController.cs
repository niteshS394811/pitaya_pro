using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PitayaPro.Api.Contracts.Auth;
using PitayaPro.Core.Identity;
using PitayaPro.Infrastructure.Data;
using PitayaPro.Infrastructure.Email;
using PitayaPro.Infrastructure.Identity;

namespace PitayaPro.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(
    UserManager<AppUser> userManager,
    PitayaProIdentityDbContext dbContext,
    ITokenService tokenService,
    IPasswordResetCodeService resetCodes,
    IEmailSender emailSender,
    IOptions<PasswordResetSettings> resetSettings,
    ILogger<AuthController> logger) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType<RegisterResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegisterResponse>> Register([FromBody] RegisterRequest request)
    {
        var email = request.Email.Trim();
        var firstName = request.FirstName.Trim();
        var lastName = request.LastName.Trim();
        var phoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();

        if (await userManager.FindByEmailAsync(email) is not null)
        {
            logger.LogWarning("Registration rejected: email {Email} is already in use.", email);
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Email already registered",
                detail: "An account with this email address already exists.");
        }

        var user = new AppUser
        {
            UserName = email,
            Email = email,
            FirstName = firstName,
            LastName = lastName,
            PhoneNumber = phoneNumber
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            logger.LogWarning("Registration failed for {Email}: {Errors}", email,
                string.Join("; ", result.Errors.Select(e => e.Description)));
            return IdentityErrorsToProblem(result);
        }

        logger.LogInformation("User {UserId} registered.", user.Id);
        return CreatedAtAction(nameof(Register), new RegisterResponse(user.Id, email, user.FirstName, user.LastName));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        var email = request.Email.Trim();
        var user = await userManager.FindByEmailAsync(email);

        // A locked-out account fails exactly like a wrong password - same status, same message -
        // so a caller can't tell "wrong password" apart from "too many wrong passwords already".
        if (user is not null && await userManager.IsLockedOutAsync(user))
        {
            logger.LogWarning("Login blocked for user {UserId}: account is locked out.", user.Id);
            return InvalidCredentialsProblem();
        }

        if (user is null || !await userManager.CheckPasswordAsync(user, request.Password))
        {
            if (user is not null)
            {
                await userManager.AccessFailedAsync(user);
            }
            logger.LogWarning("Login failed for {Email}: invalid credentials.", email);
            return InvalidCredentialsProblem();
        }

        await userManager.ResetAccessFailedCountAsync(user);

        var (accessToken, refreshToken) = await IssueTokenPairAsync(user, email);
        logger.LogInformation("User {UserId} logged in.", user.Id);

        return Ok(new LoginResponse(accessToken.Token, accessToken.ExpiresAtUtc, refreshToken.Token, refreshToken.ExpiresAtUtc));
    }

    // Logging out just cancels the one refresh token the caller hands over - it's AllowAnonymous
    // because a client should be able to log out even with an expired/missing access token, as
    // long as it still holds a refresh token. Always succeeds: an unknown or already-cancelled
    // token means the caller is already logged out, which isn't an error worth reporting.
    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Logout([FromBody] LogoutRequest request)
    {
        var hash = tokenService.HashRefreshToken(request.RefreshToken);
        var stored = await dbContext.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash && t.RevokedAtUtc == null);
        if (stored is not null)
        {
            stored.RevokedAtUtc = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync();
            logger.LogInformation("User {UserId} logged out.", stored.UserId);
        }

        return Ok(new MessageResponse("You have been logged out."));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType<RefreshResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<RefreshResponse>> Refresh([FromBody] RefreshRequest request)
    {
        var hash = tokenService.HashRefreshToken(request.RefreshToken);
        var stored = await dbContext.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash);
        var user = stored is { IsActive: true } ? await userManager.FindByIdAsync(stored.UserId.ToString()) : null;

        if (stored is null || user is null || string.IsNullOrEmpty(user.Email))
        {
            logger.LogWarning("Refresh rejected: token not found, expired or already used.");
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid refresh token",
                detail: "The refresh token is invalid, expired or has already been used.");
        }

        var (accessToken, newRefreshToken) = await IssueTokenPairAsync(user, user.Email);

        stored.RevokedAtUtc = DateTimeOffset.UtcNow;
        stored.ReplacedByTokenHash = tokenService.HashRefreshToken(newRefreshToken.Token);
        await dbContext.SaveChangesAsync();

        return Ok(new RefreshResponse(accessToken.Token, accessToken.ExpiresAtUtc, newRefreshToken.Token, newRefreshToken.ExpiresAtUtc));
    }

    // Each outcome has its own status, message and errorCode so the app can tell the user what happened.
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<MessageResponse>> ForgotPassword([FromBody] ForgotPasswordRequest request)
    {
        var email = request.Email.Trim();
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            logger.LogWarning("Password reset requested for an email that has no account.");
            return ErrorResult(StatusCodes.Status404NotFound, "Account not found",
                "No account exists with this email address.", "account_not_found");
        }

        var issued = await resetCodes.IssueAsync(user);
        if (issued.Code is null)
        {
            logger.LogWarning("Password reset for user {UserId} refused: a code was sent very recently.", user.Id);
            Response.Headers.RetryAfter = issued.WaitSeconds.ToString();
            return ErrorResult(StatusCodes.Status429TooManyRequests, "Please wait a moment",
                $"A code was sent a moment ago. You can ask for another one in {issued.WaitSeconds} seconds.",
                "too_many_requests", ("retryAfterSeconds", issued.WaitSeconds));
        }

        if (!await SendResetCodeAsync(user, issued.Code))
        {
            // Throw the unsent code away so the user can try again straight away.
            await resetCodes.InvalidateAsync(user.Id);
            return ErrorResult(StatusCodes.Status503ServiceUnavailable, "Email could not be sent",
                "We couldn't send the email right now. Please try again in a few minutes.", "email_send_failed");
        }

        return Ok(new MessageResponse(
            $"A reset code has been sent to {email}. It expires in {resetSettings.Value.CodeLifetimeMinutes} minutes."));
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<MessageResponse>> ResetPassword([FromBody] ResetPasswordRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            logger.LogWarning("Password reset attempted for an email that has no account.");
            return ErrorResult(StatusCodes.Status404NotFound, "Account not found",
                "No account exists with this email address.", "account_not_found");
        }

        var check = await resetCodes.VerifyAsync(user, request.Code);
        if (check.Status != CodeCheckStatus.Valid)
        {
            logger.LogWarning("Password reset rejected for user {UserId}: {Status}.", user.Id, check.Status);
            return CodeErrorResult(check);
        }

        var identityToken = await userManager.GeneratePasswordResetTokenAsync(user);
        var result = await userManager.ResetPasswordAsync(user, identityToken, request.NewPassword);
        if (!result.Succeeded)
        {
            logger.LogWarning("Password reset failed for user {UserId}: {Errors}", user.Id,
                string.Join("; ", result.Errors.Select(e => e.Code)));
            return IdentityErrorsToProblem(result);
        }

        await resetCodes.InvalidateAsync(user.Id);

        // Log out everywhere: old refresh tokens shouldn't survive a password change.
        var activeTokens = await dbContext.RefreshTokens
            .Where(t => t.UserId == user.Id && t.RevokedAtUtc == null)
            .ToListAsync();
        foreach (var token in activeTokens)
        {
            token.RevokedAtUtc = DateTimeOffset.UtcNow;
        }
        await dbContext.SaveChangesAsync();

        logger.LogInformation("Password reset for user {UserId}; {Count} refresh tokens revoked.", user.Id, activeTokens.Count);
        return Ok(new MessageResponse("Your password has been reset. You can log in with the new password."));
    }

    private async Task<bool> SendResetCodeAsync(AppUser user, string code)
    {
        if (string.IsNullOrEmpty(user.Email))
        {
            logger.LogWarning("Cannot send a reset code: user {UserId} has no email address.", user.Id);
            return false;
        }

        var body =
            $"Hi {user.FirstName},\n\n" +
            $"Your Pitaya Pro password reset code is: {code}\n\n" +
            "Enter it in the app to choose a new password. " +
            $"The code works once and expires in {resetSettings.Value.CodeLifetimeMinutes} minutes. " +
            "If you didn't ask for this, you can ignore this email - your password won't change.";

        try
        {
            await emailSender.SendAsync(user.Email, "Your Pitaya Pro password reset code", body);
            logger.LogInformation("Password reset code sent for user {UserId}.", user.Id);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not send the password reset email for user {UserId}.", user.Id);
            return false;
        }
    }

    private ObjectResult CodeErrorResult(CodeCheck check) => check.Status switch
    {
        CodeCheckStatus.NotFound => ErrorResult(StatusCodes.Status400BadRequest, "No reset code",
            "There is no active reset code for this email. Request a new one.", "code_not_found"),
        CodeCheckStatus.Expired => ErrorResult(StatusCodes.Status400BadRequest, "Code expired",
            "This code has expired. Request a new one.", "code_expired"),
        CodeCheckStatus.Wrong => ErrorResult(StatusCodes.Status400BadRequest, "Wrong code",
            $"That code is wrong. You have {check.AttemptsLeft} {(check.AttemptsLeft == 1 ? "try" : "tries")} left.",
            "code_invalid", ("attemptsLeft", check.AttemptsLeft)),
        _ => ErrorResult(StatusCodes.Status429TooManyRequests, "Too many wrong tries",
            "Too many wrong codes. This code no longer works - request a new one.", "too_many_attempts")
    };

    // A problem-details response with an extra machine-readable "errorCode" the app can switch on.
    private static ObjectResult ErrorResult(int status, string title, string detail, string errorCode,
        params (string Key, object Value)[] extras)
    {
        var problem = new ProblemDetails { Status = status, Title = title, Detail = detail };
        problem.Extensions["errorCode"] = errorCode;
        foreach (var (key, value) in extras)
        {
            problem.Extensions[key] = value;
        }

        return new ObjectResult(problem)
        {
            StatusCode = status,
            ContentTypes = { "application/problem+json" }
        };
    }

    private ObjectResult InvalidCredentialsProblem() =>
        Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid credentials",
            detail: "Email or password is incorrect.");

    private ActionResult IdentityErrorsToProblem(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(error.Code, error.Description);
        }
        return ValidationProblem(ModelState);
    }

    private async Task<(GeneratedToken AccessToken, GeneratedToken RefreshToken)> IssueTokenPairAsync(AppUser user, string email)
    {
        var roles = await userManager.GetRolesAsync(user);
        var accessToken = tokenService.CreateAccessToken(user.Id, email, roles);
        var refreshToken = tokenService.CreateRefreshToken();

        dbContext.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = tokenService.HashRefreshToken(refreshToken.Token),
            CreatedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = refreshToken.ExpiresAtUtc
        });
        await dbContext.SaveChangesAsync();

        return (accessToken, refreshToken);
    }
}
