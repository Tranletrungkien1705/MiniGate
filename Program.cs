using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MiniGate.Data;
using MiniGate.Models;
using MiniGate.Services;
using Serilog;
using VinaCore.Core;
using VinaCore.Core.Auth;

JwtSecurityTokenHandler.DefaultMapInboundClaims = false;
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
FleetObs.ConfigureLogger("minigate");

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();
builder.WebHost.UseUrls($"http://0.0.0.0:{Environment.GetEnvironmentVariable("PORT") ?? "8080"}");

var conn = Environment.GetEnvironmentVariable("CONNECTION_STRING")
    ?? builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=minigate.db";
builder.Services.AddDbContext<AppDbContext>(o =>
{
    if (DbUtil.IsPostgres(conn)) o.UseNpgsql(DbUtil.ToNpgsql(conn));
    else o.UseSqlite(conn);
});
builder.Services.AddScoped<ITenantContext, TenantContext>();
builder.Services.AddScoped<IGateAdminService, GateAdminService>();
builder.Services.AddScoped<IGatewayExportService, GatewayExportService>();
builder.Services.AddScoped<IContractEmailTemplateService, ContractEmailTemplateService>();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<RateLimiter>();
builder.Services.AddSingleton<GatewayProxy>();

var ssoAuthority = Environment.GetEnvironmentVariable("SSO_AUTHORITY") ?? "https://minisso-pw2f.onrender.com";
var ssoClientSecret = Environment.GetEnvironmentVariable("SSO_CLIENT_SECRET");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.Authority = ssoAuthority;
    o.RequireHttpsMetadata = ssoAuthority.StartsWith("https");
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = ssoAuthority,
        ValidateAudience = false,
        ValidateLifetime = true,
        NameClaimType = "name",
        RoleClaimType = "role"
    };
    o.Events = new JwtBearerEvents
    {
        OnMessageReceived = ctx =>
        {
            if (string.IsNullOrEmpty(ctx.Token) && ctx.Request.Cookies.TryGetValue("vc_access_token", out var cookieToken))
                ctx.Token = cookieToken;
            return Task.CompletedTask;
        }
    };
});
builder.Services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, ApiKeyAuthHandler>(ApiKeyAuthHandler.SchemeName, _ => { });

// Policy mặc định: /api/* bắt buộc JWT hoặc X-Api-Key hợp lệ; chỉ auth/health/static/SPA/gw được ẩn danh.
var apiOrAnonPolicy = new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme, ApiKeyAuthHandler.SchemeName)
    .RequireAssertion(c =>
    {
        var http = c.Resource switch
        {
            HttpContext h => h,
            Microsoft.AspNetCore.Mvc.Filters.AuthorizationFilterContext f => f.HttpContext,
            _ => null
        };
        if (http == null) return c.User.Identity?.IsAuthenticated == true;
        return c.User.Identity?.IsAuthenticated == true || AuthPaths.IsAnonymous(http.Request.Path);
    })
    .Build();
builder.Services.AddAuthorization(o =>
{
    o.FallbackPolicy = apiOrAnonPolicy;
    o.AddPolicy("ApiAccess", apiOrAnonPolicy);
    o.AddPolicy("ApiMutation", p => p
        .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme, ApiKeyAuthHandler.SchemeName)
        .RequireAuthenticatedUser());
    // Quản trị/xuyên tenant: chỉ người dùng SSO (JWT), không chấp nhận API key của một org.
    o.AddPolicy("PlatformAdmin", p => p
        .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme)
        .RequireAuthenticatedUser());
    o.AddPolicy("GateAdmin", p => p
        .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme)
        .RequireRole("Admin", "SuperAdmin"));
});

builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .SetIsOriginAllowed(origin =>
    {
        if (!Uri.TryCreate(origin, UriKind.Absolute, out var u)) return false;
        return MiniGate.Services.FleetOrigins.Contains(u.Host) || (u.Host is "localhost" or "127.0.0.1" && !builder.Environment.IsProduction());
    })
    .AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

builder.Services.AddFleetObs();
builder.Services.AddMiniGateVinaPlatform(conn);
builder.Services.AddControllers(o => o.Filters.Add(new AuthorizeFilter(apiOrAnonPolicy)));

