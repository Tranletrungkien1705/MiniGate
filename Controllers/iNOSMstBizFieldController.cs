using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 iNOSMstBizFieldController.cs (2 POST actions: Core + RptSv) — Danh mục Lĩnh vực kinh doanh iNOS (iNOS_Mst_BizField).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/iNOSMstBizFieldController.cs &amp; Master.cs
/// </summary>
public class iNOSMstBizFieldController : MgApiControllerBase
{
    private const string CtrlName = "iNOSMstBizField";

    public iNOSMstBizFieldController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.InosMstBizFields.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.BizFieldCode, kw)
                              || EF.Functions.Like(x.BizFieldName, kw)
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
        ViewBag.Items = await qry.OrderBy(x => x.BizFieldCode).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View();
    }

    [HttpPost]
    public Task<IActionResult> WA_iNOS_Mst_BizField_Get(MgRQ_iNOS_Mst_BizField? objRQ_iNOS_Mst_BizField)
        => GetBizFieldsAsync(objRQ_iNOS_Mst_BizField, nameof(WA_iNOS_Mst_BizField_Get));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_iNOS_Mst_BizField_Get(MgRQ_iNOS_Mst_BizField? objRQ_iNOS_Mst_BizField)
        => GetBizFieldsAsync(objRQ_iNOS_Mst_BizField, nameof(WA_RptSv_iNOS_Mst_BizField_Get));

    private async Task<IActionResult> GetBizFieldsAsync(MgRQ_iNOS_Mst_BizField? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InosMstBizFields.AsNoTracking().AsQueryable();

            var code = rq.iNOS_Mst_BizField?.BizFieldCode?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.BizFieldCode == code);

            var net = rq.iNOS_Mst_BizField?.NetworkID?.Trim();
            if (!string.IsNullOrWhiteSpace(net)) q = q.Where(x => x.NetworkID == net);

            var flag = rq.iNOS_Mst_BizField?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag) && (string.IsNullOrWhiteSpace(code) || flag != "1"))
                q = q.Where(x => x.FlagActive == flag);

            var kwRaw = !string.IsNullOrWhiteSpace(rq.keyword) ? rq.keyword.Trim() : rq.iNOS_Mst_BizField?.BizFieldName?.Trim();
            if (!string.IsNullOrWhiteSpace(kwRaw))
            {
                var kw = $"%{kwRaw}%";
                q = q.Where(x => EF.Functions.Like(x.BizFieldCode, kw) || EF.Functions.Like(x.BizFieldName, kw));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.BizFieldCode).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_iNOS_Mst_BizField
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_iNOS_Mst_BizField = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_iNOS_Mst_BizField(), CtrlName, actionName, tid); }
    }
}
