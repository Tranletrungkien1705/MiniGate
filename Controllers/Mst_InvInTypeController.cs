using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 Mst_InvInTypeController.cs (1 POST action) — Danh mục Loại nhập kho (Mst_InvInType).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/Mst_InvInTypeController.cs &amp; InBrand.cs
/// </summary>
public class Mst_InvInTypeController : MgApiControllerBase
{
    private const string CtrlName = "Mst_InvInType";

    public Mst_InvInTypeController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet("/Mst_InvInType")]
    [HttpGet("/MstInvInType")]
    public async Task<IActionResult> Index(string? q, string? flagActive, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.MstInvInTypes.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.InvInType, kw) || EF.Functions.Like(x.InvInTypeName, kw));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
            qry = qry.Where(x => x.FlagActive == flagActive.Trim());

        var total = await qry.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        ViewBag.Q = q ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = total;
        ViewBag.Items = await qry.OrderBy(x => x.InvInType).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View();
    }

    [HttpPost("/Mst_InvInType/WA_Mst_InvInType_Get")]
    [HttpPost("/MstInvInType/WA_Mst_InvInType_Get")]
    public async Task<IActionResult> WA_Mst_InvInType_Get(MgRQ_Mst_InvInType? objRQ_Mst_InvInType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_InvInType);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstInvInTypes.AsNoTracking().AsQueryable();

            var flag = string.IsNullOrWhiteSpace(rq.Mst_InvInType?.FlagActive) ? "1" : rq.Mst_InvInType.FlagActive.Trim();
            if (!string.Equals(flag, "ALL", StringComparison.OrdinalIgnoreCase))
                q = q.Where(x => x.FlagActive == flag);

            var invType = rq.Mst_InvInType?.InvInType?.Trim();
            if (!string.IsNullOrWhiteSpace(invType)) q = q.Where(x => x.InvInType == invType);

            var netFilter = rq.Mst_InvInType?.NetworkID?.Trim();
            if (!string.IsNullOrWhiteSpace(netFilter)) q = q.Where(x => x.NetworkID == netFilter);

            var orgFilter = rq.Mst_InvInType?.OrgID?.Trim();
            if (!string.IsNullOrWhiteSpace(orgFilter)) q = q.Where(x => x.OrgID == orgFilter);

            var kwRaw = !string.IsNullOrWhiteSpace(rq.keyword) ? rq.keyword.Trim() : rq.Mst_InvInType?.InvInTypeName?.Trim();
            if (!string.IsNullOrWhiteSpace(kwRaw))
            {
                var kw = $"%{kwRaw}%";
                q = q.Where(x => EF.Functions.Like(x.InvInType, kw) || EF.Functions.Like(x.InvInTypeName, kw));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.InvInType).Skip(start).Take(count).ToListAsync();

            var rt = new MgRT_Mst_InvInType
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_InvInType = list
            };
            return PascalJson(BuildOkEntry(rt));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_InvInType_Get), tid)); }
    }
}