var app = builder.Build();
var fwdOptions = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost
};
fwdOptions.KnownNetworks.Clear();
fwdOptions.KnownProxies.Clear();
app.UseForwardedHeaders(fwdOptions);
app.UseCors();
if (DbUtil.IsPostgres(conn))
{
    app.Lifetime.ApplicationStarted.Register(() => _ = Task.Run(async () =>
    {
        try
        {
            await using var startupLock = await VinaCore.Core.Data.VinaSafeMigrator.LockStartupAsync(conn, "minigate");
            using var scope = app.Services.CreateScope();
            await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
        }
        catch (Exception ex) { Log.Error(ex, "Background Neon seed error"); }
    }));
}
else
{
    await using var startupLock = await VinaCore.Core.Data.VinaSafeMigrator.LockStartupAsync(conn, "minigate");
    using var scope = app.Services.CreateScope();
    await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
}

app.UseFleetObs();
FleetObs.ReportLicense(Environment.GetEnvironmentVariable("SSO_AUTHORITY") ?? "https://minisso-pw2f.onrender.com", "minigate");

// ─── CỔNG API: chuyển tiếp /gw/{prefix}/... tới upstream (proxy tự resolve client/org) ───
app.Map("/gw/{**path}", async (HttpContext ctx, string? path, GatewayProxy proxy) =>
{
    await proxy.InvokeAsync(ctx, path ?? "");
}).AllowAnonymous(); // proxy tự xác thực client/API key của đối tác

// Multi-tenant cho ADMIN UI: org từ cookie org_key / header (không dùng cho /gw).
app.Use(async (ctx, next) =>
{
    if (!ctx.Request.Path.StartsWithSegments("/gw"))
    {
        var key = ctx.Request.Headers["X-Api-Key"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key)) ctx.Request.Cookies.TryGetValue(TenantContext.CookieName, out key);
        if (TenantContext.IsBlockedSampleKey(key, app.Environment.EnvironmentName)) key = null;
        if (!string.IsNullOrWhiteSpace(key))
        {
            using var lookup = app.Services.CreateScope();
            var ldb = lookup.ServiceProvider.GetRequiredService<AppDbContext>();
            var org = await ldb.Orgs.FirstOrDefaultAsync(o => o.ApiKey == key);
            if (org != null) ctx.RequestServices.GetRequiredService<ITenantContext>().OrgId = org.Id;
        }
    }
    await next();
});

app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.Equals("/index.html", StringComparison.OrdinalIgnoreCase))
    {
        ctx.Response.Redirect("/" + ctx.Request.QueryString.Value, permanent: true);
        return;
    }
    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/healthz", () => "ok").AllowAnonymous();
app.MapGet("/health", () => "ok").AllowAnonymous();
app.MapGet("/favicon.ico", () => Results.NoContent()).AllowAnonymous();

app.MapPost("/api/orgs/register", async (RegisterOrgDto dto, AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(dto.Name)) return Results.BadRequest(new { error = "Cần Name." });
    var org = new Org { Name = dto.Name.Trim(), ApiKey = "gate_" + Guid.NewGuid().ToString("N") };
    db.Orgs.Add(org); await db.SaveChangesAsync();
    return Results.Ok(new { orgId = org.Id, apiKey = org.ApiKey });
}).RequireAuthorization("GateAdmin");

