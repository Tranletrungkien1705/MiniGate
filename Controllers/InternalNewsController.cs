using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 100% InternalNewsController.cs (4 POST actions) — Danh mục &amp; Tin tức nội bộ.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/InternalNewsController.cs
/// </summary>
public class InternalNewsController : MgApiControllerBase
{
    private const string CtrlName = "InternalNews";

    public InternalNewsController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    // ========================================================================
    // Razor Admin UI (/InternalNews)
    // ========================================================================
    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? cat)
    {
        var qry = Db.MstInternalNewss.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.InternalNewsCode, kw) || EF.Functions.Like(x.NewsTitle, kw) || EF.Functions.Like(x.NewsDesc, kw));
        }
        if (!string.IsNullOrWhiteSpace(cat))
            qry = qry.Where(x => x.CategoryCode == cat.Trim());

        ViewBag.Q = q ?? "";
        ViewBag.Cat = cat ?? "";
        ViewBag.News = await qry.OrderByDescending(x => x.Id).Take(100).ToListAsync();
        ViewBag.Categories = await Db.MstCategoryNewss.AsNoTracking().OrderBy(x => x.CategoryCode).ToListAsync();
        return View();
    }

    // ========================================================================
    // 1-2. Mst_CategoryNews Get & Search
    // ========================================================================
    [HttpPost] public Task<IActionResult> WA_Mst_CategoryNews_Get(MgRQ_Mst_CategoryNews? rq) => QueryCategoryNewsAsync(rq, nameof(WA_Mst_CategoryNews_Get));
    [HttpPost] public Task<IActionResult> WA_Mst_CategoryNews_Search(MgRQ_Mst_CategoryNews? rq) => QueryCategoryNewsAsync(rq, nameof(WA_Mst_CategoryNews_Search));

    private async Task<IActionResult> QueryCategoryNewsAsync(MgRQ_Mst_CategoryNews? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstCategoryNewss.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.categoryCode))
                q = q.Where(x => x.CategoryCode == rq.categoryCode.Trim());
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.CategoryCode).Skip(start).Take(count).ToListAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_CategoryNews = list
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    // ========================================================================
    // 3-4. Mst_InternalNews Get & Search
    // ========================================================================
    [HttpPost]
    public Task<IActionResult> WA_Mst_InternalNews_Get(MgRQ_Mst_InternalNews? objRQ_Mst_InternalNews, string? strKeyword, string? strCategoryCode)
        => QueryInternalNewsAsync(objRQ_Mst_InternalNews, strKeyword, strCategoryCode, nameof(WA_Mst_InternalNews_Get));

    [HttpPost]
    public Task<IActionResult> WA_Mst_InternalNews_Search(MgRQ_Mst_InternalNews? objRQ_Mst_InternalNews, string? strKeyword, string? strCategoryCode)
        => QueryInternalNewsAsync(objRQ_Mst_InternalNews, strKeyword, strCategoryCode, nameof(WA_Mst_InternalNews_Search));

    private async Task<IActionResult> QueryInternalNewsAsync(MgRQ_Mst_InternalNews? bound, string? strKeyword, string? strCategoryCode, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstInternalNewss.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.internalNewsCode))
                q = q.Where(x => x.InternalNewsCode == rq.internalNewsCode.Trim());
            var kwRaw = !string.IsNullOrWhiteSpace(strKeyword) ? strKeyword.Trim() : rq.newsTitle?.Trim();
            if (!string.IsNullOrWhiteSpace(kwRaw))
                q = q.Where(x => EF.Functions.Like(x.NewsTitle, $"%{kwRaw}%"));
            if (!string.IsNullOrWhiteSpace(strCategoryCode))
                q = q.Where(x => x.CategoryCode == strCategoryCode.Trim());

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            var codes = list.Select(x => x.InternalNewsCode).ToList();
            var users = codes.Count > 0 ? await Db.MapUserInNewss.AsNoTracking().Where(x => codes.Contains(x.InternalNewsCode)).ToListAsync() : new();
            var files = codes.Count > 0 ? await Db.NewsAttachFiles.AsNoTracking().Where(x => codes.Contains(x.InternalNewsCode)).OrderBy(x => x.Idx).ToListAsync() : new();

            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_InternalNews = list,
                Lst_Map_UserInNews = users,
                Lst_News_AttachFile = files
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }
}
