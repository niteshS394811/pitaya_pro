using System.Runtime.CompilerServices;

namespace PitayaPro.Tests;

/// <summary>
/// The API refuses to start without Jwt:Key, and no real key is committed to the repo.
/// Tests therefore supply a throwaway, clearly fake key through the environment before any
/// test host is built. Real keys come from user-secrets locally and Render's environment.
/// </summary>
internal static class TestEnvironment
{
    [ModuleInitializer]
    internal static void SetTestJwtKey()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("Jwt__Key")))
        {
            Environment.SetEnvironmentVariable("Jwt__Key", "test-only-jwt-key-not-a-secret-0123456789abcdef");
        }

        // Tests must use the in-memory database. An empty value here overrides any real
        // connection string set on the developer's machine (e.g. the shared Neon database),
        // so running the tests can never write test users into it.
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", "");
    }
}