// ─── BI dashboard xuyên app: gom nhật ký cổng (RequestLog) — nguồn số liệu trung tâm cả fleet ───
// Đọc xuyên tenant (IgnoreQueryFilters): traffic/lỗi/độ trễ theo từng app + theo ngày + top tuyến.
app.MapGet("/api/bi/summary", async (AppDbContext db, int? days) =>
{
    var d = Math.Clamp(days ?? 7, 1, 90);
    var from = DateTime.Now.Date.AddDays(-(d - 1));
    var q = db.Logs.AsNoTracking().IgnoreQueryFilters().Where(l => l.At >= from);

    var total = await q.CountAsync();
    var errors = await q.CountAsync(l => l.StatusCode >= 400);
    var serverErrors = await q.CountAsync(l => l.StatusCode >= 500);
    var avgLatency = total == 0 ? 0 : await q.AverageAsync(l => (double)l.LatencyMs);

    var perApp = await q.GroupBy(l => l.RouteName)
        .Select(g => new
        {
            app = g.Key,
            count = g.Count(),
            errors = g.Count(x => x.StatusCode >= 400),
            avgLatencyMs = Math.Round(g.Average(x => (double)x.LatencyMs), 1),
            maxLatencyMs = g.Max(x => x.LatencyMs),
            lastAt = g.Max(x => x.At)
        })
        .OrderByDescending(x => x.count).ToListAsync();

    var perDayRaw = await q.GroupBy(l => l.At.Date)
        .Select(g => new { day = g.Key, count = g.Count(), errors = g.Count(x => x.StatusCode >= 400) })
        .OrderBy(x => x.day).ToListAsync();
    var perDay = perDayRaw.Select(x => new { day = x.day.ToString("yyyy-MM-dd"), x.count, x.errors });

    var perStatus = (await q.GroupBy(l => l.StatusCode / 100)
        .Select(g => new { bucket = g.Key, count = g.Count() }).ToListAsync())
        .OrderBy(x => x.bucket).Select(x => new { klass = x.bucket + "xx", x.count });

    var latencies = await q.Select(l => l.LatencyMs).OrderBy(x => x).ToListAsync();
    var clients = await db.Clients.IgnoreQueryFilters().AsNoTracking()
        .OrderByDescending(c => c.DailyUsed).Take(50).ToListAsync();
    var clientLogs = await q.GroupBy(l => l.ClientName)
        .Select(g => new { clientName = g.Key, requestsWindow = g.Count(), errors = g.Count(x => x.StatusCode >= 400), avgLatencyMs = Math.Round(g.Average(x => (double)x.LatencyMs), 1) })
        .ToDictionaryAsync(x => x.clientName);

    var perClient = clients.Select(c =>
    {
        clientLogs.TryGetValue(c.Name, out var st);
        var reqWin = st?.requestsWindow ?? 0;
        var errRate = reqWin == 0 ? 0 : Math.Round((st?.errors ?? 0) * 100.0 / reqWin, 2);
        return new
        {
            clientId = c.Id,
            name = c.Name,
            partnerName = string.IsNullOrWhiteSpace(c.PartnerName) ? c.Name : c.PartnerName,
            planCode = c.PlanCode,
            status = c.Status,
            rateLimitPerMin = c.RateLimitPerMin,
            dailyQuota = c.DailyQuota,
            dailyUsed = c.DailyUsed,
            utilizationPct = c.DailyQuota <= 0 ? 0 : Math.Round(c.DailyUsed * 100.0 / c.DailyQuota, 2),
            requestsWindow = reqWin,
            avgLatencyMs = st?.avgLatencyMs ?? 0,
            errorRatePct = errRate
        };
    });

    var deadLetterWebhooks = await db.WebhookDeliveries.AsNoTracking().IgnoreQueryFilters().CountAsync(w => w.Status == "DEAD_LETTER");

    return Results.Ok(new
    {
        windowDays = d, generatedAt = DateTime.Now,
        totals = new { requests = total, errors, serverErrors,
            errorRatePct = total == 0 ? 0 : Math.Round(errors * 100.0 / total, 2),
            avgLatencyMs = Math.Round(avgLatency, 1),
            p50LatencyMs = GateAdminService.Percentile(latencies, 50),
            p95LatencyMs = GateAdminService.Percentile(latencies, 95),
            p99LatencyMs = GateAdminService.Percentile(latencies, 99),
            maxLatencyMs = latencies.Count == 0 ? 0 : latencies[^1],
            activeClients = clients.Count(c => c.IsActive),
            deadLetterWebhooks },
        perApp, perStatus, perDay, perClient
    });
}).RequireAuthorization("PlatformAdmin");

app.UseVinaSsoSilentRefresh();
app.UseAuthentication();
app.UseLegacyReadOnlyGuard();
app.UseAuthorization();
app.Use(MiniGate.Services.AccountGate.InvokeAsync);
app.Use(MiniGate.Services.SessionTenant.InvokeAsync);
app.Use(MiniGate.Services.UserAdminGuard.Run);

