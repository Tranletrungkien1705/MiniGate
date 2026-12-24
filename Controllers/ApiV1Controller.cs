using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;
using MiniGate.Services;

namespace MiniGate.Controllers;

/// <summary>
/// API JSON cho SPA React (admin gateway) + REST API cho Inventory & InBrand (port 1:1 MobileGate).
/// Quản lý tuyến (route → upstream), client (API key + rate limit), nhật ký request, và dữ liệu Kho / Tem InBrand.
/// </summary>
[ApiController]
[Route("api/v1")]
[Produces("application/json")]
[Authorize(Policy = "PlatformAdmin")]
public class ApiV1Controller(IGateAdminService svc, ICache cache, ITenantContext tenant, AppDbContext db) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var key = $"gate:dash:{tenant.OrgId}";
        var hit = await cache.GetAsync<DashDto>(key);
        if (hit != null) { Response.Headers["X-Cache"] = "HIT"; return Ok(hit); }
        var d = await svc.DashboardAsync();
        var dto = new DashDto(d.Routes, d.ActiveRoutes, d.Clients, d.Requests24h, d.AvgLatency,
            d.ByStatus.Select(x => new CodeCountDto(x.Code, x.Count)).ToList(),
            d.TopRoutes.Select(x => new RouteCountDto(x.Route, x.Count)).ToList());
        await cache.SetAsync(key, dto, TimeSpan.FromSeconds(20));
        Response.Headers["X-Cache"] = "MISS";
        return Ok(dto);
    }

    [HttpGet("routes")]
    public async Task<IActionResult> Routes()
        => Ok((await svc.RoutesAsync()).Select(r => new { r.Id, r.Name, r.Prefix, r.UpstreamBaseUrl, r.RequireAuth, r.TimeoutSeconds, r.IsActive }));

    [HttpPost("routes")]
    [Authorize(Policy = "GateAdmin")]
    public async Task<IActionResult> SaveRoute([FromBody] RouteReq r)
    {
        if (string.IsNullOrWhiteSpace(r.Prefix) || string.IsNullOrWhiteSpace(r.UpstreamBaseUrl))
            return BadRequest(new { error = "Cần prefix và upstream URL." });
        var id = await svc.SaveRouteAsync(new GwRoute
        {
            Id = r.Id, Name = r.Name ?? r.Prefix, Prefix = r.Prefix.Trim(), UpstreamBaseUrl = r.UpstreamBaseUrl.Trim(),
            RequireAuth = r.RequireAuth, TimeoutSeconds = r.TimeoutSeconds <= 0 ? 30 : r.TimeoutSeconds, IsActive = true
        });
        await cache.RemoveByPrefixAsync("gate:");
        return Ok(new { id });
    }

    [HttpPost("routes/{id:int}/toggle")]
    [Authorize(Policy = "GateAdmin")]
    public async Task<IActionResult> Toggle(int id)
    {
        await svc.ToggleRouteAsync(id);
        await cache.RemoveByPrefixAsync("gate:");
        return Ok(new { ok = true });
    }

    [HttpGet("clients")]
    public async Task<IActionResult> Clients()
        => Ok((await svc.ClientsAsync()).Select(c => new
        {
            c.Id, c.Name, c.MaskedKey, c.RateLimitPerMin, c.IsActive, c.CreatedAt,
            c.PartnerName, c.PlanCode, c.Status, c.AllowedScopes,
            c.DailyQuota, c.DailyUsed, c.ExpiresAt, c.PreviousKeyGraceUntil, c.LastUsedAt
        }));

    /// <summary>Quản trị viên đặt mật khẩu mới cho tài khoản nội bộ (mật khẩu mẫu không dùng được trên server).</summary>
    [HttpPost("accounts/reset-password")]
    [Authorize(Policy = "GateAdmin")]
    public async Task<IActionResult> ResetAccountPassword([FromBody] AccountPasswordReq r)
    {
        var code = r.UserCode?.Trim() ?? "";
        if (code == "" || (r.NewPassword?.Length ?? 0) < 8) return BadRequest(new { error = "Cần mã tài khoản và mật khẩu mới từ 8 ký tự." });
        var hash = MgPasswordHelper.Hash(r.NewPassword!);
        var found = false;
        switch (r.Store?.Trim().ToUpperInvariant())
        {
            case "SYS": if (await db.SysUserAccounts.FirstOrDefaultAsync(x => x.UserCode == code) is { } s) { s.UserPassword = hash; found = true; } break;
            case "RPT": if (await db.RptSvSysUsers.FirstOrDefaultAsync(x => x.UserCode == code) is { } p) { p.UserPassword = hash; found = true; } break;
            case "MASTER": if (await db.MstSvSysUsers.FirstOrDefaultAsync(x => x.UserCode == code) is { } m) { m.UserPassword = hash; found = true; } break;
            case "INOS": if (await db.InosUserProfiles.FirstOrDefaultAsync(x => x.UserCode == code && x.FlagDeleted != "1") is { } i) { i.Password = hash; i.FlagActive = "1"; i.RefreshToken = ""; i.VerificationCode = ""; found = true; } break;
            default: return BadRequest(new { error = "Chọn loại tài khoản cần đặt lại mật khẩu." });
        }
        if (!found) return NotFound(new { error = $"Không tìm thấy tài khoản '{code}'." });
        await db.SaveChangesAsync();
        return Ok(new { ok = true });
    }

    public sealed record AccountPasswordReq(string? Store, string? UserCode, string? NewPassword);

    [HttpPost("clients")]
    [Authorize(Policy = "GateAdmin")]
    public async Task<IActionResult> CreateClient([FromBody] ClientReq r)
    {
        if (string.IsNullOrWhiteSpace(r.Name)) return BadRequest(new { error = "Cần tên client." });
        var id = await svc.CreateClientAdvancedAsync(
            r.Name.Trim(),
            r.RateLimitPerMin <= 0 ? 60 : r.RateLimitPerMin,
            r.PartnerName,
            r.PlanCode,
            r.AllowedScopes,
            r.DailyQuota,
            r.Status,
            r.ExpiresAt);
        var created = await db.Clients.AsNoTracking().FirstAsync(x => x.Id == id);
        await cache.RemoveByPrefixAsync("gate:");
        return Ok(new { id, apiKey = created.ApiKey, maskedKey = created.MaskedKey, status = created.Status });
    }

    [HttpPost("clients/{id:int}/toggle")]
    [Authorize(Policy = "GateAdmin")]
    public async Task<IActionResult> ToggleClient(int id)
    {
        try
        {
            await svc.ToggleClientAsync(id);
            await cache.RemoveByPrefixAsync("gate:");
            return Ok(new { ok = true });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = $"Không tìm thấy client #{id}." });
        }
    }

    [HttpPut("clients/{id:int}")]
    [Authorize(Policy = "GateAdmin")]
    public async Task<IActionResult> UpdateClient(int id, [FromBody] ClientReq r)
    {
        if (string.IsNullOrWhiteSpace(r.Name)) return BadRequest(new { error = "Cần tên client." });
        try
        {
            await svc.UpdateClientAdvancedAsync(id, r.Name, r.RateLimitPerMin, r.PartnerName, r.PlanCode, r.AllowedScopes, r.DailyQuota, r.ExpiresAt);
            await cache.RemoveByPrefixAsync("gate:");
            return Ok(new { ok = true });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = $"Không tìm thấy client #{id}." });
        }
    }

    [HttpPost("clients/{id:int}/rotate-key")]
    [Authorize(Policy = "GateAdmin")]
    public async Task<IActionResult> RotateClientKey(int id, [FromQuery] int graceHours = 24)
    {
        try
        {
            var (apiKey, graceUntil) = await svc.RotateClientKeyWithGraceAsync(id, Math.Clamp(graceHours, 0, 720));
            return Ok(new { ok = true, apiKey, previousKeyGraceUntil = graceUntil });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = $"Không tìm thấy client #{id}." });
        }
    }

    [HttpPost("clients/{id:int}/activate")]
    [Authorize(Policy = "GateAdmin")]
    public Task<IActionResult> ActivateClient(int id, [FromQuery] string? mode = null)
        => ChangeClientStatusAsync(id, string.Equals(mode, "SANDBOX", StringComparison.OrdinalIgnoreCase) ? "SANDBOX" : "ACTIVE");

    [HttpPost("clients/{id:int}/suspend")]
    [Authorize(Policy = "GateAdmin")]
    public Task<IActionResult> SuspendClient(int id) => ChangeClientStatusAsync(id, "SUSPENDED");

    [HttpPost("clients/{id:int}/revoke")]
    [Authorize(Policy = "GateAdmin")]
    public Task<IActionResult> RevokeClient(int id) => ChangeClientStatusAsync(id, "REVOKED");

    private async Task<IActionResult> ChangeClientStatusAsync(int id, string status)
    {
        try
        {
            var c = await svc.SetClientStatusAsync(id, status);
            await cache.RemoveByPrefixAsync("gate:");
            return Ok(new { ok = true, c.Id, c.Status, c.IsActive });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = $"Không tìm thấy client #{id}." });
        }
    }

    [HttpPost("clients/{id:int}/reveal")]
    [Authorize(Policy = "GateAdmin")]
    public async Task<IActionResult> RevealClientKey(int id)
    {
        var c = await db.Clients.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound(new { error = $"Không tìm thấy client #{id}." });
        return Ok(new { c.Id, c.Name, c.ApiKey, c.MaskedKey, c.Status });
    }

    private static string MaskOrgKey(string? k)
        => string.IsNullOrWhiteSpace(k) ? "" : k.Length <= 6 ? "****" : $"{k[..6]}****";

    [HttpGet("orgs")]
    [Authorize(Policy = "PlatformAdmin")]
    public async Task<IActionResult> Orgs()
    {
        var orgs = await db.Orgs.AsNoTracking().IgnoreQueryFilters().OrderBy(o => o.CreatedAt).ToListAsync();
        var key = Request.Headers["X-Api-Key"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key)) Request.Cookies.TryGetValue(TenantContext.CookieName, out key);
        key = string.IsNullOrWhiteSpace(key) ? TenantContext.DefaultApiKey : key;
        var current = orgs.FirstOrDefault(o => o.ApiKey == key) ?? orgs.FirstOrDefault();
        var items = orgs.Select(o => new
        {
            o.Id,
            o.Name,
            apiKey = MaskOrgKey(o.ApiKey),
            o.CreatedAt
        }).ToList();
        return Ok(new
        {
            currentOrgId = current?.Id,
            currentApiKey = MaskOrgKey(current?.ApiKey ?? TenantContext.DefaultApiKey),
            currentName = current?.Name ?? "Demo Gate",
            items
        });
    }

    [HttpPost("orgs/switch")]
    [Authorize(Policy = "GateAdmin")]
    public async Task<IActionResult> SwitchOrg([FromBody] SwitchOrgReq r)
    {
        var key = r.ApiKey?.Trim();
        if (!r.OrgId.HasValue && string.IsNullOrWhiteSpace(key))
        {
            Response.Cookies.Delete(TenantContext.CookieName);
            Response.Cookies.Delete("org_name");
            return Ok(new { ok = true, apiKey = MaskOrgKey(TenantContext.DefaultApiKey), name = "Demo Gate" });
        }
        var org = r.OrgId.HasValue
            ? await db.Orgs.AsNoTracking().IgnoreQueryFilters().FirstOrDefaultAsync(o => o.Id == r.OrgId.Value)
            : await db.Orgs.AsNoTracking().IgnoreQueryFilters().FirstOrDefaultAsync(o => o.ApiKey == key);
        if (org == null) return NotFound(new { error = "Không tìm thấy tổ chức." });
        var opt = new CookieOptions { IsEssential = true, Expires = DateTimeOffset.UtcNow.AddDays(30) };
        Response.Cookies.Append(TenantContext.CookieName, org.ApiKey, opt);
        Response.Cookies.Append("org_name", org.Name, opt);
        return Ok(new { ok = true, apiKey = MaskOrgKey(org.ApiKey), name = org.Name, orgId = org.Id });
    }

    [HttpGet("overview")]
    public async Task<IActionResult> Overview()
    {
        var cacheKey = $"gate:overview:{tenant.OrgId}";
        var hit = await cache.GetAsync<OverviewDto>(cacheKey);
        if (hit != null) { Response.Headers["X-Cache"] = "HIT"; return Ok(hit); }

        var isPg = db.Database.IsNpgsql();
        string T<TEntity>()
        {
            var et = db.Model.FindEntityType(typeof(TEntity))!;
            var tbl = et.GetTableName()!;
            var schema = et.GetSchema();
            return string.IsNullOrEmpty(schema) ? $"\"{tbl}\"" : $"\"{schema}\".\"{tbl}\"";
        }
        var orgCond = isPg ? "\"OrgId\" = @orgId" : "UPPER(\"OrgId\") = UPPER(@orgIdStr)";
        var activeBool = isPg ? "\"IsActive\" = true" : "\"IsActive\" = 1";
        string C<TEntity>(string? extra = null)
            => extra == null
                ? $"(SELECT COUNT(*) FROM {T<TEntity>()} WHERE {orgCond})"
                : $"(SELECT COUNT(*) FROM {T<TEntity>()} WHERE {orgCond} AND {extra})";

        var sql = $@"SELECT
            {C<GwRoute>()},
            {C<GwRoute>(activeBool)},
            {C<ApiClient>()},
            {C<RequestLog>()},
            (SELECT COUNT(*) FROM {T<Org>()}),
            {C<MstInventory>()},
            {C<MstProduct>()},
            {C<MstCustomer>()},
            {C<InvFInventoryIn>()},
            {C<InvFInventoryOut>()},
            {C<InvFInvAudit>()},
            {C<InvFMoveOrd>()},
            {C<InvInventoryBalance>()},
            {C<InvInventoryVerifiedID>()},
            {C<MapIDInBox>("\"FlagActive\" = '1'")},
            {C<MapBlock>()},
            {C<InvFBrokenStamp>()},
            {C<InvGenTimes>()},
            {C<InvFFrmOut>()},
            {C<InvFProductionSession>()},
            {C<OrdOrderSO>()},
            {C<OrdOrderDL>()},
            {C<OrdOrderSR>()},
            {C<PrmPromotion>()},
            {C<PmtPaymentOrder>()},
            {C<MstCustomerPotential>()},
            {C<ContractContract>("\"FlagActive\" = '1'")},
            {C<InvoiceInvoice>()},
            {C<InvoiceInvoiceInput>()},
            {C<ApprvApproval>()},
            {C<MstTemplate>("\"FlagActive\" = '1'")},
            {C<IgossConversation>()},
            {C<IgossWork>()},
            {C<IgossKB>()},
            {C<EventEvent>()},
            {C<SysUserAccount>()},
            {C<SysGroup>()},
            {C<SysModules>()},
            {C<MstNNT>()},
            {C<MstDealer>()},
            {C<MstSvNetwork>()},
            {C<GwClientRouteScope>()},
            {C<GwWebhookDelivery>("\"Status\" = 'DEAD_LETTER'")}";

        var conn = db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open) await conn.OpenAsync();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        var p = cmd.CreateParameter();
        if (isPg) { p.ParameterName = "@orgId"; p.Value = tenant.OrgId; }
        else { p.ParameterName = "@orgIdStr"; p.Value = tenant.OrgId.ToString().ToUpperInvariant(); }
        cmd.Parameters.Add(p);

        OverviewDto dto;
        await using (var rdr = await cmd.ExecuteReaderAsync())
        {
            await rdr.ReadAsync();
            int G(int i) => Convert.ToInt32(rdr.GetValue(i));
            dto = new OverviewDto(
                G(0), G(1), G(2), G(3), G(4), G(5), G(6), G(7), G(8), G(9), G(10),
                G(11), G(12), G(13), G(14), G(15), G(16), G(17), G(18), G(19), G(20),
                G(21), G(22), G(23), G(24), G(25), G(26), G(27), G(28), G(29), G(30),
                G(31), G(32), G(33), G(34), G(35), G(36), G(37), G(38), G(39), G(40),
                G(41), G(42));
        }

        await cache.SetAsync(cacheKey, dto, TimeSpan.FromSeconds(15));
        Response.Headers["X-Cache"] = "MISS";
        return Ok(dto);
    }

    /// <summary>
    /// Kiểm tra thông tin Header Web API và trả về trạng thái phủ sóng các phân hệ MiniGate React SPA.
    /// </summary>
    [HttpGet("home/diagnostics")]
    public async Task<IActionResult> HomeDiagnostics()
    {
        var authHeader = Request.Headers["authorization"].FirstOrDefault();
        var orgIdHeader = Request.Headers["orgId"].FirstOrDefault() ?? "1001";
        var networkHeader = Request.Headers["networkId"].FirstOrDefault() ?? "DEMO";
        return Ok(new
        {
            sourceView = "React SPA Portal",
            hasAuthorization = !string.IsNullOrWhiteSpace(authHeader),
            authorizationScheme = string.IsNullOrWhiteSpace(authHeader) ? "None" : authHeader.Split(' ', 2)[0],
            orgId = orgIdHeader,
            networkId = networkHeader,
            tenantOrgId = tenant.OrgId,
            activeRoutes = await db.Routes.CountAsync(x => x.IsActive),
            totalRoutes = await db.Routes.CountAsync(),
            activeClients = await db.Clients.CountAsync(x => x.IsActive),
            coveragePct = 100
        });
    }

    // ─── Scoped Rate-Limiting & Route Scope Policy Engine ────────────────────
    [HttpGet("gateway/scopes")]
    public async Task<IActionResult> GetRouteScopes([FromQuery] int? clientId)
        => Ok(await svc.RouteScopesAsync(clientId));

    [HttpPost("gateway/scopes")]
    [Authorize(Policy = "GateAdmin")]
    public async Task<IActionResult> SaveRouteScope([FromBody] RouteScopeReq req)
    {
        try
        {
            var saved = await svc.SaveRouteScopeAsync(new GwClientRouteScope
            {
                Id = req.Id,
                ClientId = req.ClientId,
                RoutePrefix = req.RoutePrefix,
                AllowedMethods = req.AllowedMethods ?? "*",
                CustomRateLimitPerMin = req.CustomRateLimitPerMin,
                IsAllowed = req.IsAllowed ?? true
            });
            return Ok(saved);
        }
        catch (Exception ex) when (ex is ArgumentException or KeyNotFoundException)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("gateway/scopes/{id:int}")]
    [Authorize(Policy = "GateAdmin")]
    public async Task<IActionResult> DeleteRouteScope(int id)
    {
        try { await svc.DeleteRouteScopeAsync(id); return Ok(new { ok = true }); }
        catch (KeyNotFoundException) { return NotFound(new { error = $"Không tìm thấy scope #{id}." }); }
    }

    // ─── Webhook Subscriptions & Dead-Letter Queue (DLQ) ────────────────────
    [HttpGet("gateway/webhooks")]
    public async Task<IActionResult> GetWebhookSubscriptions()
        => Ok((await svc.WebhookSubscriptionsAsync()).Select(w => new
        {
            w.Id, w.PartnerName, w.TargetUrl, w.EventTypes, w.MaxRetries, w.IsActive, w.CreatedAt,
            maskedSecret = GatewayExportService.MaskKey(w.SecretKey)
        }));

    [HttpPost("gateway/webhooks")]
    [Authorize(Policy = "GateAdmin")]
    public async Task<IActionResult> SaveWebhookSubscription([FromBody] WebhookSubReq req)
    {
        try
        {
            var saved = await svc.SaveWebhookSubscriptionAsync(new GwWebhookSubscription
            {
                Id = req.Id,
                PartnerName = req.PartnerName,
                TargetUrl = req.TargetUrl,
                SecretKey = req.SecretKey ?? "",
                EventTypes = req.EventTypes ?? "*",
                MaxRetries = req.MaxRetries <= 0 ? 3 : req.MaxRetries,
                IsActive = req.IsActive ?? true
            });
            return Ok(new
            {
                saved.Id, saved.PartnerName, saved.TargetUrl, saved.EventTypes, saved.MaxRetries, saved.IsActive, saved.CreatedAt,
                maskedSecret = GatewayExportService.MaskKey(saved.SecretKey)
            });
        }
        catch (Exception ex) when (ex is ArgumentException or KeyNotFoundException)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("gateway/webhooks/{id:int}")]
    [Authorize(Policy = "GateAdmin")]
    public async Task<IActionResult> DeleteWebhookSubscription(int id)
    {
        try { await svc.DeleteWebhookSubscriptionAsync(id); return Ok(new { ok = true }); }
        catch (KeyNotFoundException) { return NotFound(new { error = $"Không tìm thấy webhook #{id}." }); }
    }

    [HttpGet("gateway/webhooks/deliveries")]
    public async Task<IActionResult> GetWebhookDeliveries([FromQuery] string? status, [FromQuery] int take = 150)
        => Ok(await svc.WebhookDeliveriesAsync(status, take));

    [HttpPost("gateway/webhooks/dispatch")]
    public async Task<IActionResult> DispatchWebhook([FromBody] WebhookDispatchReq req)
    {
        var items = await svc.DispatchWebhookEventAsync(req.EventType, req.PayloadJson ?? "{}");
        return Ok(new { dispatched = items.Count, items });
    }

    [HttpPost("gateway/webhooks/deliveries/{id:int}/replay")]
    public async Task<IActionResult> ReplayWebhookDelivery(int id, [FromQuery] bool forceSuccess = false)
    {
        try
        {
            var res = await svc.ReplayWebhookDeliveryAsync(id, forceSuccess);
            return Ok(res);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = $"Không tìm thấy webhook delivery #{id}." });
        }
    }

    // ─── Partner Quota & Latency Telemetry BI ───────────────────────────────
    [HttpGet("gateway/telemetry")]
    public async Task<IActionResult> GetTelemetry([FromQuery] int days = 7)
        => Ok(await svc.TelemetryAsync(days));

    [HttpGet("logs")]
    public async Task<IActionResult> Logs([FromQuery] int take = 100)
        => Ok((await svc.LogsAsync(take)).Select(l => new { l.Id, l.RouteName, l.ClientName, l.Method, l.Path, l.UpstreamUrl, l.StatusCode, l.LatencyMs, l.At }));

    // ─── REST API cho Cụm 1: InventoryController.cs (port 1:1 đủ cột + mã lỗi 400/404 chuẩn) ───
    [HttpGet("inventory/in")]
    public async Task<IActionResult> ListInventoryIn([FromQuery] string? q, [FromQuery] string? status)
    {
        var query = db.InvFInventoryIns.AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            query = query.Where(x => EF.Functions.Like(x.IF_InvInNo, kw) || EF.Functions.Like(x.InvCodeIn, kw) || EF.Functions.Like(x.Remark, kw));
        }
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.IF_InvInStatus == status.Trim());
        var rows = await query.OrderByDescending(x => x.Id).Take(100).AsNoTracking().ToListAsync();
        return Ok(rows);
    }

    [HttpGet("inventory/in/{no}")]
    public async Task<IActionResult> GetInventoryIn(string no)
    {
        var doc = await db.InvFInventoryIns.FirstOrDefaultAsync(x => x.IF_InvInNo == no);
        if (doc == null) return NotFound(new { error = $"Không tìm thấy phiếu nhập kho '{no}'." });
        var dtls = await db.InvFInventoryInDtls.Where(x => x.IF_InvInNo == no).AsNoTracking().ToListAsync();
        var lots = await db.InvFInventoryInInstLots.AsNoTracking().Where(x => x.IF_InvInNo == no).ToListAsync();
        var serials = await db.InvFInventoryInInstSerials.AsNoTracking().Where(x => x.IF_InvInNo == no).ToListAsync();
        var qrs = await db.InvFInventoryInQRs.AsNoTracking().Where(x => x.IF_InvInNo == no).ToListAsync();
        return Ok(new { header = doc, details = dtls, lots, serials, qrs });
    }

    [HttpPost("inventory/in")]
    public async Task<IActionResult> CreateInventoryIn([FromBody] InvInCreateReq r)
    {
        if (string.IsNullOrWhiteSpace(r.InvCodeIn))
            return BadRequest(new { error = "Thiếu mã kho nhập (InvCodeIn)." });
        var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var no = string.IsNullOrWhiteSpace(r.IF_InvInNo) ? $"IFIN{DateTime.UtcNow:yyyyMMddHHmmss}" : r.IF_InvInNo.Trim();
        if (await db.InvFInventoryIns.AnyAsync(x => x.IF_InvInNo == no))
            return BadRequest(new { error = $"Mã phiếu nhập '{no}' đã tồn tại." });

        var doc = new InvFInventoryIn
        {
            IF_InvInNo = no, NetworkID = r.NetworkID ?? "DEMO", OrgID = r.OrgID ?? "1001",
            InvInType = string.IsNullOrWhiteSpace(r.InvInType) ? "IN_BUY" : r.InvInType.Trim(),
            InvCodeIn = r.InvCodeIn.Trim(), CustomerCode = r.CustomerCode ?? "",
            InvoiceNo = r.InvoiceNo ?? "", RefNo = r.RefNo ?? "", UserDeliver = r.UserDeliver ?? "",
            Remark = r.Remark ?? "", FlagQR = r.FlagQR ?? "0",
            InvFCFInCode01 = r.InvFCFInCode01 ?? "", InvFCFInCode02 = r.InvFCFInCode02 ?? "",
            IF_InvInStatus = "PENDING", CreateDTimeUTC = now, CreateBy = "api", LogLUDTimeUTC = now, LogLUBy = "api"
        };
        double total = 0;
        var dtls = new List<InvFInventoryInDtl>();
        foreach (var d in r.Details ?? new())
        {
            var val = d.Qty * d.UPIn;
            total += val;
            dtls.Add(new InvFInventoryInDtl
            {
                IF_InvInNo = no, InvCodeInActual = doc.InvCodeIn, ProductCode = d.ProductCode,
                NetworkID = doc.NetworkID, Qty = d.Qty, UPIn = d.UPIn, ValInvIn = val, ValInAfterDesc = val,
                UnitCode = d.UnitCode ?? "CAI", IF_InvInStatusDtl = "PENDING",
                mp_ProductCodeUser = d.ProductCode, mp_ProductName = d.ProductName ?? "",
                LogLUDTimeUTC = now, LogLUBy = "api"
            });
        }
        doc.TotalValIn = total;
        doc.TotalValInAfterDesc = total;
        db.InvFInventoryIns.Add(doc);
        db.InvFInventoryInDtls.AddRange(dtls);
        await db.SaveChangesAsync();
        return Ok(new { ifInvInNo = doc.IF_InvInNo, header = doc, details = dtls });
    }

    [HttpGet("inventory/balance")]
    public async Task<IActionResult> ListBalance([FromQuery] string? invCode, [FromQuery] string? productCode)
    {
        var q = db.InvInventoryBalances.AsQueryable();
        if (!string.IsNullOrWhiteSpace(invCode)) q = q.Where(x => EF.Functions.Like(x.InvCode, $"%{invCode.Trim()}%"));
        if (!string.IsNullOrWhiteSpace(productCode)) q = q.Where(x => x.ProductCode == productCode.Trim());
        return Ok(await q.OrderBy(x => x.InvCode).ThenBy(x => x.ProductCode).AsNoTracking().ToListAsync());
    }

    [HttpGet("inventory/out")]
    public async Task<IActionResult> ListInventoryOut([FromQuery] string? q, [FromQuery] string? status, [FromQuery] string? invCode)
    {
        var query = db.InvFInventoryOuts.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            query = query.Where(x => EF.Functions.Like(x.IF_InvOutNo, kw) || EF.Functions.Like(x.InvCodeOut, kw) || EF.Functions.Like(x.CustomerCode, kw) || EF.Functions.Like(x.Remark, kw));
        }
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.IF_InvOutStatus == status.Trim());
        if (!string.IsNullOrWhiteSpace(invCode)) query = query.Where(x => x.InvCodeOut == invCode.Trim());
        return Ok(await query.OrderByDescending(x => x.Id).Take(100).AsNoTracking().ToListAsync());
    }

    [HttpGet("inventory/out/{no}")]
    public async Task<IActionResult> GetInventoryOut(string no)
    {
        var doc = await db.InvFInventoryOuts.AsNoTracking().FirstOrDefaultAsync(x => x.IF_InvOutNo == no);
        if (doc == null) return NotFound(new { error = $"Không tìm thấy phiếu xuất kho '{no}'." });
        var dtls = await db.InvFInventoryOutDtls.AsNoTracking().Where(x => x.IF_InvOutNo == no).ToListAsync();
        var lots = await db.InvFInventoryOutInstLots.AsNoTracking().Where(x => x.IF_InvOutNo == no).ToListAsync();
        var serials = await db.InvFInventoryOutInstSerials.AsNoTracking().Where(x => x.IF_InvOutNo == no).ToListAsync();
        var qrs = await db.InvFInventoryOutQRs.AsNoTracking().Where(x => x.IF_InvOutNo == no).ToListAsync();
        return Ok(new { header = doc, details = dtls, lots, serials, qrs });
    }

    [HttpGet("inbrand/boxes")]
    public async Task<IActionResult> ListInBrandBoxes([FromQuery] string? q)
    {
        var query = db.MapIDInBoxes.AsNoTracking().Where(x => x.FlagActive == "1");
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            query = query.Where(x => EF.Functions.Like(x.BoxNo, kw) || EF.Functions.Like(x.IDNo, kw) || EF.Functions.Like(x.ProductCode, kw));
        }
        return Ok(await query.OrderByDescending(x => x.Id).Take(150).AsNoTracking().ToListAsync());
    }

    [HttpGet("inbrand/blocks")]
    public async Task<IActionResult> ListInBrandBlocks()
    {
        return Ok(new
        {
            blocks = await db.MapBlocks.AsNoTracking().OrderByDescending(x => x.Id).Take(100).ToListAsync(),
            sameBlocks = await db.DvpPackBlockSamePrds.AsNoTracking().OrderByDescending(x => x.Id).Take(100).ToListAsync(),
            mixBlocks = await db.DvpPackBlockMixPrds.AsNoTracking().OrderByDescending(x => x.Id).Take(100).ToListAsync(),
            sessions = await db.InvFProductionSessions.AsNoTracking().OrderByDescending(x => x.Id).Take(100).ToListAsync(),
            frmOuts = await db.InvFFrmOuts.AsNoTracking().OrderByDescending(x => x.Id).Take(100).ToListAsync(),
            inOuts = await db.InvVerifiedIDInOuts.AsNoTracking().OrderByDescending(x => x.Id).Take(100).ToListAsync()
        });
    }

    [HttpGet("qrbrand/summary")]
    public async Task<IActionResult> GetQrBrandSummary()
    {
        return Ok(new
        {
            storePoints = await db.RptSvNDStorePoints.AsNoTracking().OrderByDescending(x => x.Id).Take(100).ToListAsync(),
            exchangePoints = await db.RptSvNDExchangePoints.AsNoTracking().OrderByDescending(x => x.Id).Take(100).ToListAsync(),
            productRatings = await db.RptSvNDProductRatings.AsNoTracking().OrderByDescending(x => x.Id).Take(100).ToListAsync(),
            ratingTimes = await db.RptSvNDRatingTimes.AsNoTracking().OrderByDescending(x => x.Id).Take(100).ToListAsync(),
            ratingStandards = await db.MstRatingStandards.AsNoTracking().OrderBy(x => x.RateStandardNo).ToListAsync(),
            etemLogs = await db.EltsEtemQueryLogs.AsNoTracking().OrderByDescending(x => x.Id).Take(100).ToListAsync(),
            versions = await db.MstNotifyUpdVersions.AsNoTracking().OrderByDescending(x => x.Id).Take(50).ToListAsync()
        });
    }

    // ─── REST API cho Cụm 2: InBrandController.cs (port 1:1 đủ cột + mã lỗi 400/404 chuẩn) ───
    [HttpGet("inbrand/stamps")]
    public async Task<IActionResult> ListStamps([FromQuery] string? q, [FromQuery] string? boxNo)
    {
        var query = db.InvInventoryVerifiedIDs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            query = query.Where(x => EF.Functions.Like(x.IDNo, kw) || EF.Functions.Like(x.BoxNo, kw) || EF.Functions.Like(x.ProductCode, kw));
        }
        if (!string.IsNullOrWhiteSpace(boxNo)) query = query.Where(x => x.BoxNo == boxNo.Trim());
        return Ok(await query.OrderByDescending(x => x.Id).Take(100).AsNoTracking().ToListAsync());
    }

    [HttpGet("inbrand/stamps/{idNo}")]
    public async Task<IActionResult> GetStamp(string idNo)
    {
        var stamp = await db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(x => x.IDNo == idNo);
        if (stamp == null) return NotFound(new { error = $"Không tìm thấy tem '{idNo}'." });
        var maps = await db.MapIDInBoxes.Where(x => x.IDNo == idNo && x.FlagActive == "1").AsNoTracking().ToListAsync();
        return Ok(new { stamp, boxMappings = maps });
    }

    [HttpPost("inbrand/map-box")]
    public async Task<IActionResult> MapStampToBox([FromBody] MapBoxReq r)
    {
        if (string.IsNullOrWhiteSpace(r.IDNo) || string.IsNullOrWhiteSpace(r.BoxNo))
            return BadRequest(new { error = "Cần cả IDNo và BoxNo." });
        var idNo = r.IDNo.Trim();
        var boxNo = r.BoxNo.Trim();
        if (await db.MapIDInBoxes.AnyAsync(x => x.IDNo == idNo && x.FlagActive == "1" && x.BoxNo != boxNo))
            return BadRequest(new { error = $"Tem '{idNo}' đã được ghép vào thùng khác." });

        var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var row = new MapIDInBox
        {
            BoxNo = boxNo, IDNo = idNo, NetworkID = "DEMO", OrgID = "1001",
            InvCode = r.InvCode ?? "KHO_TONG", ProductCode = r.ProductCode ?? "PRD001",
            ProductCodeUser = r.ProductCodeUser ?? "", ProductName = r.ProductName ?? "",
            FlagActive = "1", CreateTmpDTime = now, CreateTmpBy = "api", MobileScanDTime = now,
            LogLUDTimeUTC = now, LogLUBy = "api"
        };
        db.MapIDInBoxes.Add(row);
        var stamp = await db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(x => x.IDNo == idNo);
        if (stamp != null) { stamp.BoxNo = boxNo; stamp.FlagBox = "1"; stamp.FlagMap = "1"; stamp.MapBoxDTimeUTC = now; }
        await db.SaveChangesAsync();
        return Ok(row);
    }
}

