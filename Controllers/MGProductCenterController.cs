using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MGProductCenterController.cs (2 POST actions) — Tra cứu Hàng hóa &amp; Khách hàng cho MobileGate ProductCenter.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/MGProductCenterController.cs
/// </summary>
public class MGProductCenterController : MgApiControllerBase
{
    private const string CtrlName = "MGProductCenter";

    public MGProductCenterController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive)
    {
        var qPrd = Db.MstProducts.AsNoTracking().AsQueryable();
        var qCust = Db.MstCustomers.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qPrd = qPrd.Where(x => EF.Functions.Like(x.ProductCode, kw) || EF.Functions.Like(x.ProductName, kw));
            qCust = qCust.Where(x => EF.Functions.Like(x.CustomerCode, kw) || EF.Functions.Like(x.CustomerName, kw));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            qPrd = qPrd.Where(x => x.FlagActive == flagActive.Trim());
            qCust = qCust.Where(x => x.FlagActive == flagActive.Trim());
        }

        ViewBag.Q = q ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.Products = await qPrd.OrderBy(x => x.ProductCode).Take(50).ToListAsync();
        ViewBag.Customers = await qCust.OrderBy(x => x.CustomerCode).Take(50).ToListAsync();
        ViewBag.BOMs = await Db.PrdBOMs.AsNoTracking().Take(30).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Mst_Product_Get(MgRQ_LQDMS_Product? objRQ_Mst_Product)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Product);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstProducts.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.productCode))
                q = q.Where(x => EF.Functions.Like(x.ProductCode, $"%{rq.productCode.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.productCodeBase))
                q = q.Where(x => EF.Functions.Like(x.ProductCodeBase, $"%{rq.productCodeBase.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.FlagActive))
                q = q.Where(x => x.FlagActive == rq.FlagActive.Trim());
            if (!string.IsNullOrWhiteSpace(rq.productKeyword))
            {
                var kw = $"%{rq.productKeyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.ProductCodeUser, kw) || EF.Functions.Like(x.ProductName, kw));
            }

            var (start, count) = ParsePaging(rq);
            var list = await q.OrderBy(x => x.ProductCode).Skip(start).Take(count).ToListAsync();
            return PascalJson(BuildOkEntry(list));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Mst_Product_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Customer_Get(MgRQ_LQDMS_Customer? objRQ_Mst_Customer)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Customer);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstCustomers.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.customerType))
            {
                var ct = rq.customerType.Trim();
                if (ct.Equals("FLAGSUPPLIER", StringComparison.OrdinalIgnoreCase))
                    q = q.Where(x => x.FlagSupplier == "1" && x.FlagActive == "1" && x.FlagEndUser == "0");
                else if (ct.Equals("ENDUSER", StringComparison.OrdinalIgnoreCase))
                    q = q.Where(x => x.FlagEndUser == "1" && x.FlagActive == "1" && x.FlagSupplier == "0");
            }
            if (!string.IsNullOrWhiteSpace(rq.customerKeyword))
            {
                var kw = $"%{rq.customerKeyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.CustomerCode, kw) || EF.Functions.Like(x.CustomerName, kw));
            }

            var (start, count) = ParsePaging(rq);
            var list = await q.OrderBy(x => x.CustomerCode).Skip(start).Take(count).ToListAsync();
            return PascalJson(BuildOkEntry(list));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_Customer_Get), tid)); }
    }
}
