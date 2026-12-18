using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Services;

public record GateDash(int Routes, int ActiveRoutes, int Clients, int Requests24h, double AvgLatency,
    List<(int Code, int Count)> ByStatus, List<(string Route, int Count)> TopRoutes);

public record TelemetryRouteItem(string Route, int Requests, int Errors, double ErrorRatePct,
    double AvgLatencyMs, long P50Ms, long P95Ms, long P99Ms, long MaxLatencyMs);

public record PartnerQuotaItem(int ClientId, string Name, string PartnerName, string PlanCode, string Status,
    int RateLimitPerMin, int DailyQuota, int DailyUsed, double UtilizationPct, string AllowedScopes, DateTime? LastUsedAt);

public record GatewayTelemetrySummary(int WindowDays, int TotalRequests, int ErrorCount, double ErrorRatePct,
    double AvgLatencyMs, long P50Ms, long P95Ms, long P99Ms, long MaxLatencyMs,
    int DeadLetterCount, int RetryingCount,
    List<TelemetryRouteItem> PerRoute, List<PartnerQuotaItem> PartnerQuotas);

public interface IGateAdminService
{
    Task<List<GwRoute>> RoutesAsync();
    Task<int> SaveRouteAsync(GwRoute r);
    Task ToggleRouteAsync(int id);
    Task<List<ApiClient>> ClientsAsync();
    Task<int> CreateClientAsync(string name, int rateLimit);
    Task<int> CreateClientAdvancedAsync(string name, int rateLimit, string? partnerName, string? planCode, string? allowedScopes, int dailyQuota, string? status, DateTime? expiresAt);
    Task UpdateClientAsync(int id, string name, int rateLimit);
    Task UpdateClientAdvancedAsync(int id, string name, int rateLimit, string? partnerName, string? planCode, string? allowedScopes, int dailyQuota, DateTime? expiresAt);
    Task<string> RotateClientKeyAsync(int id);
    Task<(string NewKey, DateTime? GraceUntil)> RotateClientKeyWithGraceAsync(int id, int graceHours = 24);
    Task<ApiClient> SetClientStatusAsync(int id, string status);
    Task ToggleClientAsync(int id);
    Task<List<RequestLog>> LogsAsync(int take = 100);
    Task<GateDash> DashboardAsync();

    // Scoped Rate-Limiting & Route Permissions
    Task<List<GwClientRouteScope>> RouteScopesAsync(int? clientId = null);
    Task<GwClientRouteScope> SaveRouteScopeAsync(GwClientRouteScope scope);
    Task DeleteRouteScopeAsync(int id);

    // Webhook Subscriptions & Dead-Letter Queue
    Task<List<GwWebhookSubscription>> WebhookSubscriptionsAsync();
    Task<GwWebhookSubscription> SaveWebhookSubscriptionAsync(GwWebhookSubscription sub);
    Task DeleteWebhookSubscriptionAsync(int id);
    Task<List<GwWebhookDelivery>> WebhookDeliveriesAsync(string? status = null, int take = 150);
    Task<List<GwWebhookDelivery>> DispatchWebhookEventAsync(string eventType, string payloadJson);
    Task<GwWebhookDelivery> ReplayWebhookDeliveryAsync(int id, bool forceSuccess = false);

    // Partner Quota & Latency Telemetry (P50 / P95 / P99)
    Task<GatewayTelemetrySummary> TelemetryAsync(int days = 7);
}

public class GateAdminService(AppDbContext db, IHttpClientFactory? httpFactory = null) : IGateAdminService
{
    public Task<List<GwRoute>> RoutesAsync() => db.Routes.AsNoTracking().OrderBy(r => r.Prefix).ToListAsync();

    public async Task<int> SaveRouteAsync(GwRoute r)
    {
        if (r.Id > 0)
        {
            var t = await db.Routes.FirstAsync(x => x.Id == r.Id);
            t.Name = r.Name; t.Prefix = r.Prefix.Trim().Trim('/'); t.UpstreamBaseUrl = r.UpstreamBaseUrl.Trim();
            t.RequireAuth = r.RequireAuth; t.TimeoutSeconds = r.TimeoutSeconds;
        }
        else { r.Prefix = r.Prefix.Trim().Trim('/'); db.Routes.Add(r); }
        await db.SaveChangesAsync();
        return r.Id;
    }

