using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 InvoicelicenseController.cs (4 POST actions) — Bản quyền số lượng hóa đơn &amp; Lịch sử cấp bản quyền.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/InvoicelicenseController.cs
/// </summary>
public class InvoicelicenseController : MgApiControllerBase
{
    private const string CtrlName = "Invoicelicense";

    public InvoicelicenseController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    // ========================================================================
    // Razor Admin UI (/Invoicelicense)
    // ========================================================================
    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? status)
    {
        var qLic = Db.InvoiceLicenses.AsNoTracking().AsQueryable();
        var qHist = Db.InvoiceLicenseCreHists.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qLic = qLic.Where(x => EF.Functions.Like(x.MST, kw) || EF.Functions.Like(x.NetworkID, kw));
            qHist = qHist.Where(x => EF.Functions.Like(x.OrgID, kw) || EF.Functions.Like(x.PackageId, kw) || EF.Functions.Like(x.osip_PackageName, kw));
        }
        if (!string.IsNullOrWhiteSpace(status))
            qHist = qHist.Where(x => x.LicStatus == status.Trim());

        ViewBag.Q = q ?? "";
        ViewBag.Status = status ?? "";
        ViewBag.Licenses = await qLic.OrderBy(x => x.MST).Take(100).ToListAsync();
        ViewBag.Histories = await qHist.OrderByDescending(x => x.Id).Take(100).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_Invoice_license_Get(MgRQ_Invoice_license? objRQ_Invoice_license)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_license);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvoiceLicenses.AsNoTracking().AsQueryable();
            var mst = rq.Invoice_license?.MST?.Trim();
            if (!string.IsNullOrWhiteSpace(mst))
                q = q.Where(x => EF.Functions.Like(x.MST, $"%{mst}%"));
            if (!string.IsNullOrWhiteSpace(rq.NetworkID))
                q = q.Where(x => x.NetworkID == rq.NetworkID.Trim());
            if (!string.IsNullOrWhiteSpace(rq.Invoice_license?.FlagActive))
                q = q.Where(x => x.FlagActive == rq.Invoice_license.FlagActive.Trim());

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.MST).Skip(start).Take(count).ToListAsync();
            var hists = await Db.InvoiceLicenseCreHists.AsNoTracking().OrderByDescending(x => x.Id).Take(100).ToListAsync();

            return ServiceSuccess(new MgRT_Invoice_license
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Invoice_license = list,
                Lst_Invoice_licenseCreHist = hists
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_license(), CtrlName, nameof(WA_Invoice_license_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Invoice_license_IncreaseQty(MgRQ_Invoice_license? objRQ_Invoice_license)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_license);
        var (_, netId, _, _) = ExtractHeaders();
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var input = rq.Invoice_license;
            var mst = input?.MST?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(mst))
                throw new MgBizException(MgErr.Invoice_license_IncreaseQty, "Thiếu mã số thuế (MST).");
            if (input == null || input.Qty <= 0)
                throw new MgBizException(MgErr.Invoice_license_InvalidQty, "Số lượng hóa đơn bổ sung (Qty) phải lớn hơn 0.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var lic = await Db.InvoiceLicenses.FirstOrDefaultAsync(x => x.MST == mst);
            if (lic == null)
            {
                lic = new InvoiceLicense
                {
                    MST = mst,
                    NetworkID = string.IsNullOrWhiteSpace(input.NetworkID) ? (string.IsNullOrWhiteSpace(rq.NetworkID) ? netId : rq.NetworkID.Trim()) : input.NetworkID.Trim(),
                    TotalQty = input.Qty,
                    Qty = input.Qty,
                    FlagActive = "1",
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                };
                Db.InvoiceLicenses.Add(lic);
            }
            else
            {
                lic.TotalQty += input.Qty;
                lic.Qty += input.Qty;
                lic.LogLUDTimeUTC = now;
                lic.LogLUBy = actor;
            }
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Invoice_license
            {
                c_K_DT_Sys = BuildSysInfo(tid, mst),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_Invoice_license = new List<InvoiceLicense> { lic }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_license(), CtrlName, nameof(WA_Invoice_license_IncreaseQty), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Invoice_licenseCreHist_Get(MgRQ_Invoice_licenseCreHist? objRQ_Invoice_licenseCreHist)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_licenseCreHist);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvoiceLicenseCreHists.AsNoTracking().AsQueryable();
            var orgFilter = rq.Invoice_licenseCreHist?.OrgID?.Trim();
            if (!string.IsNullOrWhiteSpace(orgFilter)) q = q.Where(x => x.OrgID == orgFilter);
            var pkgFilter = rq.Invoice_licenseCreHist?.PackageId?.Trim();
            if (!string.IsNullOrWhiteSpace(pkgFilter)) q = q.Where(x => EF.Functions.Like(x.PackageId, $"%{pkgFilter}%"));
            var statusFilter = rq.Invoice_licenseCreHist?.LicStatus?.Trim();
            if (!string.IsNullOrWhiteSpace(statusFilter)) q = q.Where(x => x.LicStatus == statusFilter);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_Invoice_licenseCreHist
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Invoice_licenseCreHist = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_licenseCreHist(), CtrlName, nameof(WA_Invoice_licenseCreHist_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Invoice_licenseCreHist_GetAndSave(MgRQ_Invoice_licenseCreHist? objRQ_Invoice_licenseCreHist)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_licenseCreHist);
        var (_, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<InvoiceLicenseCreHist>();
            if (rq.Invoice_licenseCreHist != null) items.Add(rq.Invoice_licenseCreHist);
            if (rq.Lst_Invoice_licenseCreHist != null) items.AddRange(rq.Lst_Invoice_licenseCreHist);

            foreach (var it in items)
            {
                if (string.IsNullOrWhiteSpace(it.PackageId))
                    throw new MgBizException(MgErr.Invoice_licenseCreHist_GetAndSave, "Thiếu mã gói bản quyền (PackageId).");
                var orgKey = string.IsNullOrWhiteSpace(it.OrgID) ? (string.IsNullOrWhiteSpace(rq.OrgID) ? orgId : rq.OrgID.Trim()) : it.OrgID.Trim();
                var existing = await Db.InvoiceLicenseCreHists.FirstOrDefaultAsync(x => x.OrgID == orgKey && x.PackageId == it.PackageId.Trim() && x.StartDate == it.StartDate);
                if (existing == null)
                {
                    it.Id = 0;
                    it.OrgID = orgKey;
                    it.PackageId = it.PackageId.Trim();
                    if (string.IsNullOrWhiteSpace(it.osip_PackageId)) it.osip_PackageId = it.PackageId;
                    if (string.IsNullOrWhiteSpace(it.LicStatus)) it.LicStatus = "ACTIVE";
                    Db.InvoiceLicenseCreHists.Add(it);
                }
                else
                {
                    if (!string.IsNullOrWhiteSpace(it.LicStatus)) existing.LicStatus = it.LicStatus;
                    if (!string.IsNullOrWhiteSpace(it.EndDate)) existing.EndDate = it.EndDate;
                    if (!string.IsNullOrWhiteSpace(it.osip_PackageName)) existing.osip_PackageName = it.osip_PackageName;
                    if (it.osip_Price > 0) existing.osip_Price = it.osip_Price;
                    if (!string.IsNullOrWhiteSpace(it.osip_Subscription)) existing.osip_Subscription = it.osip_Subscription;
                    if (it.ModuleQtyInvoice > 0) existing.ModuleQtyInvoice = it.ModuleQtyInvoice;
                }
            }
            if (items.Count > 0) await Db.SaveChangesAsync();

            var list = await Db.InvoiceLicenseCreHists.AsNoTracking().OrderByDescending(x => x.Id).Take(100).ToListAsync();
            return ServiceSuccess(new MgRT_Invoice_licenseCreHist
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = list.Count, MyTotal = list.Count },
                Lst_Invoice_licenseCreHist = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_licenseCreHist(), CtrlName, nameof(WA_Invoice_licenseCreHist_GetAndSave), tid); }
    }
}
