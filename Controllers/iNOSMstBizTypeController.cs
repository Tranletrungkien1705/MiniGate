using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 iNOSMstBizTypeController.cs (2 POST actions: Core + RptSv) — Danh mục Loại hình doanh nghiệp iNOS (iNOS_Mst_BizType).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/iNOSMstBizTypeController.cs &amp; Master.cs
/// </summary>
public class iNOSMstBizTypeController : MgApiControllerBase
{
    private const string CtrlName = "iNOSMstBizType";

    public iNOSMstBizTypeController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.InosMstBizTypes.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.BizType, kw)
                              || EF.Functions.Like(x.BizTypeName, kw)
                              || EF.Functions.Like(x.NetworkID, kw));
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
        ViewBag.Items = await qry.OrderBy(x => x.BizType).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View();
    }

    [HttpPost]
    public Task<IActionResult> WA_iNOS_Mst_BizType_Get(MgRQ_iNOS_Mst_BizType? objRQ_iNOS_Mst_BizType)
        => GetBizTypesAsync(objRQ_iNOS_Mst_BizType, nameof(WA_iNOS_Mst_BizType_Get));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_iNOS_Mst_BizType_Get(MgRQ_iNOS_Mst_BizType? objRQ_iNOS_Mst_BizType)
        => GetBizTypesAsync(objRQ_iNOS_Mst_BizType, nameof(WA_RptSv_iNOS_Mst_BizType_Get));

    private async Task<IActionResult> GetBizTypesAsync(MgRQ_iNOS_Mst_BizType? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InosMstBizTypes.AsNoTracking().AsQueryable();

            var code = rq.iNOS_Mst_BizType?.BizType?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.BizType == code);

            var net = rq.iNOS_Mst_BizType?.NetworkID?.Trim();
            if (!string.IsNullOrWhiteSpace(net)) q = q.Where(x => x.NetworkID == net);

            var flag = rq.iNOS_Mst_BizType?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag) && (string.IsNullOrWhiteSpace(code) || flag != "1"))
                q = q.Where(x => x.FlagActive == flag);

            var kwRaw = !string.IsNullOrWhiteSpace(rq.keyword) ? rq.keyword.Trim() : rq.iNOS_Mst_BizType?.BizTypeName?.Trim();
            if (!string.IsNullOrWhiteSpace(kwRaw))
            {
                var kw = $"%{kwRaw}%";
                q = q.Where(x => EF.Functions.Like(x.BizType, kw) || EF.Functions.Like(x.BizTypeName, kw));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.BizType).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_iNOS_Mst_BizType
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_iNOS_Mst_BizType = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_iNOS_Mst_BizType(), CtrlName, actionName, tid); }
    }
}