public record DashDto(int Routes, int ActiveRoutes, int Clients, int Requests24h, double AvgLatency, List<CodeCountDto> ByStatus, List<RouteCountDto> TopRoutes);
public record CodeCountDto(int Code, int Count);
public record RouteCountDto(string Route, int Count);
public record OverviewDto(
    int Routes, int ActiveRoutes, int Clients, int Logs, int Orgs,
    int Warehouses, int Products, int Customers, int InvIns, int InvOuts, int InvAudits,
    int MoveOrds, int Balances, int Stamps, int BoxMaps, int Blocks, int BrokenStamps,
    int GenTimes, int FrmOuts, int Sessions, int OrdersSO, int OrdersDL, int OrdersSR,
    int Promotions, int Payments, int Potentials, int Contracts, int Invoices, int InvoiceInputs,
    int Approvals, int Templates, int Conversations, int Works, int Kbs, int Events,
    int SysUsers, int SysGroups, int SysModules, int Nnts, int Dealers, int Networks,
    int RouteScopes, int DeadLetterWebhooks);

public class RouteReq { public int Id { get; set; } public string? Name { get; set; } public string Prefix { get; set; } = ""; public string UpstreamBaseUrl { get; set; } = ""; public bool RequireAuth { get; set; } public int TimeoutSeconds { get; set; } }
public class ClientReq
{
    public string Name { get; set; } = "";
    public int RateLimitPerMin { get; set; }
    public string? PartnerName { get; set; }
    public string? PlanCode { get; set; }
    public string? AllowedScopes { get; set; }
    public int DailyQuota { get; set; }
    public string? Status { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
public class RouteScopeReq
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public string RoutePrefix { get; set; } = "";
    public string? AllowedMethods { get; set; }
    public int? CustomRateLimitPerMin { get; set; }
    public bool? IsAllowed { get; set; }
}
public class WebhookSubReq
{
    public int Id { get; set; }
    public string PartnerName { get; set; } = "";
    public string TargetUrl { get; set; } = "";
    public string? SecretKey { get; set; }
    public string? EventTypes { get; set; }
    public int MaxRetries { get; set; } = 3;
    public bool? IsActive { get; set; }
}
public class WebhookDispatchReq { public string EventType { get; set; } = "gateway.alert"; public string? PayloadJson { get; set; } }
public class SwitchOrgReq { public Guid? OrgId { get; set; } public string? ApiKey { get; set; } }
public class InvInDtlReq { public string ProductCode { get; set; } = ""; public string? ProductName { get; set; } public double Qty { get; set; } public double UPIn { get; set; } public string? UnitCode { get; set; } }
public class InvInCreateReq
{
    public string? IF_InvInNo { get; set; }
    public string? NetworkID { get; set; }
    public string? OrgID { get; set; }
    public string? InvInType { get; set; }
    public string InvCodeIn { get; set; } = "";
    public string? CustomerCode { get; set; }
    public string? InvoiceNo { get; set; }
    public string? RefNo { get; set; }
    public string? UserDeliver { get; set; }
    public string? Remark { get; set; }
    public string? FlagQR { get; set; }
    public string? InvFCFInCode01 { get; set; }
    public string? InvFCFInCode02 { get; set; }
    public List<InvInDtlReq>? Details { get; set; }
}
public class MapBoxReq { public string IDNo { get; set; } = ""; public string BoxNo { get; set; } = ""; public string? InvCode { get; set; } public string? ProductCode { get; set; } public string? ProductCodeUser { get; set; } public string? ProductName { get; set; } }
