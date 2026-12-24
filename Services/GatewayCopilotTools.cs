using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;
using VinaCore.Core;
using VinaCore.Core.Copilot;

namespace MiniGate.Services;

public static class GatewayCopilotPlatformExtensions
{
    public static IServiceCollection AddMiniGateVinaPlatform(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddSingleton<IVinaCopilotTool, GetGatewayHealthMetricsTool>();
        services.AddSingleton<IVinaCopilotTool, ListPartnerApiKeysTool>();
        services.AddSingleton<IVinaCopilotTool, TriggerMobileCatalogSyncTool>();
        services.AddSingleton<IVinaCopilotTool, SearchVehicleSpecsTool>();

        services.AddVinaCorePlatform(opts =>
        {
            opts.ConnectionString = connectionString;
            opts.SystemCode = "MiniGate";
            opts.Persona = new VinaCopilotPersona(
                BotName: "GatewayCopilot",
                SystemCode: "MiniGate",
                RoleTitle: "Trợ lý Vận hành API Gateway & Catalog (DevOps · Tích hợp API · Admin)",
                WelcomeMessage: "Xin chào! Tôi là GatewayCopilot. Tôi có thể theo dõi sức khỏe/P95 API Gateway, liệt kê Partner API Keys, tra cứu MstSpec/MstModel và kích hoạt Mobile Catalog Sync.",
                SuggestedPrompts:
                [
                    "Kiểm tra sức khỏe và độ trễ P95 API Gateway",
                    "Danh sách Partner API Keys và hạn mức ngày",
                    "Tra cứu danh mục MstSpec và MstModel",
                    "Kích hoạt đồng bộ Mobile Catalog cho thiết bị PDA01"
                ],
                SystemInstruction: "Luôn gọi tool để xem telemetry Gateway, liệt kê API keys đã che, tra cứu MstSpec/MstModel hoặc kích hoạt đồng bộ Mobile Catalog (cần Thẻ Xác Nhận).");
            opts.ResolveActor = http => ResolveActor(http);
        });

        return services;
    }

