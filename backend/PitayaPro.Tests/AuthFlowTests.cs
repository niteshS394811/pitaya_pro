using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PitayaPro.Api.Contracts.Auth;
using PitayaPro.Api.Contracts.Index;
using PitayaPro.Infrastructure.Data;
using PitayaPro.Infrastructure.Email;
using Xunit;

namespace PitayaPro.Tests;

// Stands in for the real email sender so tests can read the reset code that would have been emailed.
public class FakeEmailSender : IEmailSender
{
    public ConcurrentDictionary<string, string> LastBodyByRecipient { get; } = new();

    public int SentCount;

    public Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
    {
        LastBodyByRecipient[toEmail] = body;
        Interlocked.Increment(ref SentCount);
        return Task.CompletedTask;
    }
}

public class ThrowingEmailSender : IEmailSender
{
    public Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("mail server is down");
}

public class AuthFlowTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Password = "Passw0rd!";
    private const string NewPassword = "NewPassw0rd!";
    private readonly WebApplicationFactory<Program> _app;
    private readonly HttpClient _client;
    private readonly FakeEmailSender _emails = new();

    public AuthFlowTests(WebApplicationFactory<Program> factory)
    {
        _app = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureServices(services => services.Replace(ServiceDescriptor.Singleton<IEmailSender>(_emails)));
        });
        _client = _app.CreateClient();
    }

    private static async Task<string?> ErrorCodeAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("errorCode").GetString();

    private static string NewEmail() => $"{Guid.NewGuid()}@example.com";

    private static RegisterRequest RegisterBody(string email) => new()
    {
        Email = email, Password = Password, ConfirmPassword = Password, FirstName = "Ada", LastName = "Lovelace"
    };

    private async Task RegisterAsync(string email)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", RegisterBody(email));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private Task<HttpResponseMessage> LoginAsync(string email, string password) =>
        _client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = password });

    private Task<HttpResponseMessage> ForgotAsync(string email) =>
        _client.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordRequest { Email = email });

    private Task<HttpResponseMessage> ResetAsync(string email, string code, string newPassword = NewPassword) =>
        _client.PostAsJsonAsync("/api/auth/reset-password", new ResetPasswordRequest
        {
            Email = email, Code = code, NewPassword = newPassword, ConfirmNewPassword = newPassword
        });

    // Registers a user, asks for a reset code, and returns the 6-digit code from the captured email.
    private async Task<string> RegisterAndRequestCodeAsync(string email)
    {
        await RegisterAsync(email);
        await ForgotAsync(email);
        return Regex.Match(_emails.LastBodyByRecipient[email], @"code is: (\d{6})").Groups[1].Value;
    }

    private static string DifferentCodeThan(string code) => code == "000000" ? "000001" : "000000";

    [Fact]
    public async Task Register_then_login_issues_tokens_that_unlock_the_index_page()
    {
        var email = NewEmail();
        await RegisterAsync(email);

        var loginResponse = await LoginAsync(email, Password);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var tokens = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/index");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens!.AccessToken);
        var indexResponse = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, indexResponse.StatusCode);
        Assert.Equal(email, (await indexResponse.Content.ReadFromJsonAsync<IndexResponse>())!.Email);
    }

    [Fact]
    public async Task Register_with_duplicate_email_returns_409()
    {
        var email = NewEmail();
        await RegisterAsync(email);

        var second = await _client.PostAsJsonAsync("/api/auth/register", RegisterBody(email));

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Register_with_mismatched_passwords_returns_400()
    {
        var body = new RegisterRequest
        {
            Email = NewEmail(), Password = Password, ConfirmPassword = "Different1!", FirstName = "Ada", LastName = "Lovelace"
        };

        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/api/auth/register", body)).StatusCode);
    }

    [Fact]
    public async Task Login_with_wrong_password_returns_401()
    {
        var email = NewEmail();
        await RegisterAsync(email);

        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(email, "WrongPassword1!")).StatusCode);
    }

    [Fact]
    public async Task Account_locks_out_after_too_many_wrong_passwords_and_rejects_even_the_right_one()
    {
        var email = NewEmail();
        await RegisterAsync(email);

        // ASP.NET Core Identity's default lockout threshold is 5 failed attempts in a row.
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(email, "WrongPassword1!")).StatusCode);
        }

        // Locked out now - even the correct password is refused, with the exact same response
        // as a wrong password, so a caller can't tell "locked out" apart from "wrong password".
        var lockedOutResponse = await LoginAsync(email, Password);
        Assert.Equal(HttpStatusCode.Unauthorized, lockedOutResponse.StatusCode);

        var wrongPasswordResponse = await LoginAsync(NewEmail(), "WrongPassword1!");
        var lockedOutBody = await lockedOutResponse.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var wrongPasswordBody = await wrongPasswordResponse.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        Assert.Equal(wrongPasswordBody.GetProperty("title").GetString(), lockedOutBody.GetProperty("title").GetString());
        Assert.Equal(wrongPasswordBody.GetProperty("detail").GetString(), lockedOutBody.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task A_successful_login_resets_the_failed_attempt_count()
    {
        var email = NewEmail();
        await RegisterAsync(email);

        for (var i = 0; i < 4; i++)
        {
            await LoginAsync(email, "WrongPassword1!");
        }
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(email, Password)).StatusCode);

        // Fresh count: 4 more wrong guesses still isn't the 5th in a row, so this isn't locked out.
        for (var i = 0; i < 4; i++)
        {
            await LoginAsync(email, "WrongPassword1!");
        }
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(email, Password)).StatusCode);
    }

    [Fact]
    public async Task Refresh_rotates_tokens_and_rejects_the_old_one()
    {
        var email = NewEmail();
        await RegisterAsync(email);
        var original = (await (await LoginAsync(email, Password)).Content.ReadFromJsonAsync<LoginResponse>())!;

        var refreshed = await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest { RefreshToken = original.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);

        var reuse = await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest { RefreshToken = original.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
    }

    [Fact]
    public async Task Logout_cancels_the_refresh_token_so_it_can_no_longer_be_used()
    {
        var email = NewEmail();
        await RegisterAsync(email);
        var tokens = (await (await LoginAsync(email, Password)).Content.ReadFromJsonAsync<LoginResponse>())!;

        var logout = await _client.PostAsJsonAsync("/api/auth/logout", new LogoutRequest { RefreshToken = tokens.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, logout.StatusCode);

        var refresh = await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest { RefreshToken = tokens.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task Logging_out_twice_or_with_an_unknown_token_still_returns_200()
    {
        var email = NewEmail();
        await RegisterAsync(email);
        var tokens = (await (await LoginAsync(email, Password)).Content.ReadFromJsonAsync<LoginResponse>())!;

        var first = await _client.PostAsJsonAsync("/api/auth/logout", new LogoutRequest { RefreshToken = tokens.RefreshToken });
        var second = await _client.PostAsJsonAsync("/api/auth/logout", new LogoutRequest { RefreshToken = tokens.RefreshToken });
        var unknown = await _client.PostAsJsonAsync("/api/auth/logout", new LogoutRequest { RefreshToken = "not-a-real-token" });

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(HttpStatusCode.OK, unknown.StatusCode);
    }

    [Fact]
    public async Task Forgot_password_emails_a_6_digit_code()
    {
        var code = await RegisterAndRequestCodeAsync(NewEmail());

        Assert.Matches(@"^\d{6}$", code);
    }

    [Fact]
    public async Task Forgot_password_for_an_unknown_email_says_no_account_and_sends_nothing()
    {
        var before = _emails.SentCount;

        var response = await ForgotAsync(NewEmail());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("account_not_found", await ErrorCodeAsync(response));
        Assert.Equal(before, _emails.SentCount);
    }

    [Fact]
    public async Task Forgot_password_with_an_invalid_email_returns_400()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await ForgotAsync("not-an-email")).StatusCode);
    }

    [Fact]
    public async Task Forgot_then_reset_password_lets_you_log_in_with_the_new_password_only()
    {
        var email = NewEmail();
        var code = await RegisterAndRequestCodeAsync(email);

        Assert.Equal(HttpStatusCode.OK, (await ResetAsync(email, code)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(email, Password)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(email, NewPassword)).StatusCode);
    }

    [Fact]
    public async Task Reset_code_cannot_be_used_twice()
    {
        var email = NewEmail();
        var code = await RegisterAndRequestCodeAsync(email);

        Assert.Equal(HttpStatusCode.OK, (await ResetAsync(email, code)).StatusCode);

        var second = await ResetAsync(email, code, "AnotherPassw0rd!");
        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
        Assert.Equal("code_not_found", await ErrorCodeAsync(second));
    }

    [Fact]
    public async Task Reset_with_a_wrong_code_says_wrong_code_and_how_many_tries_are_left()
    {
        var email = NewEmail();
        var code = await RegisterAndRequestCodeAsync(email);

        var response = await ResetAsync(email, DifferentCodeThan(code));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        Assert.Equal("code_invalid", body.GetProperty("errorCode").GetString());
        Assert.Equal(4, body.GetProperty("attemptsLeft").GetInt32());
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(email, Password)).StatusCode);
    }

    [Fact]
    public async Task Reset_code_stops_working_after_too_many_wrong_guesses()
    {
        var email = NewEmail();
        var code = await RegisterAndRequestCodeAsync(email);

        for (var i = 0; i < 4; i++)
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await ResetAsync(email, DifferentCodeThan(code))).StatusCode);
        }

        var lastGuess = await ResetAsync(email, DifferentCodeThan(code));
        Assert.Equal(HttpStatusCode.TooManyRequests, lastGuess.StatusCode);
        Assert.Equal("too_many_attempts", await ErrorCodeAsync(lastGuess));

        var withCorrectCode = await ResetAsync(email, code);
        Assert.Equal(HttpStatusCode.BadRequest, withCorrectCode.StatusCode);
        Assert.Equal("code_not_found", await ErrorCodeAsync(withCorrectCode));
    }

    [Fact]
    public async Task Reset_with_an_expired_code_says_it_expired()
    {
        var email = NewEmail();
        var code = await RegisterAndRequestCodeAsync(email);

        using (var scope = _app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PitayaProIdentityDbContext>();
            foreach (var stored in await db.PasswordResetCodes.ToListAsync())
            {
                stored.ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(-1);
            }
            await db.SaveChangesAsync();
        }

        var response = await ResetAsync(email, code);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("code_expired", await ErrorCodeAsync(response));
    }

    [Fact]
    public async Task Asking_again_right_away_is_refused_with_a_wait_time_and_keeps_the_first_code()
    {
        var email = NewEmail();
        var code = await RegisterAndRequestCodeAsync(email);
        var sentBefore = _emails.SentCount;

        var again = await ForgotAsync(email);

        Assert.Equal(HttpStatusCode.TooManyRequests, again.StatusCode);
        Assert.Equal("too_many_requests", await ErrorCodeAsync(again));
        Assert.True(again.Headers.Contains("Retry-After"));
        Assert.Equal(sentBefore, _emails.SentCount);
        Assert.Equal(HttpStatusCode.OK, (await ResetAsync(email, code)).StatusCode);
    }

    [Fact]
    public async Task Reset_for_an_unknown_email_says_no_account()
    {
        var response = await ResetAsync(NewEmail(), "123456");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("account_not_found", await ErrorCodeAsync(response));
    }

    [Fact]
    public async Task Reset_without_ever_asking_for_a_code_says_no_code()
    {
        var email = NewEmail();
        await RegisterAsync(email);

        var response = await ResetAsync(email, "123456");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("code_not_found", await ErrorCodeAsync(response));
    }

    [Fact]
    public async Task Reset_with_a_code_that_is_not_6_digits_returns_400()
    {
        var email = NewEmail();
        await RegisterAsync(email);

        Assert.Equal(HttpStatusCode.BadRequest, (await ResetAsync(email, "abc")).StatusCode);
    }

    [Fact]
    public async Task Reset_with_a_weak_password_returns_400_and_the_code_still_works_afterwards()
    {
        var email = NewEmail();
        var code = await RegisterAndRequestCodeAsync(email);

        Assert.Equal(HttpStatusCode.BadRequest, (await ResetAsync(email, code, "weak")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ResetAsync(email, code)).StatusCode);
    }

    [Fact]
    public async Task Resetting_the_password_signs_out_existing_refresh_tokens()
    {
        var email = NewEmail();
        var code = await RegisterAndRequestCodeAsync(email);
        var tokens = (await (await LoginAsync(email, Password)).Content.ReadFromJsonAsync<LoginResponse>())!;

        await ResetAsync(email, code);

        var refresh = await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest { RefreshToken = tokens.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task Forgot_password_says_the_email_could_not_be_sent_when_the_mail_server_is_down()
    {
        var client = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureServices(services => services.Replace(ServiceDescriptor.Singleton<IEmailSender>(new ThrowingEmailSender())));
        }).CreateClient();

        var email = NewEmail();
        await client.PostAsJsonAsync("/api/auth/register", RegisterBody(email));

        var response = await client.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordRequest { Email = email });
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("email_send_failed", await ErrorCodeAsync(response));

        // The unsent code was thrown away, so a retry is not blocked by the resend cooldown (it fails again only because the mail server is still down).
        var retry = await client.PostAsJsonAsync("/api/auth/forgot-password", new ForgotPasswordRequest { Email = email });
        Assert.Equal(HttpStatusCode.ServiceUnavailable, retry.StatusCode);
    }
}
