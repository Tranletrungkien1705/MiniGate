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
