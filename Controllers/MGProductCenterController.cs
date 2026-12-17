using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MGProductCenterController.cs (2 POST actions) — Tra cứu Hàng hóa &amp; Khách hàng cho MobileGate ProductCenter.
/// Nguồn canonical: MG.MobileGate.Biz.Web/Controllers/MGProductCenterController.cs
/// </summary>
[Authorize(Policy = "ApiMutation")]
public class MGProductCenterController : MgApiControllerBase
{
    private const string CtrlName = "MGProductCenter";

    public MGProductCenterController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }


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
            var list = await q.OrderBy(x => x.ProductCode).Skip(start).Take(count).AsNoTracking().ToListAsync();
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
            var list = await q.OrderBy(x => x.CustomerCode).Skip(start).Take(count).AsNoTracking().ToListAsync();
            return PascalJson(BuildOkEntry(list));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_Customer_Get), tid)); }
    }

    /// <summary>
    /// Mobile Catalog Sync (Brands, Models, Specs, SpecPrices, ProductIDs, Products) cho MobileGate App &amp; PDA.
    /// </summary>
    [HttpPost("/MGProductCenter/SyncCatalog")]
    [HttpGet("/api/v1/mobile-catalog/sync")]
    [HttpPost("/api/v1/mobile-catalog/sync")]
    public async Task<IActionResult> SyncCatalog(
        [FromBody] MgRQ_MobileCatalogSync? body = null,
        [FromQuery] string? sinceUtc = null,
        [FromQuery] string? deviceCode = null,
        [FromQuery] bool includeInactive = false)
    {
        var rq = body ?? new MgRQ_MobileCatalogSync();
        var isPost = HttpContext?.Request?.Method == "POST";
        var tid = GetNextTId();
        var (token, netId, orgId, _) = ExtractHeaders();
        if (isPost && !string.IsNullOrWhiteSpace(token))
        {
            var (ok, _) = await CheckAuthorizeAsync(token, orgId);
            if (!ok) return AuthorizeFailedJson();
        }

        try
        {
            if (isPost && (!string.IsNullOrWhiteSpace(rq.GwUserCode) || !string.IsNullOrWhiteSpace(rq.GwPassword)))
                CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);

            var cursor = (!string.IsNullOrWhiteSpace(rq.SinceUtc) ? rq.SinceUtc : sinceUtc)?.Trim();
            var dev = (!string.IsNullOrWhiteSpace(rq.DeviceCode) ? rq.DeviceCode : deviceCode)?.Trim() ?? "PDA01";
            var incl = rq.IncludeInactive || includeInactive;

            var brandsQ = Db.MstBrands.AsNoTracking().AsQueryable();
            var modelsQ = Db.MstModels.AsNoTracking().AsQueryable();
            var specsQ = Db.MstSpecs.AsNoTracking().AsQueryable();
            var pricesQ = Db.MstSpecPrices.AsNoTracking().AsQueryable();
            var pidsQ = Db.PrdProductIDs.AsNoTracking().AsQueryable();
            var prodsQ = Db.MstProducts.AsNoTracking().AsQueryable();

            if (!incl)
            {
                brandsQ = brandsQ.Where(x => x.FlagActive == "1");
                modelsQ = modelsQ.Where(x => x.FlagActive == "1");
                specsQ = specsQ.Where(x => x.FlagActive == "1");
                pricesQ = pricesQ.Where(x => x.FlagActive == "1");
            }
            if (!string.IsNullOrWhiteSpace(cursor))
            {
                brandsQ = brandsQ.Where(x => string.Compare(x.LogLUDTimeUTC, cursor) >= 0);
                modelsQ = modelsQ.Where(x => string.Compare(x.LogLUDTimeUTC, cursor) >= 0);
                specsQ = specsQ.Where(x => string.Compare(x.LogLUDTimeUTC, cursor) >= 0);
                pricesQ = pricesQ.Where(x => string.Compare(x.LogLUDTimeUTC, cursor) >= 0);
                pidsQ = pidsQ.Where(x => string.Compare(x.LogLUDTimeUTC, cursor) >= 0);
                prodsQ = prodsQ.Where(x => string.Compare(x.LogLUDTimeUTC, cursor) >= 0);
            }

            var brands = await brandsQ.OrderBy(x => x.BrandCode).ToListAsync();
            var models = await modelsQ.OrderBy(x => x.ModelCode).ToListAsync();
            var specs = await specsQ.OrderBy(x => x.SpecCode).ToListAsync();
            var prices = await pricesQ.OrderBy(x => x.SpecCode).ThenBy(x => x.UnitCode).ToListAsync();
            var pids = await pidsQ.OrderByDescending(x => x.Id).Take(200).ToListAsync();
            var products = await prodsQ.OrderBy(x => x.ProductCode).Take(200).ToListAsync();

            var nowUtc = NowUtcStr();
            var rawKey = $"{orgId}|{netId}|{models.Count}|{specs.Count}|{prices.Count}|{pids.Count}|{nowUtc}";
            var checksum = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawKey))).ToLowerInvariant();

            Db.MobileCatalogSyncLogs.Add(new MobileCatalogSyncLog
            {
                OrgID = string.IsNullOrWhiteSpace(rq.OrgID) ? orgId : rq.OrgID.Trim(),
                NetworkID = string.IsNullOrWhiteSpace(rq.NetworkID) ? netId : rq.NetworkID.Trim(),
                DeviceCode = dev,
                SyncCursorUtc = cursor ?? "",
                SyncedModels = models.Count,
                SyncedSpecs = specs.Count,
                SyncedPrices = prices.Count,
                SyncedProductIds = pids.Count,
                ChecksumSha256 = checksum,
                SyncedAtUtc = nowUtc
            });
            await Db.SaveChangesAsync();

            return PascalJson(BuildOkEntry(new
            {
                SyncTimestampUtc = nowUtc,
                CursorSinceUtc = cursor,
                DeviceCode = dev,
                ChecksumSha256 = checksum,
                Counts = new
                {
                    Brands = brands.Count,
                    Models = models.Count,
                    Specs = specs.Count,
                    SpecPrices = prices.Count,
                    ProductIDs = pids.Count,
                    Products = products.Count
                },
                Lst_Mst_Brand = brands,
                Lst_Mst_Model = models,
                Lst_Mst_Spec = specs,
                Lst_Mst_SpecPrice = prices,
                Lst_Prd_ProductID = pids,
                Lst_Mst_Product = products
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(SyncCatalog), tid)); }
    }

    [HttpGet("/api/v1/mobile-catalog/sync-logs")]
    public async Task<IActionResult> SyncLogs()
    {
        var list = await Db.MobileCatalogSyncLogs.AsNoTracking().OrderByDescending(x => x.Id).Take(100).ToListAsync();
        return PascalJson(BuildOkEntry(new { Lst_SyncLog = list }));
    }
}
