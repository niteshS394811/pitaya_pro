using PitayaPro.Core.Identity;

namespace PitayaPro.Infrastructure.Identity;

/// <summary>Result of asking for a code. Code is null when the user must wait first.</summary>
public record IssuedCode(string? Code, int WaitSeconds = 0);

public enum CodeCheckStatus
{
    Valid,
    NotFound,
    Expired,
    Wrong,
    TooManyAttempts
}

/// <summary>Result of checking a code. AttemptsLeft only matters when Status is Wrong.</summary>
public record CodeCheck(CodeCheckStatus Status, int AttemptsLeft = 0);

public interface IPasswordResetCodeService
{
    /// <summary>Creates a new 6-digit code for the user, or says how long to wait if one was issued too recently.</summary>
    Task<IssuedCode> IssueAsync(AppUser user, CancellationToken cancellationToken = default);

    /// <summary>Checks a code. A wrong guess counts against the attempt limit. A correct code is NOT used up here.</summary>
    Task<CodeCheck> VerifyAsync(AppUser user, string code, CancellationToken cancellationToken = default);

    /// <summary>Throws away the user's code (after the password changed, or if the email couldn't be sent).</summary>
    Task InvalidateAsync(Guid userId, CancellationToken cancellationToken = default);
}
