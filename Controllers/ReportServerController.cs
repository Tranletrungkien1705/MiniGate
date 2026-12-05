using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 ReportServerController.cs (5 POST actions) — Tra cứu ReportServer: Hóa đơn, NNT, Inos Org &amp; Inos User.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/ReportServerController.cs
/// </summary>
public class ReportServerController : MgApiControllerBase
{
    private const string CtrlName = "ReportServer";

    public ReportServerController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 15;

        var invQ = Db.InvoiceInvoices.AsNoTracking().AsQueryable();
        var nntQ = Db.MstNNTs.AsNoTracking().AsQueryable();
        var orgQ = Db.MstSvInosOrgs.AsNoTracking().AsQueryable();
        var usrQ = Db.MstSvInosUsers.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = Wave12Helper.EscapeLikePattern(q);
            invQ = invQ.Where(x => EF.Functions.Like(x.InvoiceCode, pat, "\\") || EF.Functions.Like(x.MST, pat, "\\") || EF.Functions.Like(x.CustomerNNTName, pat, "\\"));
            nntQ = nntQ.Where(x => EF.Functions.Like(x.MST, pat, "\\") || EF.Functions.Like(x.NNTFullName, pat, "\\"));
            orgQ = orgQ.Where(x => EF.Functions.Like(x.MST, pat, "\\") || EF.Functions.Like(x.Name, pat, "\\"));
            usrQ = usrQ.Where(x => EF.Functions.Like(x.Email, pat, "\\") || EF.Functions.Like(x.MST, pat, "\\"));
        }

        var total = await invQ.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        ViewBag.Q = q ?? "";
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = total;
        ViewBag.Invoices = await invQ.OrderByDescending(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        ViewBag.NNTs = (await nntQ.OrderBy(x => x.MST).Take(20).ToListAsync()).Select(RedactNnt).ToList();
        ViewBag.InosOrgs = await orgQ.OrderBy(x => x.InosOrgId).Take(20).ToListAsync();
        ViewBag.InosUsers = await usrQ.OrderBy(x => x.Email).Take(20).ToListAsync();
        return View();
    }

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Invoice_Invoice_Get(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice)
        => QueryInvoicesAsync(objRQ_Invoice_Invoice, byMst: false, nameof(WA_RptSv_Invoice_Invoice_Get));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Invoice_Invoice_GetByMST(MgRQ_Qinvoice_Invoice? objRQ_Invoice_Invoice)
        => QueryInvoicesAsync(objRQ_Invoice_Invoice, byMst: true, nameof(WA_RptSv_Invoice_Invoice_GetByMST));

    private async Task<IActionResult> QueryInvoicesAsync(MgRQ_Qinvoice_Invoice? bound, bool byMst, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvoiceInvoices.AsNoTracking().AsQueryable();

            var invCode = rq.invoiceCode?.Trim() ?? rq.Invoice_Invoice?.InvoiceCode?.Trim();
            if (!byMst && !string.IsNullOrWhiteSpace(invCode))
                q = q.Where(x => x.InvoiceCode == invCode);

            var mst = rq.mST?.Trim() ?? rq.Invoice_Invoice?.MST?.Trim();
            if (!string.IsNullOrWhiteSpace(mst))
                q = q.Where(x => x.MST == mst);

            if (!string.IsNullOrWhiteSpace(rq.invoiceStatus))
                q = q.Where(x => x.InvoiceStatus == rq.invoiceStatus.Trim());

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();

            var dtls = new List<InvoiceInvoiceDtl>();
            if ((!string.IsNullOrWhiteSpace(rq.Rt_Cols_Invoice_InvoiceDtl) || !string.IsNullOrWhiteSpace(invCode)) && list.Count > 0)
            {
                var codes = list.Select(x => x.InvoiceCode).ToList();
                dtls = await Db.InvoiceInvoiceDtls.AsNoTracking()
                    .Where(x => codes.Contains(x.InvoiceCode))
                    .OrderBy(x => x.Idx)
                    .ToListAsync();
            }

            return ServiceSuccess(new MgRT_Invoice_Invoice
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Invoice_Invoice = list,
                Lst_Invoice_InvoiceDtl = dtls
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_Invoice(), CtrlName, actionName, tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Mst_NNT_Get(MgRQ_Mst_NNT? objRQ_Mst_NNT)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_NNT);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstNNTs.AsNoTracking().AsQueryable();

            var mst = !string.IsNullOrWhiteSpace(rq.MST) ? rq.MST.Trim() : rq.Mst_NNT?.MST?.Trim();
            if (!string.IsNullOrWhiteSpace(mst)) q = q.Where(x => x.MST == mst);

            var dlCode = !string.IsNullOrWhiteSpace(rq.DLCode) ? rq.DLCode.Trim() : rq.Mst_NNT?.DLCode?.Trim();
            if (!string.IsNullOrWhiteSpace(dlCode)) q = q.Where(x => x.DLCode == dlCode);

            if (!string.IsNullOrWhiteSpace(rq.nntKeyword))
            {
                var pat = Wave12Helper.EscapeLikePattern(rq.nntKeyword);
                q = q.Where(x => EF.Functions.Like(x.MST, pat, "\\") || EF.Functions.Like(x.NNTFullName, pat, "\\"));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = (await q.OrderBy(x => x.MST).Skip(start).Take(count).ToListAsync()).Select(RedactNnt).ToList();

            return ServiceSuccess(new MgRT_Mst_NNT
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_NNT = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_NNT(), CtrlName, nameof(WA_RptSv_Mst_NNT_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_MstSv_Inos_Org_Get(MgRQ_MstSv_Inos_Org? objRQ_MstSv_Inos_Org)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_MstSv_Inos_Org);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstSvInosOrgs.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(rq.MstSv_Inos_Org?.MST))
                q = q.Where(x => x.MST == rq.MstSv_Inos_Org.MST.Trim());
            if (!string.IsNullOrWhiteSpace(rq.MstSv_Inos_Org?.InosOrgId))
                q = q.Where(x => x.InosOrgId == rq.MstSv_Inos_Org.InosOrgId.Trim());
            if (!string.IsNullOrWhiteSpace(rq.MstSv_Inos_Org?.Name))
            {
                var pat = Wave12Helper.EscapeLikePattern(rq.MstSv_Inos_Org.Name);
                q = q.Where(x => EF.Functions.Like(x.Name, pat, "\\") || EF.Functions.Like(x.MST, pat, "\\"));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.InosOrgId).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_MstSv_Inos_Org
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_MstSv_Inos_Org = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_MstSv_Inos_Org(), CtrlName, nameof(WA_RptSv_MstSv_Inos_Org_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_MstSv_Inos_User_Get(MgRQ_MstSv_Inos_User? objRQ_MstSv_Inos_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_MstSv_Inos_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstSvInosUsers.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(rq.MstSv_Inos_User?.Email))
                q = q.Where(x => x.Email == rq.MstSv_Inos_User.Email.Trim());
            if (!string.IsNullOrWhiteSpace(rq.MstSv_Inos_User?.MST))
                q = q.Where(x => x.MST == rq.MstSv_Inos_User.MST.Trim());
            if (!string.IsNullOrWhiteSpace(rq.MstSv_Inos_User?.Name))
            {
                var pat = Wave12Helper.EscapeLikePattern(rq.MstSv_Inos_User.Name);
                q = q.Where(x => EF.Functions.Like(x.Name, pat, "\\") || EF.Functions.Like(x.Email, pat, "\\"));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.Email).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_MstSv_Inos_User
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_MstSv_Inos_User = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_MstSv_Inos_User(), CtrlName, nameof(WA_RptSv_MstSv_Inos_User_Get), tid); }
    }

    private static MstNNT RedactNnt(MstNNT x) => new()
    {
        Id = x.Id,
        TempCode = x.TempCode,
        MST = x.MST,
        OrgID = x.OrgID,
        NNTFullName = x.NNTFullName,
        NetworkID = x.NetworkID,
        MSTParent = x.MSTParent,
        MSTBUCode = x.MSTBUCode,
        MSTBUPattern = x.MSTBUPattern,
        MSTLevel = x.MSTLevel,
        ProvinceCode = x.ProvinceCode,
        DistrictCode = x.DistrictCode,
        DLCode = x.DLCode,
        NNTAddress = x.NNTAddress,
        NNTMobile = x.NNTMobile,
        NNTPhone = x.NNTPhone,
        NNTFax = x.NNTFax,
        PresentBy = x.PresentBy,
        BusinessRegNo = x.BusinessRegNo,
        NNTPosition = x.NNTPosition,
        PresentIDNo = x.PresentIDNo,
        PresentIDType = x.PresentIDType,
        GovTaxID = x.GovTaxID,
        ContactName = x.ContactName,
        ContactPhone = x.ContactPhone,
        ContactEmail = x.ContactEmail,
        Website = x.Website,
        CANumber = x.CANumber,
        CAOrg = x.CAOrg,
        CAEffDTimeUTCStart = x.CAEffDTimeUTCStart,
        CAEffDTimeUTCEnd = x.CAEffDTimeUTCEnd,
        PackageCode = x.PackageCode,
        CreatedDate = x.CreatedDate,
        CreateDTime = x.CreateDTime,
        CreateDTimeUTC = x.CreateDTimeUTC,
        CreateBy = x.CreateBy,
        AccNo = x.AccNo,
        AccHolder = x.AccHolder,
        BankName = x.BankName,
        BizType = x.BizType,
        BizFieldCode = x.BizFieldCode,
        BizSizeCode = x.BizSizeCode,
        RegisterStatus = x.RegisterStatus,
        TCTStatus = x.TCTStatus,
        FlagActive = x.FlagActive,
        Remark = x.Remark,
        LogoFilePathFull = x.LogoFilePathFull,
        DepartmentCode = x.DepartmentCode,
        DepartmentName = x.DepartmentName,
        UserName = x.UserName,
        QtyLicense = x.QtyLicense,
        CTSPath = x.CTSPath,
        NNTType = x.NNTType,
        LogLUDTimeUTC = x.LogLUDTimeUTC,
        LogLUBy = x.LogLUBy,
        mp_ProvinceCode = x.mp_ProvinceCode,
        mp_ProvinceName = x.mp_ProvinceName,
        md_DistrictCode = x.md_DistrictCode,
        md_DistrictName = x.md_DistrictName,
        mgt_GovTaxID = x.mgt_GovTaxID,
        mgt_GovTaxName = x.mgt_GovTaxName
    };
}
