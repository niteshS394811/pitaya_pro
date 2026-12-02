using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PitayaPro.Core.Identity;
using PitayaPro.Infrastructure.Data;
using PitayaPro.Infrastructure.Email;
using PitayaPro.Infrastructure.Identity;

var builder = WebApplication.CreateBuilder(args);

// Structured logging: JSON console output so log entries are machine-parseable.
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
});

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // `string` vs `string?` in the contracts decides "nullable" in openapi.json, so required
    // text fields (farmName, blockName, status, tokens...) are documented as never null.
    options.SupportNonNullableReferenceTypes();
    options.SchemaFilter<PitayaPro.Api.OpenApi.RecordParameterValidationSchemaFilter>();

    var jwtScheme = new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Scheme = "bearer",
        BearerFormat = "JWT",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Description = "Enter a JWT bearer token."
    };
    options.AddSecurityDefinition("Bearer", jwtScheme);
    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        { new Microsoft.OpenApi.Models.OpenApiSecurityScheme { Reference = new Microsoft.OpenApi.Models.OpenApiReference { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "Bearer" } }, Array.Empty<string>() }
    });
});

// Identity persistence. Uses PostgreSQL when ConnectionStrings:DefaultConnection is set;
// otherwise an EF Core in-memory database, which is what runs today (data is lost on restart).
// PP-006 extends this DbContext with the farm schema once PP-005's ERD questions land.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
var devInMemoryDbName = $"PitayaProDev-{Guid.NewGuid()}";builder.Services.AddDbContext<PitayaProIdentityDbContext>(options =>
{
    if (!string.IsNullOrWhiteSpace(connectionString))
    {
        options.UseNpgsql(connectionString);
    }
    else
    {
        // Throwaway dev/test storage. Computed outside this callback because AddDbContext
        // reruns it for every DI scope (i.e. every request) - a Guid generated inside it
        // would hand each request an unrelated, empty database.
        options.UseInMemoryDatabase(devInMemoryDbName);
    }
});

builder.Services.AddIdentityCore<AppUser>(options =>
    {
        // Defaults from ASP.NET Core Identity: min length 6, requires digit/upper/lower/non-alphanumeric.
        // RegisterRequest also validates on the way in, so bad input is rejected before it reaches here.

        // Account lockout: after too many failed logins in a row, the account is locked out for a
        // cooldown period instead of allowing unlimited password guesses (AuthController.Login
        // enforces this via IsLockedOutAsync/AccessFailedAsync). Config-driven
        // (Identity:Lockout:MaxFailedAccessAttempts / Identity:Lockout:LockoutMinutes), falling
        // back to ASP.NET Core Identity's own defaults (5 attempts, 5 minutes) if unset.
        var lockoutSection = builder.Configuration.GetSection("Identity:Lockout");
        options.Lockout.MaxFailedAccessAttempts =
            lockoutSection.GetValue("MaxFailedAccessAttempts", options.Lockout.MaxFailedAccessAttempts);
        options.Lockout.DefaultLockoutTimeSpan =
            TimeSpan.FromMinutes(lockoutSection.GetValue("LockoutMinutes", options.Lockout.DefaultLockoutTimeSpan.TotalMinutes));
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<PitayaProIdentityDbContext>()
    .AddDefaultTokenProviders();

// Forgot-password: 6-digit code, its lifetime, attempt limit and resend cooldown (config: PasswordReset:*).
builder.Services.AddOptions<PasswordResetSettings>()
    .Bind(builder.Configuration.GetSection(PasswordResetSettings.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddScoped<IPasswordResetCodeService, PasswordResetCodeService>();

// Email sender: Resend (HTTPS API) if configured, else SMTP if configured, else just
// log the email - so local dev and CI work with no email account of any kind.
// Resend takes priority because some hosts (e.g. Render's free tier) block outbound
// SMTP ports, and Resend's HTTPS API isn't affected by that.
var resendSettings = builder.Configuration.GetSection(ResendSettings.SectionName).Get<ResendSettings>() ?? new ResendSettings();
var emailSettings = builder.Configuration.GetSection(EmailSettings.SectionName).Get<EmailSettings>() ?? new EmailSettings();
if (resendSettings.IsConfigured)
{
    builder.Services.AddOptions<ResendSettings>()
        .Bind(builder.Configuration.GetSection(ResendSettings.SectionName))
        .ValidateDataAnnotations()
        .ValidateOnStart();
    builder.Services.AddHttpClient<IEmailSender, ResendEmailSender>();
}
else if (emailSettings.IsConfigured)
{
    if (string.IsNullOrWhiteSpace(emailSettings.FromAddress))
    {
        throw new InvalidOperationException("Email:Host is set but Email:FromAddress is missing.");
    }
    builder.Services.AddOptions<EmailSettings>()
        .Bind(builder.Configuration.GetSection(EmailSettings.SectionName))
        .ValidateDataAnnotations()
        .ValidateOnStart();
    builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
}
else
{
    builder.Services.AddSingleton<IEmailSender, LoggingEmailSender>();
}

// JWT settings (signing key, issuer/audience, token lifetimes) - all from configuration,
// never hardcoded. The app refuses to start if Jwt:Key is missing.
builder.Services.AddOptions<JwtSettings>()
    .Bind(builder.Configuration.GetSection(JwtSettings.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton<ITokenService, TokenService>();

var jwtSettings = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()
    ?? throw new InvalidOperationException("The 'Jwt' configuration section is missing.");
if (string.IsNullOrWhiteSpace(jwtSettings.Key))
{
    throw new InvalidOperationException("Jwt:Key is not configured. Set it via appsettings, user-secrets, or the Jwt__Key environment variable.");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key)),
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddHealthChecks();

// CORS: frontend clients (mobile, web) need to call this API from a different origin.
// Allowed origins are config-driven (Cors:AllowedOrigins - appsettings or Cors__AllowedOrigins__0
// env var); with none configured, dev defaults to allowing any origin so the frontend
// team isn't blocked while their deployed URL is still unknown. Tighten this to an
// explicit origin list before anything but local development.
const string CorsPolicyName = "Frontend";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicyName, policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod();
        }
        else
        {
            policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
        }
    });
});

