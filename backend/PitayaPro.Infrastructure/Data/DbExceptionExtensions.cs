using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace PitayaPro.Infrastructure.Data;

public static class DbExceptionExtensions
{
    private const string UniqueViolationSqlState = "23505";

    /// <summary>
    /// True when a <see cref="DbUpdateException"/> was caused by a unique-constraint violation on
    /// the server, rather than a connectivity problem or some other database error. Controllers use
    /// this to turn a race (e.g. two near-simultaneous requests both passing an app-level
    /// duplicate-name check, then both trying to insert) into a clean 409 instead of a generic 500.
    /// </summary>
    public static bool IsUniqueViolation(this DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: UniqueViolationSqlState };
}