    public static CopilotActorContext ResolveActor(HttpContext http)
    {
        var user = http.User;
        if (user.Identity?.IsAuthenticated == true)
        {
            var uid = user.FindFirstValue("sub")
                ?? user.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? user.FindFirstValue("email")
                ?? user.Identity.Name
                ?? "authenticated-user";
            var email = user.FindFirstValue("email") ?? user.FindFirstValue(ClaimTypes.Email);
            var fullName = user.FindFirstValue("name") ?? user.FindFirstValue(ClaimTypes.Name) ?? email ?? uid;
            var roles = user.FindAll(ClaimTypes.Role)
                .Concat(user.FindAll("role"))
                .Concat(user.FindAll("roles"))
                .SelectMany(c => c.Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (roles.Count == 0) roles.Add("Tích hợp API");

            return new CopilotActorContext(
                UserId: uid,
                Email: email,
                FullName: fullName,
                Roles: roles,
                TenantId: user.FindFirstValue("tenant_id"),
                IpAddress: http.Connection.RemoteIpAddress?.ToString());
        }

        var bearer = http.Request.Headers.Authorization.FirstOrDefault();
        var rawKey = string.Empty;
        if (!string.IsNullOrWhiteSpace(bearer) && bearer.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            rawKey = bearer["Bearer ".Length..].Trim();
        }
        else
        {
            rawKey = http.Request.Headers["X-Api-Key"].FirstOrDefault()?.Trim() ?? string.Empty;
        }

        if (!string.IsNullOrWhiteSpace(rawKey) && !TenantContext.IsBlockedSampleKey(rawKey))
        {
            using var scope = http.RequestServices.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var now = DateTime.Now;
            var client = db.Clients.IgnoreQueryFilters().AsNoTracking()
                .FirstOrDefault(c => c.IsActive &&
                    (c.ApiKey == rawKey || (c.PreviousApiKey == rawKey && c.PreviousKeyGraceUntil != null && c.PreviousKeyGraceUntil > now)));

            if (client is not null)
            {
                IReadOnlyList<string> roles = (client.PlanCode ?? "").ToUpperInvariant() switch
                {
                    "ENTERPRISE" => ["Admin", "DevOps", "Tích hợp API"],
                    "STANDARD" => ["Tích hợp API"],
                    _ => ["Viewer"]
                };

                return new CopilotActorContext(
                    UserId: $"client:{client.Id}:{client.Name}",
                    Email: null,
                    FullName: client.PartnerName ?? client.Name,
                    Roles: roles,
                    TenantId: client.OrgId.ToString(),
                    IpAddress: http.Connection.RemoteIpAddress?.ToString());
            }
        }

        return new CopilotActorContext(
            UserId: "guest",
            Email: null,
            FullName: "Khách truy cập",
            Roles: ["Guest"],
            TenantId: TenantContext.DefaultOrgId.ToString(),
            IpAddress: http.Connection.RemoteIpAddress?.ToString());
    }

    internal static string Arg(IReadOnlyDictionary<string, object?> args, params string[] keys)
    {
        foreach (var k in keys)
        {
            if (args.TryGetValue(k, out var val) && val is not null)
            {
                var s = val.ToString()?.Trim();
                if (!string.IsNullOrWhiteSpace(s)) return s;
            }
        }
        return string.Empty;
    }
}

public sealed class GetGatewayHealthMetricsTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "get_gateway_health_metrics";
    public string DisplayName => "Giám sát Sức khỏe & Telemetry Gateway";
    public string Description => "Xem lưu lượng request, tỷ lệ lỗi, độ trễ P50/P95/P99 và số webhook Dead-Letter trên MiniGate.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.ReadOnly;
    public IReadOnlyList<string> AllowedRoles => ["Admin", "DevOps", "Tích hợp API", "Viewer", "Guest"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("days", "integer", "Số ngày thống kê (mặc định 7)", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
    [
        "suc khoe", "health", "traffic", "luu luong", "do tre", "p95", "p99", "telemetry", "loi gateway", "dlq"
    ];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        var days = 7;
        if (arguments.TryGetValue("days", out var rawDays) && rawDays is not null && int.TryParse(rawDays.ToString(), out var d))
        {
            days = Math.Clamp(d, 1, 90);
        }

        using var scope = scopeFactory.CreateScope();
        var adminSvc = scope.ServiceProvider.GetRequiredService<IGateAdminService>();
        var dash = await adminSvc.DashboardAsync();
        var telemetry = await adminSvc.TelemetryAsync(days);

        var rows = telemetry.PerRoute.Take(10).Select(r => (IReadOnlyList<string>)new[]
        {
            r.Route,
            $"{r.Requests:N0}",
            $"{r.Errors:N0} ({r.ErrorRatePct}%)",
            $"{r.AvgLatencyMs:N1} ms",
            $"{r.P95Ms} ms",
            $"{r.P99Ms} ms"
        }).ToList();

        return new CopilotToolResult(
            Summary: $"Gateway Health ({days} ngày): {dash.ActiveRoutes}/{dash.Routes} tuyến hoạt động · {telemetry.TotalRequests:N0} requests · Lỗi {telemetry.ErrorCount} ({telemetry.ErrorRatePct}%) · P95={telemetry.P95Ms}ms · P99={telemetry.P99Ms}ms · DLQ={telemetry.DeadLetterCount}.",
            Table: rows.Count > 0
                ? new CopilotTableData("Telemetry theo tuyến định tuyến", ["Tuyến", "Requests", "Lỗi (%)", "Avg Latency", "P95", "P99"], rows)
                : null,
            ExportLinks:
            [
                new("Xuất Excel Gateway (.xlsx)", "xlsx", "/api/v1/export/gateway.xlsx"),
                new("In Báo cáo Gateway (.pdf)", "pdf", "/api/v1/export/gateway.pdf")
            ]);
    }
}

public sealed class ListPartnerApiKeysTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "list_partner_api_keys";
    public string DisplayName => "Danh sách Partner API Keys";
    public string Description => "Liệt kê các API Client đối tác, gói cước, trạng thái, phạm vi route và hạn mức sử dụng hàng ngày (key được che bảo mật).";
    public CopilotAccessMode AccessMode => CopilotAccessMode.ReadOnly;
    public IReadOnlyList<string> AllowedRoles => ["Admin", "DevOps", "Tích hợp API"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("query", "string", "Từ khóa lọc tên đối tác hoặc gói (tùy chọn)", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
    [
        "api key", "partner", "doi tac", "client", "quota", "han muc", "key lifecycle"
    ];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        var q = GatewayCopilotPlatformExtensions.Arg(arguments, "query");
        if (IsGenericListPrompt(q)) q = string.Empty;

        using var scope = scopeFactory.CreateScope();
        var adminSvc = scope.ServiceProvider.GetRequiredService<IGateAdminService>();
        var clients = await adminSvc.ClientsAsync();

        var filtered = string.IsNullOrWhiteSpace(q)
            ? clients
            : clients.Where(c =>
                c.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                c.PartnerName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                c.PlanCode.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();

        if (filtered.Count == 0 && !string.IsNullOrWhiteSpace(q)) filtered = clients;

        var rows = filtered.Take(12).Select(c => (IReadOnlyList<string>)new[]
        {
            c.Name,
            c.MaskedKey,
            c.PlanCode,
            c.Status,
            $"{c.DailyUsed:N0} / {c.DailyQuota:N0}",
            c.AllowedScopes
        }).ToList();

        return new CopilotToolResult(
            Summary: $"Đang quản lý {filtered.Count} Partner API Keys (đã che khóa bí mật).",
            Table: new CopilotTableData("Partner API Keys & Quota", ["Client", "Key (Masked)", "Gói", "Trạng thái", "Sử dụng / Quota", "Scopes"], rows),
            ExportLinks:
            [
                new("Xuất Excel API Keys (.xlsx)", "xlsx", "/api/v1/export/gateway.xlsx")
            ]);
    }

    private static bool IsGenericListPrompt(string q)
    {
        var n = VinaVietnameseIntentRouter.Normalize(q);
        return string.IsNullOrWhiteSpace(n) || n.Contains("danh sach") || n.Contains("partner") || n.Contains("api key");
    }
}

public sealed class TriggerMobileCatalogSyncTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "trigger_mobile_catalog_sync";
    public string DisplayName => "Kích hoạt Đồng bộ Mobile Catalog";
    public string Description => "Chạy đồng bộ danh mục sản phẩm, model, đặc tả và bảng giá xuống thiết bị Mobile/PDA và ghi log MobileCatalogSyncLog.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.Mutating;
    public IReadOnlyList<string> AllowedRoles => ["Admin", "DevOps", "Tích hợp API"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("deviceCode", "string", "Mã thiết bị đồng bộ (mặc định PDA01)", false),
        new("includeInactive", "boolean", "Bao gồm bản ghi ngừng hoạt động hay không", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
    [
        "dong bo", "sync catalog", "mobile catalog", "kich hoat", "pda", "cap nhat danh muc"
    ];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        var deviceCode = GatewayCopilotPlatformExtensions.Arg(arguments, "deviceCode", "code");
        if (string.IsNullOrWhiteSpace(deviceCode))
        {
            var raw = GatewayCopilotPlatformExtensions.Arg(arguments, "query");
            deviceCode = raw.Contains("POS", StringComparison.OrdinalIgnoreCase) ? "POS01" : "PDA01";
        }

        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var modelsCount = await db.MstModels.AsNoTracking().CountAsync(x => x.FlagActive == "1", ct);
        var specsCount = await db.MstSpecs.AsNoTracking().CountAsync(x => x.FlagActive == "1", ct);
        var pricesCount = await db.MstSpecPrices.AsNoTracking().CountAsync(x => x.FlagActive == "1", ct);
        var pidsCount = await db.PrdProductIDs.AsNoTracking().CountAsync(ct);

        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var rawKey = $"1001|DEMO|{modelsCount}|{specsCount}|{pricesCount}|{pidsCount}|{nowUtc}";
        var checksum = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawKey))).ToLowerInvariant();