    public async Task ToggleRouteAsync(int id)
    {
        var r = await db.Routes.FirstOrDefaultAsync(x => x.Id == id) ?? throw new KeyNotFoundException();
        r.IsActive = !r.IsActive; await db.SaveChangesAsync();
    }

    public Task<List<ApiClient>> ClientsAsync() => db.Clients.AsNoTracking().OrderBy(c => c.Name).ToListAsync();

    public Task<int> CreateClientAsync(string name, int rateLimit)
        => CreateClientAdvancedAsync(name, rateLimit, null, null, null, 50000, "ACTIVE", DateTime.Now.AddYears(1));

    public async Task<int> CreateClientAdvancedAsync(string name, int rateLimit, string? partnerName, string? planCode, string? allowedScopes, int dailyQuota, string? status, DateTime? expiresAt)
    {
        var normStatus = NormalizeStatus(status, "ACTIVE");
        var normPlan = string.IsNullOrWhiteSpace(planCode) ? "STANDARD" : planCode.Trim().ToUpperInvariant();
        var prefix = normStatus == "SANDBOX" ? "gk_sbx_" : "gk_";
        var c = new ApiClient
        {
            Name = name.Trim(),
            ApiKey = prefix + Guid.NewGuid().ToString("N")[..24],
            RateLimitPerMin = rateLimit <= 0 ? 60 : rateLimit,
            PartnerName = string.IsNullOrWhiteSpace(partnerName) ? name.Trim() : partnerName.Trim(),
            PlanCode = normPlan,
            Status = normStatus,
            IsActive = normStatus is not ("SUSPENDED" or "REVOKED"),
            AllowedScopes = string.IsNullOrWhiteSpace(allowedScopes) ? "*" : allowedScopes.Trim(),
            DailyQuota = dailyQuota <= 0 ? 50000 : dailyQuota,
            DailyUsed = 0,
            ExpiresAt = expiresAt ?? DateTime.Now.AddYears(1)
        };
        db.Clients.Add(c);
        await db.SaveChangesAsync();
        return c.Id;
    }

    public async Task ToggleClientAsync(int id)
    {
        var c = await db.Clients.FirstOrDefaultAsync(x => x.Id == id) ?? throw new KeyNotFoundException();
        c.IsActive = !c.IsActive;
        c.Status = c.IsActive ? "ACTIVE" : "SUSPENDED";
        await db.SaveChangesAsync();
    }

    public async Task<ApiClient> SetClientStatusAsync(int id, string status)
    {
        var c = await db.Clients.FirstOrDefaultAsync(x => x.Id == id) ?? throw new KeyNotFoundException();
        var norm = NormalizeStatus(status, "ACTIVE");
        c.Status = norm;
        c.IsActive = norm is not ("SUSPENDED" or "REVOKED");
        if (norm == "REVOKED")
        {
            c.PreviousApiKey = null;
            c.PreviousKeyGraceUntil = null;
        }
        await db.SaveChangesAsync();
        return c;
    }

    public Task UpdateClientAsync(int id, string name, int rateLimit)
        => UpdateClientAdvancedAsync(id, name, rateLimit, null, null, null, 0, null);

