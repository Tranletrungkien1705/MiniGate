using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniGate.Controllers;
using MiniGate.Data;
using MiniGate.Services;
using VinaCore.Core;
using Xunit;

namespace MiniGate.Tests;

public sealed class CopilotAndConsentTests
{
    private sealed class PlatformTestHost : IAsyncDisposable
    {
        private readonly string _dbPath;
        public WebApplication App { get; }
        public HttpClient Client { get; }

        private PlatformTestHost(string dbPath, WebApplication app, HttpClient client)
        {
            _dbPath = dbPath;
            App = app;
            Client = client;
        }

        public static async Task<PlatformTestHost> CreateAsync()
        {
            var dbPath = Path.Combine(Path.GetTempPath(), $"mg_copilot_{Guid.NewGuid():N}.db");
            var connStr = $"Data Source={dbPath}";

            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(connStr));
            builder.Services.AddScoped<ITenantContext, TenantContext>();
            builder.Services.AddScoped<IGateAdminService, GateAdminService>();
            builder.Services.AddScoped<IGatewayExportService, GatewayExportService>();
            builder.Services.AddScoped<IContractEmailTemplateService, ContractEmailTemplateService>();
            builder.Services.AddSingleton<ICache, RedisCache>();
            builder.Services.AddHttpClient();
            builder.Services.AddSingleton<RateLimiter>();
            builder.Services.AddSingleton<GatewayProxy>();
            builder.Services.AddMiniGateVinaPlatform(connStr);
            builder.Services.AddControllers().AddApplicationPart(typeof(ApiV1Controller).Assembly);

            var app = builder.Build();
            using (var scope = app.Services.CreateScope())
            {
                await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
            }

            app.MapControllers();
            app.UseVinaCorePlatform();
            await app.StartAsync();

            var addr = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
            var client = new HttpClient { BaseAddress = new Uri(addr) };
            return new PlatformTestHost(dbPath, app, client);
        }

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await App.StopAsync();
            await App.DisposeAsync();
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            if (File.Exists(_dbPath)) File.Delete(_dbPath);
        }
    }

    [Fact]
    public async Task ConsentEndpoints_ReturnPolicy_Enforce400_AndAccept200()
    {
        await using var host = await PlatformTestHost.CreateAsync();

        var policy = await host.Client.GetAsync("/api/v1/consent/policy");
        Assert.Equal(HttpStatusCode.OK, policy.StatusCode);

        var bad = await host.Client.PostAsJsonAsync("/api/v1/consent/accept", new
        {
            userId = "devops-1",
            email = "devops@vinacore.vn",
            fullName = "Trần Minh DevOps",
            consentProfileAndLogin = false
        });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);

        var ok = await host.Client.PostAsJsonAsync("/api/v1/consent/accept", new
        {
            userId = "devops-1",
            email = "devops@vinacore.vn",
            fullName = "Trần Minh DevOps",
            role = "DevOps",
            consentProfileAndLogin = true,
            consentPreferencesAndAiHistory = true
        });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Contains("MiniGate", await ok.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task GatewayCopilot_Meta_ReadTools_Rbac_And_CatalogSyncConfirm_WorkAgainstRealDb()
    {
        await using var host = await PlatformTestHost.CreateAsync();

        // 1. Meta + Unauthenticated guest blocked (401 Unauthorized)
        var meta = await host.Client.GetFromJsonAsync<JsonElement>("/api/v1/copilot/meta");
        Assert.Equal("GatewayCopilot", meta.GetProperty("persona").GetProperty("botName").GetString());

        var guestHealth = await host.Client.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Kiểm tra sức khỏe và độ trễ P95 Gateway" });
        Assert.Equal(HttpStatusCode.Unauthorized, guestHealth.StatusCode);

        // 2. RBAC: Unauthenticated guest blocked on partner API keys & catalog sync (401/403)
        var guestKeys = await host.Client.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Danh sách Partner API Keys" });
        Assert.True(guestKeys.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden);
        var guestSync = await host.Client.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Kích hoạt đồng bộ Mobile Catalog" });
        Assert.True(guestSync.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden);

        // 3. Enterprise client Bearer gk_demo_mobile -> allowed read tools, list keys & trigger sync via Confirm-Before-Write
        host.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "gk_demo_mobile");

        var health = await host.Client.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Kiểm tra sức khỏe và độ trễ P95 Gateway" });
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Equal("get_gateway_health_metrics", (await health.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("toolExecuted").GetString());

        var specs = await host.Client.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Tra cứu danh mục MstSpec và MstModel" });
        Assert.Equal(HttpStatusCode.OK, specs.StatusCode);
        Assert.Equal("search_vehicle_specs", (await specs.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("toolExecuted").GetString());

        var keys = await host.Client.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Danh sách Partner API Keys" });
        Assert.Equal(HttpStatusCode.OK, keys.StatusCode);
        var keysJson = await keys.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("list_partner_api_keys", keysJson.GetProperty("toolExecuted").GetString());
        Assert.Contains("gk_dem", keysJson.ToString());

        int syncBefore;
        using (var s1 = host.App.Services.CreateScope())
        {
            syncBefore = await s1.ServiceProvider.GetRequiredService<AppDbContext>().MobileCatalogSyncLogs.CountAsync();
        }

        var draft = await host.Client.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Kích hoạt đồng bộ Mobile Catalog cho thiết bị PDA01" });
        Assert.Equal(HttpStatusCode.OK, draft.StatusCode);
        var actionId = (await draft.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("pendingAction").GetProperty("actionId").GetString()!;

        using (var s2 = host.App.Services.CreateScope())
        {
            Assert.Equal(syncBefore, await s2.ServiceProvider.GetRequiredService<AppDbContext>().MobileCatalogSyncLogs.CountAsync());
        }

        var confirm = await host.Client.PostAsync($"/api/v1/copilot/confirm/{actionId}", null);
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);

        using (var s3 = host.App.Services.CreateScope())
        {
            Assert.Equal(syncBefore + 1, await s3.ServiceProvider.GetRequiredService<AppDbContext>().MobileCatalogSyncLogs.CountAsync());
        }
    }
}
