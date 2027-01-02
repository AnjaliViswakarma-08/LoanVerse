using System.Net;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using FluentValidation;
using AutoMapper;
using LoanVerse.Constants;
using LoanVerse.Mappings;
using LoanVerse.Middleware;
using LoanVerse.Validators;
using LoanVerse.Data;
using LoanVerse.Services;
using LoanVerse.Repositories;
using LoanVerse.Services.Interfaces;
using LoanVerse.Repositories.Interfaces;
using LoanVerse.Settings;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Helper: reads a string list from either JSON array (Section:0, Section:1...) or comma-separated env var.
static string[] ReadStringList(IConfiguration configuration, string key)
{
    var fromArray = configuration.GetSection(key).Get<string[]>();
    if (fromArray is { Length: > 0 })
    {
        return fromArray
            .SelectMany(v => (v ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    var raw = configuration[key];
    if (string.IsNullOrWhiteSpace(raw))
    {
        return [];
    }

    return raw
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Where(v => !string.IsNullOrWhiteSpace(v))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray();
}

// CORS (configurable origin allowlist — no AllowAnyOrigin fallback in Production)
var allowedOrigins = ReadStringList(builder.Configuration, "Cors:AllowedOrigins")
    .Select(origin => origin.TrimEnd('/'))
    .Where(origin => origin != "*")
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy
                .WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .WithExposedHeaders("Retry-After");
        }
    });
});

// Forwarded headers for Nginx HTTPS reverse proxy (trust only explicitly configured proxies/networks)
var knownProxies = ReadStringList(builder.Configuration, "ForwardedHeaders:KnownProxies");
var knownNetworks = ReadStringList(builder.Configuration, "ForwardedHeaders:KnownNetworks");

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;

    foreach (var proxy in knownProxies)
    {
        if (IPAddress.TryParse(proxy, out var ip))
        {
            options.KnownProxies.Add(ip);
        }
        else
        {
            throw new InvalidOperationException($"Invalid IP address in ForwardedHeaders:KnownProxies: '{proxy}'.");
        }
    }

    foreach (var network in knownNetworks)
    {
        if (System.Net.IPNetwork.TryParse(network, out var ipNetwork))
        {
            options.KnownIPNetworks.Add(ipNetwork);
        }
        else
        {
            throw new InvalidOperationException($"Invalid CIDR network in ForwardedHeaders:KnownNetworks: '{network}'.");
        }
    }
});

//Swagger with JWT Bearer Authorize button
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token (without the 'Bearer ' prefix)."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});
//Database Connection
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"))
);

builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<ILoanProductRepository, LoanProductRepository>();
builder.Services.AddScoped<ILoanProductService, LoanProductService>();
builder.Services.AddScoped<ILoanApplicationRepository, LoanApplicationRepository>();
builder.Services.AddScoped<ILoanApplicationService, LoanApplicationService>();
builder.Services.AddScoped<ILoanOfficerRepository, LoanOfficerRepository>();
builder.Services.AddScoped<ILoanOfficerService, LoanOfficerService>();
builder.Services.AddScoped<IAdminRepository, AdminRepository>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<IDisbursementRepository, DisbursementRepository>();
builder.Services.AddScoped<ILoanApprovalService, LoanApprovalService>();
builder.Services.AddScoped<IDisbursementService, DisbursementService>();
builder.Services.AddScoped<IRepaymentRepository, RepaymentRepository>();
builder.Services.AddScoped<IRepaymentService, RepaymentService>();
builder.Services.AddScoped<ICibilKycRepository, CibilKycRepository>();
builder.Services.AddScoped<ICibilKycService, CibilKycService>();
builder.Services.AddScoped<IFeedbackRepository, FeedbackRepository>();
builder.Services.AddScoped<IFeedbackService, FeedbackService>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IContactUsRepository, ContactUsRepository>();
builder.Services.AddScoped<IContactUsService, ContactUsService>();
builder.Services.AddScoped<IAuthRepository, AuthRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddSingleton<RefreshTokenStore>();
builder.Services.Configure<SmtpSettings>(
    builder.Configuration.GetSection(SmtpSettings.SectionName));
builder.Services.AddScoped<IEmailService, SmtpEmailService>();

//JWT Authentication & Authorization (RBAC)
builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection(JwtSettings.SectionName));

var jwtSettings = builder.Configuration
    .GetSection(JwtSettings.SectionName)
    .Get<JwtSettings>() ?? new JwtSettings();

