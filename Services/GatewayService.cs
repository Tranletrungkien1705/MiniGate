using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Services;

/// <summary>Kết quả kiểm tra hạn mức cửa sổ trượt 1 phút cho Gateway.</summary>
public readonly record struct RateLimitDecision(bool Allowed, int Limit, int Remaining, long ResetUnixSeconds);

/// <summary>Giới hạn tần suất theo client (hoặc scope tuyến), cửa sổ 1 phút (in-memory).</summary>
public sealed class RateLimiter
{
    private readonly ConcurrentDictionary<string, int> _buckets = new();

    /// <summary>Kiểm tra và trả về chi tiết hạn mức kèm thông số header X-RateLimit-*.</summary>
    public RateLimitDecision CheckAndIncrement(int clientId, int limitPerMin, string scopeSuffix = "*")
    {
        var now = DateTime.UtcNow;
        var nextMin = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, DateTimeKind.Utc).AddMinutes(1);
        var resetUnix = new DateTimeOffset(nextMin).ToUnixTimeSeconds();
        if (limitPerMin <= 0)
            return new RateLimitDecision(true, 0, int.MaxValue, resetUnix);

        var key = $"{clientId}:{scopeSuffix}:{now:yyyyMMddHHmm}";
        var n = _buckets.AddOrUpdate(key, 1, (_, v) => v + 1);
        if (_buckets.Count > 3000)
        {
            var hhmm = now.ToString("HHmm");
            foreach (var k in _buckets.Keys)
                if (!k.EndsWith(hhmm, StringComparison.Ordinal))
                    _buckets.TryRemove(k, out _);
        }
        return new RateLimitDecision(n <= limitPerMin, limitPerMin, Math.Max(0, limitPerMin - n), resetUnix);
    }

    /// <returns>true nếu còn hạn mức; false nếu vượt.</returns>
    public bool Allow(int clientId, int limitPerMin) => CheckAndIncrement(clientId, limitPerMin).Allowed;
}

/// <summary>Định tuyến &amp; chuyển tiếp request /gw/{prefix}/... tới upstream, kèm auth lifecycle + route scope + rate limit + daily quota + log.</summary>
public sealed class GatewayProxy(IServiceProvider sp, IHttpClientFactory httpFactory, RateLimiter limiter)
{
    private static readonly HashSet<string> HopByHop = new(StringComparer.OrdinalIgnoreCase)
        { "Host", "Connection", "Keep-Alive", "Transfer-Encoding", "Upgrade", "Proxy-Connection", "X-Api-Key" };