// Lưu đụng nhau hoặc vướng khóa trong cơ sở dữ liệu: báo 409 dễ hiểu thay cho lỗi 500.
app.Use(async (ctx, next) =>
{
    try { await next(); }
    catch (Microsoft.EntityFrameworkCore.DbUpdateException ex) when (!ctx.Response.HasStarted)
    {
        app.Logger.LogWarning(ex, "Không lưu được dữ liệu: {Path}", ctx.Request.Path);
        ctx.Response.StatusCode = StatusCodes.Status409Conflict;
        await ctx.Response.WriteAsJsonAsync(new { error = ex is Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException
            ? "Dữ liệu vừa được người khác thay đổi. Hãy tải lại rồi thử lại."
            : "Không lưu được: dữ liệu bị trùng mã, thiếu bản ghi liên quan hoặc đang được chứng từ khác sử dụng." });
    }
});
app.MapVinaSsoAuthEndpoints(o =>
{
    o.Authority = ssoAuthority;
    if (!string.IsNullOrWhiteSpace(ssoClientSecret)) o.LegacyPasswordClientSecret = ssoClientSecret;
});
app.MapControllers();
app.UseVinaCorePlatform();
app.MapFallbackToFile("index.html").AllowAnonymous();
app.Run();

record RegisterOrgDto(string Name);

static class AuthPaths
{
    public static bool IsAnonymous(PathString p)
    {
        if (!p.StartsWithSegments("/api")) return true; // static, SPA fallback, /health, /healthz, /gw, SSO endpoints
        return p.StartsWithSegments("/api/auth")
            || p.StartsWithSegments("/api/v1/auth")
            || p.StartsWithSegments("/api/v1/app-access/allowed-apps");
    }
}

sealed class ApiKeyAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "ApiKey";
    public ApiKeyAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : base(options, logger, encoder) { }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var db = Context.RequestServices.GetRequiredService<AppDbContext>();
        var environment = Context.RequestServices.GetRequiredService<IHostEnvironment>().EnvironmentName;
        var xApiKey = Request.Headers["X-Api-Key"].FirstOrDefault();
        if (TenantContext.IsBlockedSampleKey(xApiKey, environment)) return AuthenticateResult.Fail("Sample API key");
        if (!string.IsNullOrWhiteSpace(xApiKey))
        {
            var org = await db.Orgs.AsNoTracking().FirstOrDefaultAsync(o => o.ApiKey == xApiKey);
            if (org != null)
            {
                var identity = new ClaimsIdentity(new[]
                {
                    new Claim("org_id", org.Id.ToString()),
                    new Claim("name", org.Name ?? "org")
                }, SchemeName);
                return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
            }

            var keyClient = await db.Clients.IgnoreQueryFilters().AsNoTracking()
                .FirstOrDefaultAsync(c => c.ApiKey == xApiKey && c.IsActive);
            if (keyClient != null)
            {
                var identity = new ClaimsIdentity(new[]
                {
                    new Claim("org_id", keyClient.OrgId.ToString()),
                    new Claim("name", keyClient.Name ?? "client")
                }, SchemeName);
                return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
            }
            return AuthenticateResult.Fail("Invalid API key");
        }

        // Legacy MobileGate bearer tokens (non-JWT opaque API keys such as gk_demo_mobile or MbGAccessToken)
        var authHeader = Request.Headers["Authorization"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(authHeader) && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            var bearer = authHeader.Substring(7).Trim();
            if (TenantContext.IsBlockedSampleKey(bearer, environment)) return AuthenticateResult.Fail("Sample API key");
            if (!string.IsNullOrWhiteSpace(bearer) && bearer.Count(ch => ch == '.') != 2)
            {
                var cfg = Context.RequestServices.GetRequiredService<IConfiguration>();
                var shortcut = cfg["MbGAccessToken"];
                if (!string.IsNullOrEmpty(shortcut) && string.Equals(bearer, shortcut, StringComparison.Ordinal))
                {
                    var identity = new ClaimsIdentity(new[]
                    {
                        new Claim("name", cfg["WAUserCodeBG"] ?? "WAUSERBG")
                    }, SchemeName);
                    return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
                }

                var client = await db.Clients.IgnoreQueryFilters().AsNoTracking()
                    .FirstOrDefaultAsync(c => c.ApiKey == bearer && c.IsActive);
                if (client != null)
                {
                    var identity = new ClaimsIdentity(new[]
                    {
                        new Claim("org_id", client.OrgId.ToString()),
                        new Claim("name", client.Name ?? "client")
                    }, SchemeName);
                    return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
                }
            }
        }

        return AuthenticateResult.NoResult();
    }
}

public partial class Program { }
