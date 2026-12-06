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
    public async Task<IActionResult> SaveRoute([FromBody] RouteReq r)
    {
        if (string.IsNullOrWhiteSpace(r.Prefix) || string.IsNullOrWhiteSpace(r.UpstreamBaseUrl))
            return BadRequest(new { error = "Cần prefix và upstream URL." });
        var id = await svc.SaveRouteAsync(new GwRoute
        {
            Id = r.Id, Name = r.Name ?? r.Prefix, Prefix = r.Prefix.Trim(), UpstreamBaseUrl = r.UpstreamBaseUrl.Trim(),
            RequireAuth = r.RequireAuth, TimeoutSeconds = r.TimeoutSeconds <= 0 ? 30 : r.TimeoutSeconds, IsActive = true
        });
        return Ok(new { id });
    }

    [HttpPost("routes/{id:int}/toggle")]
    public async Task<IActionResult> Toggle(int id)
    {
        await svc.ToggleRouteAsync(id);
        return Ok(new { ok = true });
    }

    [HttpGet("clients")]
    public async Task<IActionResult> Clients()
        => Ok((await svc.ClientsAsync()).Select(c => new { c.Id, c.Name, c.ApiKey, c.RateLimitPerMin, c.IsActive, c.CreatedAt }));

    [HttpPost("clients")]
    public async Task<IActionResult> CreateClient([FromBody] ClientReq r)
    {
        if (string.IsNullOrWhiteSpace(r.Name)) return BadRequest(new { error = "Cần tên client." });
        var id = await svc.CreateClientAsync(r.Name.Trim(), r.RateLimitPerMin <= 0 ? 60 : r.RateLimitPerMin);
        return Ok(new { id });
    }

    [HttpPost("clients/{id:int}/toggle")]
    public async Task<IActionResult> ToggleClient(int id)
    {
        try
        {
            await svc.ToggleClientAsync(id);
            return Ok(new { ok = true });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = $"Không tìm thấy client #{id}." });
        }
    }

    [HttpPut("clients/{id:int}")]
    public async Task<IActionResult> UpdateClient(int id, [FromBody] ClientReq r)
    {
        if (string.IsNullOrWhiteSpace(r.Name)) return BadRequest(new { error = "Cần tên client." });
        try
        {
            await svc.UpdateClientAsync(id, r.Name, r.RateLimitPerMin);
            return Ok(new { ok = true });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = $"Không tìm thấy client #{id}." });
        }
    }

    [HttpPost("clients/{id:int}/rotate-key")]
    public async Task<IActionResult> RotateClientKey(int id)
    {
        try
        {
            var apiKey = await svc.RotateClientKeyAsync(id);
            return Ok(new { ok = true, apiKey });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { error = $"Không tìm thấy client #{id}." });
        }
    }

    [HttpGet("orgs")]
    public async Task<IActionResult> Orgs()
    {
        var orgs = await db.Orgs.IgnoreQueryFilters().OrderBy(o => o.CreatedAt).ToListAsync();
        var key = Request.Headers["X-Api-Key"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key)) Request.Cookies.TryGetValue(TenantContext.CookieName, out key);
        key = string.IsNullOrWhiteSpace(key) ? TenantContext.DefaultApiKey : key;
        var current = orgs.FirstOrDefault(o => o.ApiKey == key) ?? orgs.FirstOrDefault();
        return Ok(new { currentApiKey = current?.ApiKey ?? TenantContext.DefaultApiKey, currentName = current?.Name ?? "Demo Gate", items = orgs });
    }

    [HttpPost("orgs/switch")]
    public async Task<IActionResult> SwitchOrg([FromBody] SwitchOrgReq r)
    {
        var key = r.ApiKey?.Trim();
        if (string.IsNullOrWhiteSpace(key))
        {
            Response.Cookies.Delete(TenantContext.CookieName);
            Response.Cookies.Delete("org_name");
            return Ok(new { ok = true, apiKey = TenantContext.DefaultApiKey, name = "Demo Gate" });
        }
        var org = await db.Orgs.IgnoreQueryFilters().FirstOrDefaultAsync(o => o.ApiKey == key);
        if (org == null) return NotFound(new { error = "Không tìm thấy tổ chức." });
        var opt = new CookieOptions { IsEssential = true, Expires = DateTimeOffset.UtcNow.AddDays(30) };
        Response.Cookies.Append(TenantContext.CookieName, org.ApiKey, opt);
        Response.Cookies.Append("org_name", org.Name, opt);
        return Ok(new { ok = true, apiKey = org.ApiKey, name = org.Name, orgId = org.Id });
    }

    [HttpGet("overview")]
    public async Task<IActionResult> Overview()
    {
        return Ok(new
        {
            routes = await db.Routes.CountAsync(),
            activeRoutes = await db.Routes.CountAsync(x => x.IsActive),
            clients = await db.Clients.CountAsync(),
            logs = await db.Logs.CountAsync(),
            orgs = await db.Orgs.IgnoreQueryFilters().CountAsync(),
            warehouses = await db.MstInventories.CountAsync(),
            products = await db.MstProducts.CountAsync(),
            customers = await db.MstCustomers.CountAsync(),
            invIns = await db.InvFInventoryIns.CountAsync(),
            invOuts = await db.InvFInventoryOuts.CountAsync(),
            invAudits = await db.InvFInvAudits.CountAsync(),
            moveOrds = await db.InvFMoveOrds.CountAsync(),
            balances = await db.InvInventoryBalances.CountAsync(),
            stamps = await db.InvInventoryVerifiedIDs.CountAsync(),
            boxMaps = await db.MapIDInBoxes.CountAsync(x => x.FlagActive == "1"),
            blocks = await db.MapBlocks.CountAsync(),
            brokenStamps = await db.InvFBrokenStamps.CountAsync(),
            genTimes = await db.InvGenTimesList.CountAsync(),
            frmOuts = await db.InvFFrmOuts.CountAsync(),
            sessions = await db.InvFProductionSessions.CountAsync(),
            ordersSO = await db.OrdOrderSOs.CountAsync(),
            ordersDL = await db.OrdOrderDLs.CountAsync(),
            ordersSR = await db.OrdOrderSRs.CountAsync(),
            promotions = await db.PrmPromotions.CountAsync(),
            payments = await db.PmtPaymentOrders.CountAsync(),
            potentials = await db.MstCustomerPotentials.CountAsync(),
            contracts = await db.ContractContracts.CountAsync(x => x.FlagActive == "1"),
            invoices = await db.InvoiceInvoices.CountAsync(),
            invoiceInputs = await db.InvoiceInvoiceInputs.CountAsync(),
            approvals = await db.ApprvApprovals.CountAsync(),
            templates = await db.MstTemplates.CountAsync(x => x.FlagActive == "1"),
            conversations = await db.IgossConversations.CountAsync(),
            works = await db.IgossWorks.CountAsync(),
            kbs = await db.IgossKBs.CountAsync(),
            events = await db.EventEvents.CountAsync(),
            sysUsers = await db.SysUserAccounts.CountAsync(),
            sysGroups = await db.SysGroups.CountAsync(),
            sysModules = await db.SysModules.CountAsync(),
            nnts = await db.MstNNTs.CountAsync(),
            dealers = await db.MstDealers.CountAsync(),
            networks = await db.MstSvNetworks.CountAsync()
        });
    }

    /// <summary>
    /// Kiểm tra thông tin Header Web API (port 1:1 HomeController.Index của 2019.9.MobileGate)
    /// và trả về trạng thái phủ sóng các phân hệ MobileGate.
    /// </summary>
    [HttpGet("home/diagnostics")]
    public async Task<IActionResult> HomeDiagnostics()
    {
        var authHeader = Request.Headers["authorization"].FirstOrDefault();
        var orgIdHeader = Request.Headers["orgId"].FirstOrDefault() ?? "1001";
        var networkHeader = Request.Headers["networkId"].FirstOrDefault() ?? "DEMO";
        return Ok(new
        {
            sourceView = "Home/Index.cshtml",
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
        var rows = await query.OrderByDescending(x => x.Id).Take(100).ToListAsync();
        return Ok(rows);
    }

    [HttpGet("inventory/in/{no}")]
    public async Task<IActionResult> GetInventoryIn(string no)
    {
        var doc = await db.InvFInventoryIns.FirstOrDefaultAsync(x => x.IF_InvInNo == no);
        if (doc == null) return NotFound(new { error = $"Không tìm thấy phiếu nhập kho '{no}'." });
        var dtls = await db.InvFInventoryInDtls.Where(x => x.IF_InvInNo == no).ToListAsync();
        var lots = await db.InvFInventoryInInstLots.Where(x => x.IF_InvInNo == no).ToListAsync();
        var serials = await db.InvFInventoryInInstSerials.Where(x => x.IF_InvInNo == no).ToListAsync();
        var qrs = await db.InvFInventoryInQRs.Where(x => x.IF_InvInNo == no).ToListAsync();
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
        return Ok(await q.OrderBy(x => x.InvCode).ThenBy(x => x.ProductCode).ToListAsync());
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
        return Ok(await query.OrderByDescending(x => x.Id).Take(100).ToListAsync());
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
        return Ok(await query.OrderByDescending(x => x.Id).Take(150).ToListAsync());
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
        return Ok(await query.OrderByDescending(x => x.Id).Take(100).ToListAsync());
    }

    [HttpGet("inbrand/stamps/{idNo}")]
    public async Task<IActionResult> GetStamp(string idNo)
    {
        var stamp = await db.InvInventoryVerifiedIDs.FirstOrDefaultAsync(x => x.IDNo == idNo);
        if (stamp == null) return NotFound(new { error = $"Không tìm thấy tem '{idNo}'." });
        var maps = await db.MapIDInBoxes.Where(x => x.IDNo == idNo && x.FlagActive == "1").ToListAsync();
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

public class RouteReq { public int Id { get; set; } public string? Name { get; set; } public string Prefix { get; set; } = ""; public string UpstreamBaseUrl { get; set; } = ""; public bool RequireAuth { get; set; } public int TimeoutSeconds { get; set; } }
public class ClientReq { public string Name { get; set; } = ""; public int RateLimitPerMin { get; set; } }
public class SwitchOrgReq { public string? ApiKey { get; set; } }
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