    public async Task UpdateClientAdvancedAsync(int id, string name, int rateLimit, string? partnerName, string? planCode, string? allowedScopes, int dailyQuota, DateTime? expiresAt)
    {
        var c = await db.Clients.FirstOrDefaultAsync(x => x.Id == id) ?? throw new KeyNotFoundException();
        c.Name = name.Trim();
        c.RateLimitPerMin = rateLimit <= 0 ? 60 : rateLimit;
        if (!string.IsNullOrWhiteSpace(partnerName)) c.PartnerName = partnerName.Trim();
        if (!string.IsNullOrWhiteSpace(planCode)) c.PlanCode = planCode.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(allowedScopes)) c.AllowedScopes = allowedScopes.Trim();
        if (dailyQuota > 0) c.DailyQuota = dailyQuota;
        if (expiresAt.HasValue) c.ExpiresAt = expiresAt.Value;
        await db.SaveChangesAsync();
    }

    public async Task<string> RotateClientKeyAsync(int id)
    {
        var (newKey, _) = await RotateClientKeyWithGraceAsync(id, 24);
        return newKey;
    }

    public async Task<(string NewKey, DateTime? GraceUntil)> RotateClientKeyWithGraceAsync(int id, int graceHours = 24)
    {
        var c = await db.Clients.FirstOrDefaultAsync(x => x.Id == id) ?? throw new KeyNotFoundException();
        c.PreviousApiKey = c.ApiKey;
        c.PreviousKeyGraceUntil = graceHours > 0 ? DateTime.Now.AddHours(graceHours) : null;
        c.ApiKey = (c.Status == "SANDBOX" ? "gk_sbx_" : "gk_") + Guid.NewGuid().ToString("N")[..24];
        if (graceHours > 0 && c.IsActive) c.Status = "ROTATING";
        await db.SaveChangesAsync();
        return (c.ApiKey, c.PreviousKeyGraceUntil);
    }

    public async Task<List<RequestLog>> LogsAsync(int take = 100) =>
        await db.Logs.AsNoTracking().OrderByDescending(l => l.At).Take(take).ToListAsync();

    public async Task<GateDash> DashboardAsync()
    {
        var since = DateTime.Now.AddHours(-24);
        var logs = await db.Logs.AsNoTracking().Where(l => l.At >= since).ToListAsync();
        var byStatus = logs.GroupBy(l => l.StatusCode).Select(g => (g.Key, g.Count())).OrderBy(x => x.Key).ToList();
        var topRoutes = logs.GroupBy(l => l.RouteName).Select(g => (g.Key, g.Count())).OrderByDescending(x => x.Item2).Take(6).ToList();
        return new GateDash(
            await db.Routes.AsNoTracking().CountAsync(), await db.Routes.AsNoTracking().CountAsync(r => r.IsActive),
            await db.Clients.CountAsync(), logs.Count,
            logs.Count > 0 ? Math.Round(logs.Average(l => l.LatencyMs), 0) : 0,
            byStatus, topRoutes);
    }

    // ─── Route-level Scope & Rate-Limit Policy Engine ───────────────────────
    public async Task<List<GwClientRouteScope>> RouteScopesAsync(int? clientId = null)
    {
        var q = db.ClientRouteScopes.AsNoTracking().AsQueryable();
        if (clientId is > 0) q = q.Where(s => s.ClientId == clientId.Value);
        return await q.OrderBy(s => s.ClientName).ThenBy(s => s.RoutePrefix).ToListAsync();
    }

    public async Task<GwClientRouteScope> SaveRouteScopeAsync(GwClientRouteScope scope)
    {
        var cleanPrefix = scope.RoutePrefix.Trim().Trim('/').ToLowerInvariant();
        if (scope.ClientId <= 0 || string.IsNullOrWhiteSpace(cleanPrefix))
            throw new ArgumentException("Cần chọn ClientId và RoutePrefix hợp lệ.");
        var client = await db.Clients.FirstOrDefaultAsync(c => c.Id == scope.ClientId) ?? throw new KeyNotFoundException("Không tìm thấy API Client.");
        var existing = await db.ClientRouteScopes.FirstOrDefaultAsync(s =>
            (scope.Id > 0 && s.Id == scope.Id) || (s.ClientId == scope.ClientId && s.RoutePrefix == cleanPrefix));
        if (existing != null)
        {
            existing.ClientName = client.Name;
            existing.RoutePrefix = cleanPrefix;
            existing.AllowedMethods = string.IsNullOrWhiteSpace(scope.AllowedMethods) ? "*" : scope.AllowedMethods.Trim().ToUpperInvariant();
            existing.CustomRateLimitPerMin = scope.CustomRateLimitPerMin;
            existing.IsAllowed = scope.IsAllowed;
            await db.SaveChangesAsync();
            return existing;
        }
        scope.ClientName = client.Name;
        scope.RoutePrefix = cleanPrefix;
        scope.AllowedMethods = string.IsNullOrWhiteSpace(scope.AllowedMethods) ? "*" : scope.AllowedMethods.Trim().ToUpperInvariant();
        scope.CreatedAt = DateTime.Now;
        db.ClientRouteScopes.Add(scope);
        await db.SaveChangesAsync();
        return scope;
    }

    public async Task DeleteRouteScopeAsync(int id)
    {
        var s = await db.ClientRouteScopes.FirstOrDefaultAsync(x => x.Id == id) ?? throw new KeyNotFoundException();
        db.ClientRouteScopes.Remove(s);
        await db.SaveChangesAsync();
    }

    // ─── Webhook Subscriptions & Retry / Dead-Letter Queue ──────────────────
    public Task<List<GwWebhookSubscription>> WebhookSubscriptionsAsync()
        => db.WebhookSubscriptions.AsNoTracking().OrderBy(w => w.PartnerName).ToListAsync();

    public async Task<GwWebhookSubscription> SaveWebhookSubscriptionAsync(GwWebhookSubscription sub)
    {
        if (string.IsNullOrWhiteSpace(sub.PartnerName) || string.IsNullOrWhiteSpace(sub.TargetUrl))
            throw new ArgumentException("Cần nhập PartnerName và TargetUrl.");
        if (sub.Id > 0)
        {
            var cur = await db.WebhookSubscriptions.FirstOrDefaultAsync(x => x.Id == sub.Id) ?? throw new KeyNotFoundException();
            cur.PartnerName = sub.PartnerName.Trim();
            cur.TargetUrl = sub.TargetUrl.Trim();
            cur.EventTypes = string.IsNullOrWhiteSpace(sub.EventTypes) ? "*" : sub.EventTypes.Trim();
            cur.MaxRetries = Math.Clamp(sub.MaxRetries, 1, 10);
            cur.IsActive = sub.IsActive;
            if (!string.IsNullOrWhiteSpace(sub.SecretKey)) cur.SecretKey = sub.SecretKey.Trim();
            await db.SaveChangesAsync();
            return cur;
        }
        sub.PartnerName = sub.PartnerName.Trim();
        sub.TargetUrl = sub.TargetUrl.Trim();
        sub.EventTypes = string.IsNullOrWhiteSpace(sub.EventTypes) ? "*" : sub.EventTypes.Trim();
        sub.MaxRetries = Math.Clamp(sub.MaxRetries <= 0 ? 3 : sub.MaxRetries, 1, 10);
        sub.SecretKey = string.IsNullOrWhiteSpace(sub.SecretKey) ? "whsec_" + Guid.NewGuid().ToString("N")[..20] : sub.SecretKey.Trim();
        sub.CreatedAt = DateTime.Now;
        db.WebhookSubscriptions.Add(sub);
        await db.SaveChangesAsync();
        return sub;
    }

    public async Task DeleteWebhookSubscriptionAsync(int id)
    {
        var sub = await db.WebhookSubscriptions.FirstOrDefaultAsync(x => x.Id == id) ?? throw new KeyNotFoundException();
        db.WebhookSubscriptions.Remove(sub);
        await db.SaveChangesAsync();
    }

    public async Task<List<GwWebhookDelivery>> WebhookDeliveriesAsync(string? status = null, int take = 150)
    {
        var q = db.WebhookDeliveries.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim().ToUpperInvariant();
            q = q.Where(d => d.Status == st);
        }
        return await q.OrderByDescending(d => d.CreatedAt).ThenByDescending(d => d.Id).Take(Math.Clamp(take, 1, 500)).AsNoTracking().ToListAsync();
    }

    public async Task<List<GwWebhookDelivery>> DispatchWebhookEventAsync(string eventType, string payloadJson)
    {
        var evt = string.IsNullOrWhiteSpace(eventType) ? "gateway.ping" : eventType.Trim();
        var body = string.IsNullOrWhiteSpace(payloadJson) ? "{}" : payloadJson;
        var subs = await db.WebhookSubscriptions.AsNoTracking().Where(s => s.IsActive).ToListAsync();
        var matched = subs.Where(s =>
            s.EventTypes.Trim() == "*" ||
            s.EventTypes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Contains(evt, StringComparer.OrdinalIgnoreCase)).ToList();

        var created = new List<GwWebhookDelivery>();
        foreach (var sub in matched)
        {
            var sig = ComputeHmacSha256(sub.SecretKey, body);
            var delivery = new GwWebhookDelivery
            {
                SubscriptionId = sub.Id,
                PartnerName = sub.PartnerName,
                EventType = evt,
                TargetUrl = sub.TargetUrl,
                PayloadJson = body,
                SignatureHmac = sig,
                AttemptCount = 1,
                MaxRetries = Math.Max(1, sub.MaxRetries),
                Status = "PENDING",
                CreatedAt = DateTime.Now
            };
            await ExecuteDeliveryAttemptAsync(delivery, forceSuccess: false);
            db.WebhookDeliveries.Add(delivery);
            created.Add(delivery);
        }
        await db.SaveChangesAsync();
        return created;
    }

    public async Task<GwWebhookDelivery> ReplayWebhookDeliveryAsync(int id, bool forceSuccess = false)
    {
        var d = await db.WebhookDeliveries.FirstOrDefaultAsync(x => x.Id == id) ?? throw new KeyNotFoundException();
        var sub = await db.WebhookSubscriptions.AsNoTracking().FirstOrDefaultAsync(s => s.Id == d.SubscriptionId);
        d.AttemptCount += 1;
        d.SignatureHmac = ComputeHmacSha256(sub?.SecretKey ?? "whsec_default", d.PayloadJson);
        await ExecuteDeliveryAttemptAsync(d, forceSuccess);
        await db.SaveChangesAsync();
        return d;
    }

    private async Task ExecuteDeliveryAttemptAsync(GwWebhookDelivery d, bool forceSuccess)
    {
        // Mock endpoints hoặc forceSuccess cho phép kiểm thử retry -> DLQ -> replay deterministically không phụ thuộc mạng ngoài
        if (forceSuccess || d.TargetUrl.StartsWith("mock://ok", StringComparison.OrdinalIgnoreCase))
        {
            d.Status = "DELIVERED";
            d.LastHttpStatus = 200;
            d.LastError = null;
            d.NextRetryAt = null;
            d.DeliveredAt = DateTime.Now;
            return;
        }
        if (d.TargetUrl.StartsWith("mock://fail", StringComparison.OrdinalIgnoreCase) ||
            d.TargetUrl.Contains("-fail", StringComparison.OrdinalIgnoreCase))
        {
            d.LastHttpStatus = 503;
            d.LastError = $"Simulated endpoint failure (attempt {d.AttemptCount}/{d.MaxRetries})";
            if (d.AttemptCount >= d.MaxRetries)
            {
                d.Status = "DEAD_LETTER";
                d.NextRetryAt = null;
            }
            else
            {
                d.Status = "RETRYING";
                d.NextRetryAt = DateTime.Now.AddSeconds(Math.Pow(2, d.AttemptCount) * 30);
            }
            return;
        }
        if (d.TargetUrl.Contains("mock.vinacore.vn", StringComparison.OrdinalIgnoreCase))
        {
            d.Status = "DELIVERED";
            d.LastHttpStatus = 200;
            d.LastError = null;
            d.NextRetryAt = null;
            d.DeliveredAt = DateTime.Now;
            return;
        }

        try
        {
            var client = httpFactory?.CreateClient() ?? new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(5);
            using var req = new HttpRequestMessage(HttpMethod.Post, d.TargetUrl);
            req.Content = new StringContent(d.PayloadJson, Encoding.UTF8, "application/json");
            req.Headers.TryAddWithoutValidation("X-MiniGate-Event", d.EventType);
            req.Headers.TryAddWithoutValidation("X-MiniGate-Signature", d.SignatureHmac);
            using var resp = await client.SendAsync(req);
            d.LastHttpStatus = (int)resp.StatusCode;
            if ((int)resp.StatusCode >= 200 && (int)resp.StatusCode < 300)
            {
                d.Status = "DELIVERED";
                d.LastError = null;
                d.NextRetryAt = null;
                d.DeliveredAt = DateTime.Now;
            }
            else
            {
                d.LastError = $"HTTP {(int)resp.StatusCode}";
                d.Status = d.AttemptCount >= d.MaxRetries ? "DEAD_LETTER" : "RETRYING";
                d.NextRetryAt = d.Status == "RETRYING" ? DateTime.Now.AddSeconds(Math.Pow(2, d.AttemptCount) * 30) : null;
            }
        }
        catch (Exception ex)
        {
            d.LastHttpStatus = 502;
            d.LastError = ex.Message;
            d.Status = d.AttemptCount >= d.MaxRetries ? "DEAD_LETTER" : "RETRYING";
            d.NextRetryAt = d.Status == "RETRYING" ? DateTime.Now.AddSeconds(Math.Pow(2, d.AttemptCount) * 30) : null;
        }
    }

    public static string ComputeHmacSha256(string secret, string payload)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret ?? ""));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload ?? ""));
        return "sha256=" + Convert.ToHexString(hash).ToLowerInvariant();
    }

    // ─── Partner Quota & Latency Percentiles (P50 / P95 / P99) ────────────────
    public async Task<GatewayTelemetrySummary> TelemetryAsync(int days = 7)
    {
        var d = Math.Clamp(days, 1, 90);
        var from = DateTime.Now.Date.AddDays(-(d - 1));
        var logs = await db.Logs.AsNoTracking().Where(l => l.At >= from)
            .Select(l => new { l.RouteName, l.ClientName, l.StatusCode, l.LatencyMs })
            .ToListAsync();
        var clients = await db.Clients.AsNoTracking().OrderByDescending(c => c.DailyUsed).ToListAsync();
        var dlqCount = await db.WebhookDeliveries.AsNoTracking().CountAsync(w => w.Status == "DEAD_LETTER");
        var retryCount = await db.WebhookDeliveries.AsNoTracking().CountAsync(w => w.Status == "RETRYING");

        var allLat = logs.Select(l => l.LatencyMs).OrderBy(x => x).ToList();
        var perRoute = logs.GroupBy(l => l.RouteName).Select(g =>
        {
            var lats = g.Select(x => x.LatencyMs).OrderBy(x => x).ToList();
            var errs = g.Count(x => x.StatusCode >= 400);
            var cnt = g.Count();
            return new TelemetryRouteItem(
                g.Key,
                cnt,
                errs,
                cnt == 0 ? 0 : Math.Round(errs * 100.0 / cnt, 2),
                cnt == 0 ? 0 : Math.Round(lats.Average(), 1),
                Percentile(lats, 50),
                Percentile(lats, 95),
                Percentile(lats, 99),
                lats.Count == 0 ? 0 : lats[^1]);
        }).OrderByDescending(x => x.Requests).ToList();

        var quotas = clients.Select(c => new PartnerQuotaItem(
            c.Id,
            c.Name,
            string.IsNullOrWhiteSpace(c.PartnerName) ? c.Name : c.PartnerName,
            c.PlanCode,
            c.Status,
            c.RateLimitPerMin,
            c.DailyQuota,
            c.DailyUsed,
            c.DailyQuota <= 0 ? 0 : Math.Round(c.DailyUsed * 100.0 / c.DailyQuota, 2),
            c.AllowedScopes,
            c.LastUsedAt)).ToList();

        var totalErr = logs.Count(l => l.StatusCode >= 400);
        return new GatewayTelemetrySummary(
            d,
            logs.Count,
            totalErr,
            logs.Count == 0 ? 0 : Math.Round(totalErr * 100.0 / logs.Count, 2),
            allLat.Count == 0 ? 0 : Math.Round(allLat.Average(), 1),
            Percentile(allLat, 50),
            Percentile(allLat, 95),
            Percentile(allLat, 99),
            allLat.Count == 0 ? 0 : allLat[^1],
            dlqCount,
            retryCount,
            perRoute,
            quotas);
    }

    public static long Percentile(IReadOnlyList<long> sortedValues, int percentile)
    {
        if (sortedValues.Count == 0) return 0;
        var rank = (int)Math.Ceiling(percentile / 100.0 * sortedValues.Count) - 1;
        return sortedValues[Math.Clamp(rank, 0, sortedValues.Count - 1)];
    }

    private static string NormalizeStatus(string? status, string fallback)
    {
        var s = (status ?? "").Trim().ToUpperInvariant();
        return s is "SANDBOX" or "ACTIVE" or "ROTATING" or "SUSPENDED" or "REVOKED" ? s : fallback;
    }
}
