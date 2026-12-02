using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PitayaPro.Core.Identity;
using PitayaPro.Infrastructure.Data;

namespace PitayaPro.Infrastructure.Identity;

public class PasswordResetCodeService(
    PitayaProIdentityDbContext dbContext,
    IPasswordHasher<AppUser> hasher,
    IOptions<PasswordResetSettings> options) : IPasswordResetCodeService
{
    private readonly PasswordResetSettings _settings = options.Value;

    public async Task<IssuedCode> IssueAsync(AppUser user, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var existing = await dbContext.PasswordResetCodes.FirstOrDefaultAsync(c => c.UserId == user.Id, cancellationToken);

        if (existing is not null)
        {
            var canAskAgainAt = existing.CreatedAtUtc.AddSeconds(_settings.ResendCooldownSeconds);
            if (canAskAgainAt > now)
            {
                return new IssuedCode(null, (int)Math.Ceiling((canAskAgainAt - now).TotalSeconds));
            }
            dbContext.PasswordResetCodes.Remove(existing);
        }

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

        dbContext.PasswordResetCodes.Add(new PasswordResetCode
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            // Same slow hashing Identity uses for passwords, so a leaked table is hard to reverse.
            CodeHash = hasher.HashPassword(user, code),
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddMinutes(_settings.CodeLifetimeMinutes)
        });
        await dbContext.SaveChangesAsync(cancellationToken);

        return new IssuedCode(code);
    }

    public async Task<CodeCheck> VerifyAsync(AppUser user, string code, CancellationToken cancellationToken = default)
    {
        var stored = await dbContext.PasswordResetCodes.FirstOrDefaultAsync(c => c.UserId == user.Id, cancellationToken);
        if (stored is null)
        {
            return new CodeCheck(CodeCheckStatus.NotFound);
        }

        if (stored.ExpiresAtUtc <= DateTimeOffset.UtcNow)
        {
            dbContext.PasswordResetCodes.Remove(stored);
            await dbContext.SaveChangesAsync(cancellationToken);
            return new CodeCheck(CodeCheckStatus.Expired);
        }

        if (hasher.VerifyHashedPassword(user, stored.CodeHash, code) != PasswordVerificationResult.Failed)
        {
            return new CodeCheck(CodeCheckStatus.Valid);
        }

        stored.FailedAttempts++;
        var attemptsLeft = _settings.MaxAttempts - stored.FailedAttempts;
        if (attemptsLeft <= 0)
        {
            dbContext.PasswordResetCodes.Remove(stored);
        }
        await dbContext.SaveChangesAsync(cancellationToken);

        return attemptsLeft <= 0
            ? new CodeCheck(CodeCheckStatus.TooManyAttempts)
            : new CodeCheck(CodeCheckStatus.Wrong, attemptsLeft);
    }

    public async Task InvalidateAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var stored = await dbContext.PasswordResetCodes.FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);
        if (stored is not null)
        {
            dbContext.PasswordResetCodes.Remove(stored);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
