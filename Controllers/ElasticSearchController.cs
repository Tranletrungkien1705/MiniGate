using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 ElasticSearchController.cs (2 POST actions) — Tìm kiếm Sự kiện truy xuất &amp; KDE trên ElasticSearch.
/// Nguồn canonical: MG.MobileGate.Biz.Web/Controllers/ElasticSearchController.cs &amp; ElasticSearch.cs
/// </summary>
[Authorize(Policy = "ApiMutation")]
public class ElasticSearchController : MgApiControllerBase
{
    private const string CtrlName = "ElasticSearch";

    public ElasticSearchController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }


    [HttpPost]
    public async Task<IActionResult> WA_ELTS_Event_Event_Search(MgRQ_ELTS_Event_Event_Search? objRQ_ELTS_Event_Event_Search)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_ELTS_Event_Event_Search);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.EventEvents.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(rq.ELTSEventId))
                q = q.Where(x => x.ELTSEventId == rq.ELTSEventId.Trim());
            if (!string.IsNullOrWhiteSpace(rq.QueryString))
            {
                var pat = Wave12Helper.EscapeLikePattern(rq.QueryString);
                q = q.Where(x => EF.Functions.Like(x.EventNo, pat, "\\")
                              || EF.Functions.Like(x.CTECode, pat, "\\")
                              || EF.Functions.Like(x.CTEDesc, pat, "\\")
                              || EF.Functions.Like(x.GLNOrgName, pat, "\\"));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).AsNoTracking().ToListAsync();
            var specs = new List<EventEventSpec>();
            if (rq.FlagIsGetKDE == "1" && list.Count > 0)
            {
                var nos = list.Select(x => x.EventNo).ToList();
                specs = await Db.EventEventSpecs.AsNoTracking().Where(x => nos.Contains(x.EventNo)).ToListAsync();
            }

            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Event_Event = list,
                Lst_Event_EventSpec = specs
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_ELTS_Event_Event_Search), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_ELTS_Event_EventSpec_SearchByELTSEventId(MgRQ_ELTS_Event_EventSpec_SearchByELTSEventId? objRQ_ELTS_Event_EventSpec_SearchByELTSEventId)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_ELTS_Event_EventSpec_SearchByELTSEventId);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.EventEventSpecs.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(rq.ELTSEventId))
                q = q.Where(x => x.ELTSEventId == rq.ELTSEventId.Trim());
            if (!string.IsNullOrWhiteSpace(rq.CTECode))
                q = q.Where(x => x.CTECode == rq.CTECode.Trim());

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.Id).Skip(start).Take(count).AsNoTracking().ToListAsync();

            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Event_EventSpec = list
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_ELTS_Event_EventSpec_SearchByELTSEventId), tid)); }
    }
}