        var entry = new MobileCatalogSyncLog
        {
            OrgID = "1001",
            NetworkID = "DEMO",
            DeviceCode = deviceCode,
            SyncCursorUtc = "",
            SyncedModels = modelsCount,
            SyncedSpecs = specsCount,
            SyncedPrices = pricesCount,
            SyncedProductIds = pidsCount,
            ChecksumSha256 = checksum,
            SyncedAtUtc = nowUtc
        };
        db.MobileCatalogSyncLogs.Add(entry);
        await db.SaveChangesAsync(ct);

        var syncCode = $"SYNC-{entry.Id}";
        return new CopilotToolResult(
            Summary: $"Đã đồng bộ Mobile Catalog ({syncCode}) cho thiết bị {deviceCode}: {modelsCount} Models, {specsCount} Specs, {pricesCount} Bảng giá, {pidsCount} ProductIDs.",
            Table: new CopilotTableData("Kết quả Mobile Catalog Sync", ["Mã Sync", "Thiết bị", "Models", "Specs", "Giá", "Checksum SHA-256"],
            [[syncCode, deviceCode, modelsCount.ToString(), specsCount.ToString(), pricesCount.ToString(), checksum[..16] + "..."]]),
            EntityCode: syncCode);
    }
}

public sealed class SearchVehicleSpecsTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "search_vehicle_specs";
    public string DisplayName => "Tra cứu Danh mục MstSpec / MstModel";
    public string Description => "Tra cứu thông số kỹ thuật, dòng sản phẩm/thiết bị và bảng giá từ bảng MstSpec và MstModel.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.ReadOnly;
    public IReadOnlyList<string> AllowedRoles => ["Admin", "DevOps", "Tích hợp API", "Viewer", "Guest"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("query", "string", "Từ khóa mã/tên Spec hoặc Model", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
    [
        "mstspec", "mstmodel", "spec", "model", "dac ta", "thiet bi", "danh muc san pham", "tra cuu spec"
    ];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        var raw = GatewayCopilotPlatformExtensions.Arg(arguments, "query", "code");
        var term = IsGenericSpecPrompt(raw) ? string.Empty : raw;

        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var models = await db.MstModels.AsNoTracking().ToDictionaryAsync(m => m.ModelCode, m => m.ModelName, ct);
        var prices = await db.MstSpecPrices.AsNoTracking()
            .GroupBy(p => p.SpecCode)
            .ToDictionaryAsync(g => g.Key, g => g.First().SellPrice, ct);
        var specs = await db.MstSpecs.AsNoTracking().OrderBy(s => s.SpecCode).ToListAsync(ct);

        var matched = string.IsNullOrWhiteSpace(term)
            ? specs
            : specs.Where(s =>
                s.SpecCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.SpecName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.ModelCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.SpecType2.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();

        if (matched.Count == 0 && !string.IsNullOrWhiteSpace(term)) matched = specs;

        var rows = matched.Take(10).Select(s => (IReadOnlyList<string>)new[]
        {
            s.SpecCode,
            s.SpecName,
            models.TryGetValue(s.ModelCode, out var mn) ? $"{s.ModelCode} ({mn})" : s.ModelCode,
            s.SpecType1 + " / " + s.SpecType2,
            prices.TryGetValue(s.SpecCode, out var pr) ? $"{pr:N0} đ" : "—"
        }).ToList();

        return new CopilotToolResult(
            Summary: $"Tìm thấy {rows.Count} đặc tả trong MstSpec / MstModel.",
            Table: new CopilotTableData("Danh mục MstSpec & MstModel", ["Mã Spec", "Tên đặc tả", "Model", "Phân loại", "Giá bán"], rows),
            EntityCode: rows.Count > 0 ? rows[0][0] : null);
    }

    private static bool IsGenericSpecPrompt(string q)
    {
        var n = VinaVietnameseIntentRouter.Normalize(q);
        return string.IsNullOrWhiteSpace(n) || n.Contains("mstspec") || n.Contains("mstmodel") || n.Contains("danh muc");
    }
}
