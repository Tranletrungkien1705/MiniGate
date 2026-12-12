using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MiniGate.Controllers;
using MiniGate.Data;
using MiniGate.Models;
using MiniGate.Services;
using Xunit;

namespace MiniGate.Tests;

/// <summary>
/// Kiểm thử Phase 2F cho MiniGate: Overview 1-SQL + Cache, API Key Lifecycle &amp; Rotation Grace,
/// Scoped Rate-Limiting &amp; Headers, Webhook HMAC &amp; DLQ Replay, Telemetry P50/P95/P99, và GatewayCoreController.
/// </summary>
public class Phase2FGatewayTests
{
    private sealed class MemoryCacheFake : ICache
    {
        private readonly Dictionary<string, object> _store = new();
        public bool Enabled => true;
        public Task<T?> GetAsync<T>(string key) => Task.FromResult(_store.TryGetValue(key, out var v) ? (T?)v : default);
        public Task SetAsync<T>(string key, T value, TimeSpan ttl) { _store[key] = value!; return Task.CompletedTask; }
        public Task RemoveByPrefixAsync(string prefix)
        {
            foreach (var k in _store.Keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal)).ToList())
                _store.Remove(k);
            return Task.CompletedTask;
        }
    }

    private sealed class StubHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(handler(request));
    }

    private sealed class StubHttpClientFactory(Func<HttpRequestMessage, HttpResponseMessage> handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(new StubHttpHandler(handler), disposeHandler: false);
    }

    private static (ServiceProvider sp, AppDbContext db, IConfiguration cfg, SqliteConnection conn) CreateTestHost()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();

        var services = new ServiceCollection();
        services.AddScoped<ITenantContext>(_ => new TenantContext { OrgId = TenantContext.DefaultOrgId });
        services.AddDbContext<AppDbContext>(o => o.UseSqlite(conn));
        services.AddSingleton<RateLimiter>();
        services.AddSingleton<IHttpClientFactory>(_ => new StubHttpClientFactory(_ =>
            new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"ok\":true}") }));
        services.AddScoped<IGateAdminService, GateAdminService>();
        services.AddScoped<GatewayProxy>();

        var cfg = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Biz_GwUserCode"] = "GW_USER",
                ["Biz_GwPassword"] = "GW_PASSWORD"
            })
            .Build();
        services.AddSingleton<IConfiguration>(cfg);

        var sp = services.BuildServiceProvider();
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Seeder.SeedAsync(db).GetAwaiter().GetResult();
        if (!db.Routes.Any(r => r.Prefix == "sso"))
        {
            db.Routes.AddRange(
                new GwRoute { Name = "Identity (SSO/OIDC)", Prefix = "sso", UpstreamBaseUrl = "http://upstream.test.local/sso", RequireAuth = false, IsActive = true },
                new GwRoute { Name = "E-Invoice", Prefix = "invoice", UpstreamBaseUrl = "http://upstream.test.local/invoice", RequireAuth = false, IsActive = true },
                new GwRoute { Name = "Warehouse (WMS)", Prefix = "wms", UpstreamBaseUrl = "http://upstream.test.local/wms", RequireAuth = false, IsActive = true }
            );
            db.SaveChanges();
        }
        return (sp, sp.CreateScope().ServiceProvider.GetRequiredService<AppDbContext>(), cfg, conn);
    }

    [Fact]
    public async Task Overview_SingleSqlQuery_WithCache_ReturnsAccurateCounts()
    {
        var (sp, db, _, conn) = CreateTestHost();
        await using var spDisp = sp;
        await using var connDisp = conn;

        var cache = new MemoryCacheFake();
        var tenant = new TenantContext { OrgId = TenantContext.DefaultOrgId };
        var svc = new GateAdminService(db);
        var ctrl = new ApiV1Controller(svc, cache, tenant, db)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        // Call 1 -> Cache MISS, executes single raw SQL query across 43 counts
        var res1 = Assert.IsType<OkObjectResult>(await ctrl.Overview());
        Assert.Equal("MISS", ctrl.Response.Headers["X-Cache"].ToString());
        var dto1 = Assert.IsType<OverviewDto>(res1.Value);
        Assert.True(dto1.Routes >= 3);
        Assert.True(dto1.Clients >= 7);
        Assert.True(dto1.Logs >= 30);
        Assert.True(dto1.RouteScopes >= 5);
        Assert.True(dto1.DeadLetterWebhooks >= 1);

        // Call 2 -> Cache HIT
        var res2 = Assert.IsType<OkObjectResult>(await ctrl.Overview());
        Assert.Equal("HIT", ctrl.Response.Headers["X-Cache"].ToString());
        var dto2 = Assert.IsType<OverviewDto>(res2.Value);
        Assert.Equal(dto1.Routes, dto2.Routes);
        Assert.Equal(dto1.DeadLetterWebhooks, dto2.DeadLetterWebhooks);
    }

    [Fact]
    public async Task ClientLifecycle_Masking_GraceRotation_Suspend_And_Revoke()
    {
        var (sp, db, _, conn) = CreateTestHost();
        await using var spDisp = sp;
        await using var connDisp = conn;

        var tenant = new TenantContext { OrgId = TenantContext.DefaultOrgId };
        var svc = new GateAdminService(db);
        var ctrl = new ApiV1Controller(svc, new MemoryCacheFake(), tenant, db)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        var createRes = Assert.IsType<OkObjectResult>(await ctrl.CreateClient(new ClientReq
        {
            Name = "Partner Sandbox App",
            PartnerName = "Partner Corp",
            PlanCode = "ENTERPRISE",
            Status = "SANDBOX",
            RateLimitPerMin = 100,
            DailyQuota = 10000,
            AllowedScopes = "sso,invoice"
        }));
        var createJson = JsonDocument.Parse(JsonSerializer.Serialize(createRes.Value)).RootElement;
        var id = createJson.GetProperty("id").GetInt32();
        var originalKey = createJson.GetProperty("apiKey").GetString()!;
        Assert.StartsWith("gk_sbx_", originalKey);

        // List endpoint returns maskedKey and hides plaintext apiKey
        var camelOpts = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        var listRes = Assert.IsType<OkObjectResult>(await ctrl.Clients());
        var listArr = JsonDocument.Parse(JsonSerializer.Serialize(listRes.Value, camelOpts)).RootElement;
        var item = listArr.EnumerateArray().First(x => x.GetProperty("id").GetInt32() == id);
        Assert.Contains("****", item.GetProperty("maskedKey").GetString());
        Assert.False(item.TryGetProperty("apiKey", out var _unusedKey));

        // Activate -> Rotate with 24h grace -> PreviousApiKey stays populated until Revoked
        await ctrl.ActivateClient(id);
        var rotRes = Assert.IsType<OkObjectResult>(await ctrl.RotateClientKey(id, graceHours: 24));
        var newKey = JsonDocument.Parse(JsonSerializer.Serialize(rotRes.Value)).RootElement.GetProperty("apiKey").GetString()!;
        Assert.NotEqual(originalKey, newKey);

        var entity = await db.Clients.AsNoTracking().FirstAsync(c => c.Id == id);
        Assert.Equal("ROTATING", entity.Status);
        Assert.Equal(originalKey, entity.PreviousApiKey);
        Assert.NotNull(entity.PreviousKeyGraceUntil);

        await ctrl.SuspendClient(id);
        var suspended = await db.Clients.AsNoTracking().FirstAsync(c => c.Id == id);
        Assert.Equal("SUSPENDED", suspended.Status);
        Assert.False(suspended.IsActive);

        await ctrl.RevokeClient(id);
        var revoked = await db.Clients.AsNoTracking().FirstAsync(c => c.Id == id);
        Assert.Equal("REVOKED", revoked.Status);
        Assert.False(revoked.IsActive);
        Assert.Null(revoked.PreviousApiKey);
    }

    [Fact]
    public async Task GatewayProxy_Enforces_Scopes_RateLimitHeaders_And_SuspendedKeys()
    {
        var (sp, db, _, conn) = CreateTestHost();
        await using var spDisp = sp;
        await using var connDisp = conn;

        var svc = new GateAdminService(db);
        var cId = await svc.CreateClientAdvancedAsync("Scoped Client", 100, "Partner", "STANDARD", "sso,invoice", 500, "ACTIVE", DateTime.Now.AddDays(30));
        var client = await db.Clients.FirstAsync(c => c.Id == cId);

        // Add tight scope rate limit = 1 req/min on sso GET
        await svc.SaveRouteScopeAsync(new GwClientRouteScope
        {
            ClientId = cId,
            RoutePrefix = "sso",
            AllowedMethods = "GET",
            CustomRateLimitPerMin = 1,
            IsAllowed = true
        });
        // Rotate key leaving previousKey in 24h grace window
        var oldKey = client.ApiKey;
        await svc.RotateClientKeyWithGraceAsync(cId, graceHours: 24);
        await db.SaveChangesAsync();

        var proxy = sp.GetRequiredService<GatewayProxy>();

        // 1. Old key inside grace window succeeds with X-RateLimit headers
        var ctx1 = new DefaultHttpContext();
        ctx1.Request.Method = "GET";
        ctx1.Request.Headers["X-Api-Key"] = oldKey;
        ctx1.Response.Body = new MemoryStream();
        await proxy.InvokeAsync(ctx1, "sso/healthz");
        Assert.Equal(200, ctx1.Response.StatusCode);
        Assert.Equal("1", ctx1.Response.Headers["X-RateLimit-Limit"].ToString());
        Assert.Equal("0", ctx1.Response.Headers["X-RateLimit-Remaining"].ToString());
        Assert.False(string.IsNullOrEmpty(ctx1.Response.Headers["X-Correlation-ID"].ToString()));

        // 2. Second request in same minute hits scope limit -> 429
        var ctx2 = new DefaultHttpContext();
        ctx2.Request.Method = "GET";
        ctx2.Request.Headers["X-Api-Key"] = client.ApiKey;
        ctx2.Response.Body = new MemoryStream();
        await proxy.InvokeAsync(ctx2, "sso/healthz");
        Assert.Equal(429, ctx2.Response.StatusCode);

        // 3. Method not allowed by scope (POST vs GET) -> 403
        var ctx3 = new DefaultHttpContext();
        ctx3.Request.Method = "POST";
        ctx3.Request.Headers["X-Api-Key"] = client.ApiKey;
        ctx3.Response.Body = new MemoryStream();
        await proxy.InvokeAsync(ctx3, "sso/token");
        Assert.Equal(403, ctx3.Response.StatusCode);

        // 4. Out-of-scope prefix ("wms") -> 403
        var ctx4 = new DefaultHttpContext();
        ctx4.Request.Method = "GET";
        ctx4.Request.Headers["X-Api-Key"] = client.ApiKey;
        ctx4.Response.Body = new MemoryStream();
        await proxy.InvokeAsync(ctx4, "wms/api/balance");
        Assert.Equal(403, ctx4.Response.StatusCode);

        // 5. Suspended client -> 403
        await svc.SetClientStatusAsync(cId, "SUSPENDED");
        var ctx5 = new DefaultHttpContext();
        ctx5.Request.Method = "GET";
        ctx5.Request.Headers["X-Api-Key"] = client.ApiKey;
        ctx5.Response.Body = new MemoryStream();
        await proxy.InvokeAsync(ctx5, "invoice/healthz");
        Assert.Equal(403, ctx5.Response.StatusCode);
    }

    [Fact]
    public async Task WebhookEngine_Dispatch_TransitionsToDeadLetter_And_ReplaysToDelivered()
    {
        var (sp, db, _, conn) = CreateTestHost();
        await using var spDisp = sp;
        await using var connDisp = conn;

        var svc = new GateAdminService(db);
        var sub = await svc.SaveWebhookSubscriptionAsync(new GwWebhookSubscription
        {
            PartnerName = "Test Failing Endpoint",
            TargetUrl = "mock://fail-endpoint",
            SecretKey = "whsec_unit_test_key",
            EventTypes = "test.dlq",
            MaxRetries = 2,
            IsActive = true
        });

        var dispatched = await svc.DispatchWebhookEventAsync("test.dlq", "{\"order\":\"ORD01\"}");
        var delivery = Assert.Single(dispatched);
        Assert.Equal("RETRYING", delivery.Status);
        Assert.StartsWith("sha256=", delivery.SignatureHmac);
        Assert.Equal(GateAdminService.ComputeHmacSha256("whsec_unit_test_key", "{\"order\":\"ORD01\"}"), delivery.SignatureHmac);

        // Replay 1 fails -> hits MaxRetries = 2 -> DEAD_LETTER
        var dead = await svc.ReplayWebhookDeliveryAsync(delivery.Id, forceSuccess: false);
        Assert.Equal("DEAD_LETTER", dead.Status);
        Assert.Equal(2, dead.AttemptCount);

        // Operator replays with forceSuccess after fixing endpoint -> DELIVERED
        var ok = await svc.ReplayWebhookDeliveryAsync(delivery.Id, forceSuccess: true);
        Assert.Equal("DELIVERED", ok.Status);
        Assert.Equal(200, ok.LastHttpStatus);
        Assert.NotNull(ok.DeliveredAt);
    }

    [Fact]
    public async Task TelemetryBi_And_GatewayCoreController_WorkWithoutLegacyBranding()
    {
        var (sp, db, cfg, conn) = CreateTestHost();
        await using var spDisp = sp;
        await using var connDisp = conn;

        var svc = new GateAdminService(db);
        var tel = await svc.TelemetryAsync(30);
        Assert.True(tel.TotalRequests >= 30);
        Assert.True(tel.P95Ms >= tel.P50Ms);
        Assert.True(tel.P99Ms >= tel.P95Ms);
        Assert.NotEmpty(tel.PerRoute);
        Assert.NotEmpty(tel.PartnerQuotas);

        var gwCore = new GatewayCoreController(db, cfg);
        var gwHttp = new DefaultHttpContext();
        gwHttp.Request.Headers["Authorization"] = "Bearer gk_demo_mobile";
        gwHttp.Request.Headers["orgId"] = "1001";
        gwCore.ControllerContext = new ControllerContext { HttpContext = gwHttp };
        var usersRes = Assert.IsType<JsonResult>(await gwCore.Inos_GetUser(new MgRQ_InosUser
        {
            GwUserCode = "GW_USER",
            GwPassword = "GW_PASSWORD",
            NetworkID = "DEMO",
            OrgID = "1001",
            Email = "kien@vinacore.vn"
        }));
        var doc = JsonDocument.Parse(JsonSerializer.Serialize(usersRes.Value)).RootElement;
        Assert.True(doc.GetProperty("Success").GetBoolean());

        var routeAttr = typeof(GatewayCoreController).GetCustomAttributes(typeof(RouteAttribute), inherit: false)
            .Cast<RouteAttribute>().Single();
        Assert.Equal("api/v1/gateway/core/[action]", routeAttr.Template);
    }
}