if (string.IsNullOrWhiteSpace(jwtSettings.Key) || jwtSettings.Key.Length < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key must be configured in User Secrets and be at least 32 characters long.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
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
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSettings.Key)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

// Rate Limiting (built-in ASP.NET Core middleware — SEC-004)
var rateLimitSettings = builder.Configuration
    .GetSection(RateLimitingSettings.SectionName)
    .Get<RateLimitingSettings>() ?? new RateLimitingSettings();

static string GetClientIpPartitionKey(HttpContext context)
{
    // Note: Behind Nginx in production (Phase 10), configure UseForwardedHeaders
    // with an explicit trusted proxy IP so RemoteIpAddress reflects the real client IP.
    // Never read untrusted client-supplied X-Forwarded-For headers directly.
    return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}

static string GetAuthenticatedUserPartitionKey(HttpContext context)
{
    var role = context.User.FindFirstValue(ClaimTypes.Role) ?? "user";
    var customerId = context.User.FindFirstValue("customerId");
    if (!string.IsNullOrEmpty(customerId))
    {
        return $"auth:{role}:c:{customerId}";
    }

    var employeeId = context.User.FindFirstValue("employeeId");
    if (!string.IsNullOrEmpty(employeeId))
    {
        return $"auth:{role}:e:{employeeId}";
    }

    var sub = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? context.User.FindFirstValue("sub")
        ?? GetClientIpPartitionKey(context);

    return $"auth:{role}:{sub}";
}

static RateLimitPartition<string> BuildSlidingPolicy(
    HttpContext context,
    string policyName,
    RateLimitRuleOptions rule,
    bool enabled)
{
    if (!enabled || HttpMethods.IsOptions(context.Request.Method))
    {
        return RateLimitPartition.GetNoLimiter("bypass");
    }

    var key = $"{policyName}:{GetClientIpPartitionKey(context)}";
    return RateLimitPartition.GetSlidingWindowLimiter(key, _ => new SlidingWindowRateLimiterOptions
    {
        PermitLimit = Math.Max(1, rule.PermitLimit),
        Window = TimeSpan.FromSeconds(Math.Max(1, rule.WindowSeconds)),
        SegmentsPerWindow = Math.Max(1, rule.SegmentsPerWindow),
        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
        QueueLimit = 0,
        AutoReplenishment = true
    });
}