var app = builder.Build();

// Global error handling: unhandled exceptions are logged and returned as ProblemDetails,
// never as a raw stack trace. A database connectivity failure is reported as 503 (the
// service is temporarily unavailable) rather than a generic 500, with a plain message
// and no stack trace either way.
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exceptionFeature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();
        var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("GlobalExceptionHandler");
        var error = exceptionFeature?.Error;
        if (error is not null)
        {
            logger.LogError(error, "Unhandled exception on {Path}.", exceptionFeature!.Path);
        }

        var isDatabaseUnavailable = IsDatabaseConnectivityFailure(error);

        context.Response.ContentType = "application/problem+json";
        context.Response.StatusCode = isDatabaseUnavailable
            ? StatusCodes.Status503ServiceUnavailable
            : StatusCodes.Status500InternalServerError;

        var problem = new ProblemDetails
        {
            Status = context.Response.StatusCode,
            Title = isDatabaseUnavailable ? "Service temporarily unavailable." : "An unexpected error occurred.",
            Detail = isDatabaseUnavailable
                ? "The data service is temporarily unavailable. Please try again shortly."
                : (app.Environment.IsDevelopment() ? error?.Message : null),
            Instance = context.Request.Path
        };
        await context.Response.WriteAsJsonAsync(problem);
    });
});

// Walks the exception chain looking for a Postgres/Npgsql connectivity failure
// (connection refused, timeout, DNS failure, etc.) as opposed to a query/logic error.
static bool IsDatabaseConnectivityFailure(Exception? exception)
{
    for (var current = exception; current is not null; current = current.InnerException)
    {
        switch (current)
        {
            // PostgresException means the server received the query and rejected it (e.g. a
            // constraint violation) - the database is up, so this is not a connectivity failure.
            // It must be checked before NpgsqlException below, since it is a subtype of it.
            case Npgsql.PostgresException:
                return false;
            case Npgsql.NpgsqlException:
            case System.Net.Sockets.SocketException:
            case TimeoutException:
                return true;
        }
    }
    return false;
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
}

app.UseHttpsRedirection();

app.UseCors(CorsPolicyName);

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

// Dev convenience: guarantee the schema exists without a manual migration step.
// (PP-007 introduces real EF migrations; until then this keeps both the in-memory
// fallback and a fresh Postgres container usable out of the box.)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PitayaProIdentityDbContext>();
    if (db.Database.IsRelational())
    {
        // Apply pending EF migrations when Database:MigrateOnStartup is true (env var:
        // Database__MigrateOnStartup). If the setting is absent it defaults to true in
        // Development and false everywhere else. Setting it to false stops migrations even in
        // Development, e.g. when pointing at a shared database whose migration history was
        // created elsewhere.
        if (app.Configuration.GetValue("Database:MigrateOnStartup", app.Environment.IsDevelopment()))
        {
            db.Database.Migrate();
        }
    }
    else
    {
        db.Database.EnsureCreated();
    }
}

app.Run();

// Exposed for WebApplicationFactory<Program> in PitayaPro.Tests.
public partial class Program { }