    public async Task InvokeAsync(HttpContext ctx, string path)
    {
        var sw = Stopwatch.StartNew();
        var parts = (path ?? "").Split('/', 2, StringSplitOptions.RemoveEmptyEntries);
        var prefix = parts.Length > 0 ? parts[0] : "";
        var rest = parts.Length > 1 ? parts[1] : "";
        var corrId = ctx.Request.Headers["X-Correlation-ID"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(corrId)) corrId = Guid.NewGuid().ToString("N")[..12];

        using var scope = sp.CreateScope();
        var tenant = scope.ServiceProvider.GetRequiredService<ITenantContext>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // 1. Resolve API Client qua khóa hiện hành hoặc khóa cũ trong thời gian ân hạn (Grace Window)
        var apiKey = ctx.Request.Headers["X-Api-Key"].FirstOrDefault();
        if (TenantContext.IsBlockedSampleKey(apiKey)) apiKey = null;
        ApiClient? matchedClient = null;
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            var now = DateTime.Now;
            matchedClient = await db.Clients.IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.ApiKey == apiKey ||
                    (c.PreviousApiKey == apiKey && c.PreviousKeyGraceUntil != null && c.PreviousKeyGraceUntil > now));
        }

        var clientIsUsable = matchedClient != null
            && matchedClient.IsActive
            && !string.Equals(matchedClient.Status, "SUSPENDED", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(matchedClient.Status, "REVOKED", StringComparison.OrdinalIgnoreCase)
            && (matchedClient.ExpiresAt == null || matchedClient.ExpiresAt > DateTime.Now);

        var activeClient = clientIsUsable ? matchedClient : null;
        tenant.OrgId = activeClient?.OrgId ?? matchedClient?.OrgId ?? TenantContext.DefaultOrgId;

        var route = await db.Routes.FirstOrDefaultAsync(r => r.Prefix == prefix && r.IsActive);

        async Task Log(int status, string upstream, string routeName)
        {
            db.Logs.Add(new RequestLog
            {
                OrgId = tenant.OrgId,
                RouteId = route?.Id,
                ClientId = activeClient?.Id ?? matchedClient?.Id,
                RouteName = routeName,
                ClientName = activeClient?.Name ?? matchedClient?.Name ?? "anonymous",
                Method = ctx.Request.Method,
                Path = "/" + (path ?? ""),
                UpstreamUrl = upstream,
                StatusCode = status,
                LatencyMs = sw.ElapsedMilliseconds,
                CorrelationId = corrId
            });
            try { await db.SaveChangesAsync(); } catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("[VinaCore] Suppressed error: {0}", ex.Message); }
        }

        ctx.Response.Headers["X-Correlation-ID"] = corrId;

        if (route == null)
        {
            ctx.Response.StatusCode = 404;
            await ctx.Response.WriteAsJsonAsync(new { error = $"Không có tuyến cho '/{prefix}'." });
            await Log(404, "", prefix);
            return;
        }

        // Nếu client gửi X-Api-Key nhưng bị SUSPENDED/REVOKED/hết hạn → 403 ngay
        if (matchedClient != null && !clientIsUsable)
        {
            ctx.Response.StatusCode = 403;
            await ctx.Response.WriteAsJsonAsync(new
            {
                error = $"API Client đang ở trạng thái '{matchedClient.Status}' hoặc đã hết hạn."
            });
            await Log(403, "", route.Name);
            return;
        }

        if (route.RequireAuth && activeClient == null)
        {
            ctx.Response.StatusCode = 401;
            await ctx.Response.WriteAsJsonAsync(new { error = "Tuyến yêu cầu X-Api-Key hợp lệ." });
            await Log(401, "", route.Name);
            return;
        }

        // 2. Kiểm tra phạm vi tuyến (Route-level Scope & Method) + Rate Limit + Daily Quota
        if (activeClient != null)
        {
            var routeScope = await db.ClientRouteScopes
                .FirstOrDefaultAsync(s => s.ClientId == activeClient.Id && s.RoutePrefix == prefix);

            if (routeScope != null && !routeScope.IsAllowed)
            {
                ctx.Response.StatusCode = 403;
                await ctx.Response.WriteAsJsonAsync(new { error = $"Client không được phép truy cập tuyến '/{prefix}'." });
                await Log(403, "", route.Name);
                return;
            }

            if (routeScope != null && !string.IsNullOrWhiteSpace(routeScope.AllowedMethods) && routeScope.AllowedMethods.Trim() != "*")
            {
                var allowedMethods = routeScope.AllowedMethods
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (!allowedMethods.Contains(ctx.Request.Method, StringComparer.OrdinalIgnoreCase))
                {
                    ctx.Response.StatusCode = 403;
                    await ctx.Response.WriteAsJsonAsync(new { error = $"Phương thức {ctx.Request.Method} không thuộc scope '{routeScope.AllowedMethods}'." });
                    await Log(403, "", route.Name);
                    return;
                }
            }

            if (routeScope == null && !string.IsNullOrWhiteSpace(activeClient.AllowedScopes) && activeClient.AllowedScopes.Trim() != "*")
            {
                var allowedPrefixes = activeClient.AllowedScopes
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (!allowedPrefixes.Contains(prefix, StringComparer.OrdinalIgnoreCase))
                {
                    ctx.Response.StatusCode = 403;
                    await ctx.Response.WriteAsJsonAsync(new { error = $"API Key chỉ giới hạn cho phạm vi [{activeClient.AllowedScopes}]." });
                    await Log(403, "", route.Name);
                    return;
                }
            }

            if (activeClient.DailyQuota > 0 && activeClient.DailyUsed >= activeClient.DailyQuota)
            {
                ctx.Response.StatusCode = 429;
                ctx.Response.Headers["X-RateLimit-Limit"] = activeClient.DailyQuota.ToString();
                ctx.Response.Headers["X-RateLimit-Remaining"] = "0";
                await ctx.Response.WriteAsJsonAsync(new { error = $"Đã hết hạn mức ngày ({activeClient.DailyQuota:N0} req/ngày)." });
                await Log(429, "", route.Name);
                return;
            }

            var effectiveLimit = routeScope?.CustomRateLimitPerMin is > 0
                ? routeScope.CustomRateLimitPerMin.Value
                : activeClient.RateLimitPerMin;
            var scopeBucket = routeScope != null ? prefix : "*";
            var decision = limiter.CheckAndIncrement(activeClient.Id, effectiveLimit, scopeBucket);

            if (decision.Limit > 0)
            {
                ctx.Response.Headers["X-RateLimit-Limit"] = decision.Limit.ToString();
                ctx.Response.Headers["X-RateLimit-Remaining"] = decision.Remaining.ToString();
                ctx.Response.Headers["X-RateLimit-Reset"] = decision.ResetUnixSeconds.ToString();
            }

            if (!decision.Allowed)
            {
                ctx.Response.StatusCode = 429;
                await ctx.Response.WriteAsJsonAsync(new { error = $"Vượt hạn mức {effectiveLimit} req/phút." });
                await Log(429, "", route.Name);
                return;
            }

            activeClient.DailyUsed += 1;
            activeClient.LastUsedAt = DateTime.Now;
        }

        // 3. Chuyển tiếp Upstream
        var upstreamUrl = route.UpstreamBaseUrl.TrimEnd('/') + "/" + rest + ctx.Request.QueryString;
        try
        {
            var http = httpFactory.CreateClient();
            http.Timeout = TimeSpan.FromSeconds(Math.Clamp(route.TimeoutSeconds, 1, 120));
            var req = new HttpRequestMessage(new HttpMethod(ctx.Request.Method), upstreamUrl);
            if (ctx.Request.ContentLength > 0 || ctx.Request.Headers.ContainsKey("Transfer-Encoding"))
            {
                ctx.Request.EnableBuffering();
                var ms = new MemoryStream();
                await ctx.Request.Body.CopyToAsync(ms);
                ms.Position = 0;
                req.Content = new StreamContent(ms);
                if (ctx.Request.ContentType is { } ct) req.Content.Headers.TryAddWithoutValidation("Content-Type", ct);
            }
            foreach (var h in ctx.Request.Headers)
                if (!HopByHop.Contains(h.Key) && !h.Key.StartsWith("Content-", StringComparison.OrdinalIgnoreCase))
                    req.Headers.TryAddWithoutValidation(h.Key, h.Value.ToArray());

            using var resp = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ctx.RequestAborted);
            ctx.Response.StatusCode = (int)resp.StatusCode;
            foreach (var h in resp.Content.Headers)
                if (!h.Key.Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
                    ctx.Response.Headers[h.Key] = h.Value.ToArray();
            ctx.Response.Headers["X-Gateway-Route"] = route.Prefix; // prefix ASCII (route.Name có tiếng Việt → header non-ASCII làm Kestrel ném → 502)
            await resp.Content.CopyToAsync(ctx.Response.Body, ctx.RequestAborted);
            await Log((int)resp.StatusCode, upstreamUrl, route.Name);
        }
        catch (Exception ex)
        {
            ctx.Response.StatusCode = 502;
            await ctx.Response.WriteAsJsonAsync(new { error = "Upstream lỗi/không phản hồi.", detail = ex.Message });
            await Log(502, upstreamUrl, route.Name);
        }
    }
}