static RateLimitPartition<string> BuildFixedPolicy(
    HttpContext context,
    string policyName,
    RateLimitRuleOptions rule,
    bool enabled)
{
    if (!enabled || HttpMethods.IsOptions(context.Request.Method))
    {
        return RateLimitPartition.GetNoLimiter("bypass");
    }

    var key = $"{policyName}:{GetClientIpPartitionKey(context)}";
    return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
    {
        PermitLimit = Math.Max(1, rule.PermitLimit),
        Window = TimeSpan.FromSeconds(Math.Max(1, rule.WindowSeconds)),
        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
        QueueLimit = 0,
        AutoReplenishment = true
    });
}

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.OnRejected = async (context, cancellationToken) =>
    {
        var response = context.HttpContext.Response;
        response.StatusCode = StatusCodes.Status429TooManyRequests;
        response.ContentType = "application/json";

        int? retryAfterSeconds = null;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            retryAfterSeconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
            response.Headers.RetryAfter = retryAfterSeconds.Value.ToString();
        }

        await response.WriteAsJsonAsync(new
        {
            message = "Too many requests. Please wait before trying again.",
            retryAfterSeconds
        }, cancellationToken);
    };

    // Named endpoint-specific policies (anonymous / sensitive endpoints partitioned by client IP)
    options.AddPolicy(RateLimitPolicies.CustomerLogin, ctx =>
        BuildSlidingPolicy(ctx, RateLimitPolicies.CustomerLogin, rateLimitSettings.CustomerLogin, rateLimitSettings.Enabled));

    options.AddPolicy(RateLimitPolicies.EmployeeLogin, ctx =>
        BuildSlidingPolicy(ctx, RateLimitPolicies.EmployeeLogin, rateLimitSettings.EmployeeLogin, rateLimitSettings.Enabled));

    options.AddPolicy(RateLimitPolicies.ForgotPassword, ctx =>
        BuildFixedPolicy(ctx, RateLimitPolicies.ForgotPassword, rateLimitSettings.ForgotPassword, rateLimitSettings.Enabled));

    options.AddPolicy(RateLimitPolicies.VerifyOtp, ctx =>
        BuildFixedPolicy(ctx, RateLimitPolicies.VerifyOtp, rateLimitSettings.VerifyOtp, rateLimitSettings.Enabled));

    options.AddPolicy(RateLimitPolicies.ResetPassword, ctx =>
        BuildFixedPolicy(ctx, RateLimitPolicies.ResetPassword, rateLimitSettings.ResetPassword, rateLimitSettings.Enabled));

    options.AddPolicy(RateLimitPolicies.CustomerRegister, ctx =>
        BuildFixedPolicy(ctx, RateLimitPolicies.CustomerRegister, rateLimitSettings.CustomerRegister, rateLimitSettings.Enabled));

    options.AddPolicy(RateLimitPolicies.CheckEmail, ctx =>
        BuildSlidingPolicy(ctx, RateLimitPolicies.CheckEmail, rateLimitSettings.CheckEmail, rateLimitSettings.Enabled));

    options.AddPolicy(RateLimitPolicies.CheckPan, ctx =>
        BuildSlidingPolicy(ctx, RateLimitPolicies.CheckPan, rateLimitSettings.CheckPan, rateLimitSettings.Enabled));

    // Global baseline limiter: per authenticated user OR per anonymous client IP
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
    {
        if (!rateLimitSettings.Enabled || HttpMethods.IsOptions(ctx.Request.Method))
        {
            return RateLimitPartition.GetNoLimiter("bypass");
        }

        if (ctx.User.Identity?.IsAuthenticated == true)
        {
            var rule = rateLimitSettings.GeneralAuthenticated;
            var key = GetAuthenticatedUserPartitionKey(ctx);
            return RateLimitPartition.GetSlidingWindowLimiter(key, _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = Math.Max(1, rule.PermitLimit),
                Window = TimeSpan.FromSeconds(Math.Max(1, rule.WindowSeconds)),
                SegmentsPerWindow = Math.Max(1, rule.SegmentsPerWindow),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0,
                AutoReplenishment = true
            });
        }

        var anonRule = rateLimitSettings.GeneralAnonymous;
        var anonKey = $"anon:{GetClientIpPartitionKey(ctx)}";
        return RateLimitPartition.GetSlidingWindowLimiter(anonKey, _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = Math.Max(1, anonRule.PermitLimit),
            Window = TimeSpan.FromSeconds(Math.Max(1, anonRule.WindowSeconds)),
            SegmentsPerWindow = Math.Max(1, anonRule.SegmentsPerWindow),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0,
            AutoReplenishment = true
        });
    });
});

//Automapper
builder.Services.AddAutoMapper(
    cfg => { },
    typeof(CustomerMappingProfile).Assembly
);

//FluentValidation
builder.Services.AddValidatorsFromAssemblyContaining<CustomerRegistrationValidator>();

var app = builder.Build();

if (allowedOrigins.Length == 0 && !app.Environment.IsDevelopment())
{
    app.Logger.LogWarning(
        "Cors:AllowedOrigins is empty. Cross-origin browser requests will be blocked until configured.");
}

var autoMigrate = app.Configuration.GetValue<bool>("Database:AutoMigrate");
if (autoMigrate)
{
    await DbInitializer.ApplyMigrationsAsync(app.Services);
}

await DbInitializer.SeedInitialAdminAsync(app.Services, app.Configuration);
await DbInitializer.SeedInitialLoanOfficerAsync(app.Services, app.Configuration);

// Configure the HTTP request pipeline.
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

var enableHttpsRedirection = app.Configuration.GetValue("HttpsRedirection:Enabled", true);
if (enableHttpsRedirection)
{
    app.UseHttpsRedirection();
}

app.UseRouting();

app.UseCors("AllowFrontend");

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

// Built-in lightweight health endpoint for Docker and CI/CD verification (no auth, no rate limiting, no secrets).
app.MapGet("/health", async (AppDbContext dbContext, CancellationToken cancellationToken) =>
{
    try
    {
        var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);
        return canConnect
            ? Results.Ok(new { status = "healthy" })
            : Results.Json(new { status = "unhealthy" }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    catch
    {
        return Results.Json(new { status = "unhealthy" }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
})
.AllowAnonymous()
.DisableRateLimiting();

app.MapControllers();

app.Run();
