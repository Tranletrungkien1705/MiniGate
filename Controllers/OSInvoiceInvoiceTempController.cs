using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 OS_InvoiceInvoiceTempcontroller.cs / OSInvoiceInvoiceTempController (4 POST actions) — Hóa đơn tạm hệ thống ngoài.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/OS_InvoiceInvoiceTempcontroller.cs &amp; Invoice.cs
/// </summary>
public class OSInvoiceInvoiceTempController : MgApiControllerBase
{
    private const string CtrlName = "OSInvoiceInvoiceTemp";

    public OSInvoiceInvoiceTempController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? signStatus, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.OSInvoiceInvoiceTemps.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = Wave12Helper.EscapeLikePattern(q);
            qry = qry.Where(x => EF.Functions.Like(x.InvoiceCode, pat, "\\")
                              || EF.Functions.Like(x.MST, pat, "\\")
                              || EF.Functions.Like(x.CustomerNNTName, pat, "\\")
                              || EF.Functions.Like(x.RefNo, pat, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(signStatus))
            qry = qry.Where(x => x.SignStatus == signStatus.Trim());

        var total = await qry.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        ViewBag.Q = q ?? "";
        ViewBag.SignStatus = signStatus ?? "";
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = total;
        ViewBag.Items = await qry.OrderByDescending(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_OS_Invoice_InvoiceTemp_Get(MgRQ_OS_Invoice_InvoiceTemp? objRQ_OS_Invoice_InvoiceTemp)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_OS_Invoice_InvoiceTemp);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var f = rq.OS_Invoice_InvoiceTemp;
            var q = Db.OSInvoiceInvoiceTemps.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(f?.InvoiceCode)) q = q.Where(x => x.InvoiceCode == f.InvoiceCode.Trim());
            if (!string.IsNullOrWhiteSpace(f?.MST)) q = q.Where(x => x.MST == f.MST.Trim());
            if (!string.IsNullOrWhiteSpace(f?.SignStatus)) q = q.Where(x => x.SignStatus == f.SignStatus.Trim());
            if (!string.IsNullOrWhiteSpace(f?.InvoiceStatus)) q = q.Where(x => x.InvoiceStatus == f.InvoiceStatus.Trim());
            if (!string.IsNullOrWhiteSpace(rq.keyword))
            {
                var pat = Wave12Helper.EscapeLikePattern(rq.keyword);
                q = q.Where(x => EF.Functions.Like(x.InvoiceCode, pat, "\\")
                              || EF.Functions.Like(x.CustomerNNTName, pat, "\\")
                              || EF.Functions.Like(x.RefNo, pat, "\\"));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            var codes = list.Select(x => x.InvoiceCode).ToList();
            var dtls = codes.Count > 0
                ? await Db.OSInvoiceInvoiceTempDtls.AsNoTracking().Where(x => codes.Contains(x.InvoiceCode)).OrderBy(x => x.Idx).ToListAsync()
                : new List<OSInvoiceInvoiceTempDtl>();

            return ServiceSuccess(new MgRT_OS_Invoice_InvoiceTemp
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_OS_Invoice_InvoiceTemp = list,
                Lst_OS_Invoice_InvoiceTempDtl = dtls
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_OS_Invoice_InvoiceTemp(), CtrlName, nameof(WA_OS_Invoice_InvoiceTemp_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_OS_Invoice_InvoiceTemp_Save(MgRQ_OS_Invoice_InvoiceTemp? objRQ_OS_Invoice_InvoiceTemp)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_OS_Invoice_InvoiceTemp);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<OSInvoiceInvoiceTemp>();
            if (rq.Lst_OS_Invoice_InvoiceTemp != null) items.AddRange(rq.Lst_OS_Invoice_InvoiceTemp);
            else if (rq.OS_Invoice_InvoiceTemp != null) items.Add(rq.OS_Invoice_InvoiceTemp);

            if (items.Count == 0)
                throw new MgBizException(MgErrW12.OS_Invoice_InvoiceTemp_SaveX_Input_InvoiceTblInvalid, "Thiếu dữ liệu OS_Invoice_InvoiceTemp.");

            var isDelete = string.Equals(rq.FlagIsDelete, "1", StringComparison.Ordinal);
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var saved = new List<OSInvoiceInvoiceTemp>();
            var savedDtls = new List<OSInvoiceInvoiceTempDtl>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var code = it.InvoiceCode?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(code))
                        code = await NextSeqAsync("INVOICECODE", "OSTMP");

                    var existing = await Db.OSInvoiceInvoiceTemps.FirstOrDefaultAsync(x => x.InvoiceCode == code);
                    if (isDelete)
                    {
                        if (existing == null)
                            throw new MgBizException(MgErrW12.OS_Invoice_InvoiceTemp_CheckDB_InvoiceNotFound, $"Không tìm thấy hóa đơn tạm '{code}'.");
                        if (existing.InvoiceStatus == "ISSUED")
                            throw new MgBizException(MgErrW12.OS_Invoice_InvoiceTemp_SaveX_StatusNotMatched, $"Hóa đơn '{code}' đã phát hành, không thể xóa.");
                        var oldDtls = await Db.OSInvoiceInvoiceTempDtls.Where(d => d.InvoiceCode == code).ToListAsync();
                        if (oldDtls.Count > 0) Db.OSInvoiceInvoiceTempDtls.RemoveRange(oldDtls);
                        Db.OSInvoiceInvoiceTemps.Remove(existing);
                        saved.Add(existing);
                        continue;
                    }

                    var tCode = it.TInvoiceCode?.Trim() ?? "";
                    if (!string.IsNullOrWhiteSpace(tCode)
                        && !await Db.InvoiceTempInvoices.AnyAsync(t => t.TInvoiceCode == tCode))
                    {
                        throw new MgBizException(MgErrW12.OS_Invoice_InvoiceTemp_SaveX_Invalid_TempInvoice_NotFound, $"Không tìm thấy mẫu hóa đơn '{tCode}'.");
                    }

                    if (existing == null)
                    {
                        existing = new OSInvoiceInvoiceTemp
                        {
                            InvoiceCode = code,
                            PaymentMethodCode = "TM/CK",
                            CurrencyCode = "VND",
                            InvoiceStatus = "PENDING",
                            SignStatus = "PENDING",
                            FlagChange = "0",
                            FlagPushOutSite = "0",
                            FlagDeleteOutSite = "0",
                            CreateDTimeUTC = now,
                            CreateBy = actor
                        };
                        CopyTempHeader(it, existing, netId, actor, now);
                        Db.OSInvoiceInvoiceTemps.Add(existing);
                    }
                    else
                    {
                        CopyTempHeader(it, existing, netId, actor, now);
                    }
                    saved.Add(existing);

                    if (rq.Lst_OS_Invoice_InvoiceTempDtl != null)
                    {
                        var oldDtls = await Db.OSInvoiceInvoiceTempDtls.Where(d => d.InvoiceCode == code).ToListAsync();
                        if (oldDtls.Count > 0) Db.OSInvoiceInvoiceTempDtls.RemoveRange(oldDtls);

                        var idx = 1;
                        foreach (var d in rq.Lst_OS_Invoice_InvoiceTempDtl.Where(x => string.IsNullOrWhiteSpace(x.InvoiceCode) || x.InvoiceCode.Trim() == code))
                        {
                            var dtl = new OSInvoiceInvoiceTempDtl
                            {
                                InvoiceCode = code,
                                Idx = d.Idx > 0 ? d.Idx : idx++,
                                NetworkID = string.IsNullOrWhiteSpace(d.NetworkID) ? existing.NetworkID : d.NetworkID.Trim(),
                                SpecCode = d.SpecCode?.Trim() ?? "",
                                SpecName = d.SpecName?.Trim() ?? "",
                                ProductID = d.ProductID?.Trim() ?? "",
                                ProductName = d.ProductName?.Trim() ?? "",
                                VATRateCode = string.IsNullOrWhiteSpace(d.VATRateCode) ? "10" : d.VATRateCode.Trim(),
                                VATRate = d.VATRate,
                                UnitCode = d.UnitCode?.Trim() ?? "",
                                UnitName = d.UnitName?.Trim() ?? "",
                                UnitPrice = d.UnitPrice,
                                Qty = d.Qty,
                                ValInvoice = d.ValInvoice,
                                ValTax = d.ValTax,
                                InventoryCode = d.InventoryCode?.Trim() ?? "",
                                DiscountRate = d.DiscountRate,
                                ValDiscount = d.ValDiscount,
                                InvoiceDtlStatus = string.IsNullOrWhiteSpace(d.InvoiceDtlStatus) ? "ACTIVE" : d.InvoiceDtlStatus.Trim(),
                                Remark = d.Remark?.Trim() ?? "",
                                InvoiceDCF1 = d.InvoiceDCF1?.Trim() ?? "",
                                InvoiceDCF2 = d.InvoiceDCF2?.Trim() ?? "",
                                InvoiceDCF3 = d.InvoiceDCF3?.Trim() ?? "",
                                InvoiceDCF4 = d.InvoiceDCF4?.Trim() ?? "",
                                InvoiceDCF5 = d.InvoiceDCF5?.Trim() ?? "",
                                LogLUDTimeUTC = now,
                                LogLUBy = actor
                            };
                            Db.OSInvoiceInvoiceTempDtls.Add(dtl);
                            savedDtls.Add(dtl);
                        }
                    }
                }

                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                Db.ChangeTracker.Clear();
                throw;
            }

            return ServiceSuccess(new MgRT_OS_Invoice_InvoiceTemp
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = saved.Count, MyTotal = saved.Count },
                Lst_OS_Invoice_InvoiceTemp = saved,
                Lst_OS_Invoice_InvoiceTempDtl = savedDtls
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_OS_Invoice_InvoiceTemp(), CtrlName, nameof(WA_OS_Invoice_InvoiceTemp_Save), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_OS_Invoice_InvoiceTemp_Delete(MgRQ_OS_Invoice_InvoiceTemp? objRQ_OS_Invoice_InvoiceTemp)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_OS_Invoice_InvoiceTemp);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var codes = new List<string>();
            if (!string.IsNullOrWhiteSpace(rq.OS_Invoice_InvoiceTemp?.InvoiceCode)) codes.Add(rq.OS_Invoice_InvoiceTemp.InvoiceCode.Trim());
            if (rq.Lst_OS_Invoice_InvoiceTemp != null)
                codes.AddRange(rq.Lst_OS_Invoice_InvoiceTemp.Where(x => !string.IsNullOrWhiteSpace(x.InvoiceCode)).Select(x => x.InvoiceCode.Trim()));
            codes = codes.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            if (codes.Count == 0)
                throw new MgBizException(MgErrW12.OS_Invoice_InvoiceTemp_SaveX_InvalidInvoiceCode, "Thiếu InvoiceCode cần xóa.");

            List<OSInvoiceInvoiceTemp> targets;
            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                targets = await Db.OSInvoiceInvoiceTemps.Where(x => codes.Contains(x.InvoiceCode)).ToListAsync();
                if (targets.Count == 0)
                    throw new MgBizException(MgErrW12.OS_Invoice_InvoiceTemp_CheckDB_InvoiceNotFound, "Không tìm thấy hóa đơn tạm cần xóa.");

                var dtls = await Db.OSInvoiceInvoiceTempDtls.Where(d => codes.Contains(d.InvoiceCode)).ToListAsync();
                if (dtls.Count > 0) Db.OSInvoiceInvoiceTempDtls.RemoveRange(dtls);
                Db.OSInvoiceInvoiceTemps.RemoveRange(targets);

                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                Db.ChangeTracker.Clear();
                throw;
            }

            return ServiceSuccess(new MgRT_OS_Invoice_InvoiceTemp
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = targets.Count, MyTotal = targets.Count },
                Lst_OS_Invoice_InvoiceTemp = targets
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_OS_Invoice_InvoiceTemp(), CtrlName, nameof(WA_OS_Invoice_InvoiceTemp_Delete), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_OS_Invoice_InvoiceTemp_UpdMultiSignStatus(MgRQ_OS_Invoice_InvoiceTemp? objRQ_OS_Invoice_InvoiceTemp)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_OS_Invoice_InvoiceTemp);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<OSInvoiceInvoiceTemp>();
            if (rq.Lst_OS_Invoice_InvoiceTemp != null) items.AddRange(rq.Lst_OS_Invoice_InvoiceTemp);
            else if (rq.OS_Invoice_InvoiceTemp != null) items.Add(rq.OS_Invoice_InvoiceTemp);

            if (items.Count == 0)
                throw new MgBizException(MgErrW12.OS_Invoice_InvoiceTemp_UpdMultiSignStatus_TblInvalid, "Thiếu danh sách OS_Invoice_InvoiceTemp.");

            var cols = Wave12Helper.ParseColsSet(rq.Ft_Cols_Upd);
            var updSign = cols.Count == 0 || Wave12Helper.HasCol(cols, "OS_Invoice_InvoiceTemp.SignStatus");
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<OSInvoiceInvoiceTemp>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var code = it.InvoiceCode?.Trim() ?? "";
                    var existing = await Db.OSInvoiceInvoiceTemps.FirstOrDefaultAsync(x => x.InvoiceCode == code)
                        ?? throw new MgBizException(MgErrW12.OS_Invoice_InvoiceTemp_CheckDB_InvoiceNotFound, $"Không tìm thấy hóa đơn tạm '{code}'.");

                    if (updSign && !string.IsNullOrWhiteSpace(it.SignStatus))
                        existing.SignStatus = it.SignStatus.Trim();

                    existing.LogLUDTimeUTC = now;
                    existing.LogLUBy = actor;
                    updated.Add(existing);
                }

                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                Db.ChangeTracker.Clear();
                throw;
            }

            return ServiceSuccess(new MgRT_OS_Invoice_InvoiceTemp
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = updated.Count, MyTotal = updated.Count },
                Lst_OS_Invoice_InvoiceTemp = updated
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_OS_Invoice_InvoiceTemp(), CtrlName, nameof(WA_OS_Invoice_InvoiceTemp_UpdMultiSignStatus), tid); }
    }

    private static void CopyTempHeader(OSInvoiceInvoiceTemp src, OSInvoiceInvoiceTemp dst, string netId, string actor, string now)
    {
        if (!string.IsNullOrWhiteSpace(src.MST)) dst.MST = src.MST.Trim();
        dst.NetworkID = string.IsNullOrWhiteSpace(src.NetworkID) ? (string.IsNullOrWhiteSpace(dst.NetworkID) ? netId : dst.NetworkID) : src.NetworkID.Trim();
        if (!string.IsNullOrWhiteSpace(src.RefNo)) dst.RefNo = src.RefNo.Trim();
        if (!string.IsNullOrWhiteSpace(src.FormNo)) dst.FormNo = src.FormNo.Trim();
        if (!string.IsNullOrWhiteSpace(src.Sign)) dst.Sign = src.Sign.Trim();
        if (!string.IsNullOrWhiteSpace(src.SourceInvoiceCode)) dst.SourceInvoiceCode = src.SourceInvoiceCode.Trim();
        if (!string.IsNullOrWhiteSpace(src.InvoiceAdjType)) dst.InvoiceAdjType = src.InvoiceAdjType.Trim();
        if (!string.IsNullOrWhiteSpace(src.PaymentMethodCode)) dst.PaymentMethodCode = src.PaymentMethodCode.Trim();
        if (!string.IsNullOrWhiteSpace(src.InvoiceType2)) dst.InvoiceType2 = src.InvoiceType2.Trim();
        dst.InvoiceDateUTC = string.IsNullOrWhiteSpace(src.InvoiceDateUTC) ? (string.IsNullOrWhiteSpace(dst.InvoiceDateUTC) ? now : dst.InvoiceDateUTC) : src.InvoiceDateUTC.Trim();
        if (!string.IsNullOrWhiteSpace(src.CustomerNNTCode)) dst.CustomerNNTCode = src.CustomerNNTCode.Trim();
        if (!string.IsNullOrWhiteSpace(src.CustomerNNTName)) dst.CustomerNNTName = src.CustomerNNTName.Trim();
        if (!string.IsNullOrWhiteSpace(src.CustomerNNTAddress)) dst.CustomerNNTAddress = src.CustomerNNTAddress.Trim();
        if (!string.IsNullOrWhiteSpace(src.CustomerNNTPhone)) dst.CustomerNNTPhone = src.CustomerNNTPhone.Trim();
        if (!string.IsNullOrWhiteSpace(src.CustomerNNTBankName)) dst.CustomerNNTBankName = src.CustomerNNTBankName.Trim();
        if (!string.IsNullOrWhiteSpace(src.CustomerNNTEmail)) dst.CustomerNNTEmail = src.CustomerNNTEmail.Trim();
        if (!string.IsNullOrWhiteSpace(src.CustomerNNTAccNo)) dst.CustomerNNTAccNo = src.CustomerNNTAccNo.Trim();
        if (!string.IsNullOrWhiteSpace(src.CustomerNNTBuyerName)) dst.CustomerNNTBuyerName = src.CustomerNNTBuyerName.Trim();
        if (!string.IsNullOrWhiteSpace(src.CustomerMST)) dst.CustomerMST = src.CustomerMST.Trim();
        if (!string.IsNullOrWhiteSpace(src.TInvoiceCode)) dst.TInvoiceCode = src.TInvoiceCode.Trim();
        if (!string.IsNullOrWhiteSpace(src.InvoiceNo)) dst.InvoiceNo = src.InvoiceNo.Trim();
        if (!string.IsNullOrWhiteSpace(src.EmailSend)) dst.EmailSend = src.EmailSend.Trim();
        if (!string.IsNullOrWhiteSpace(src.InvoiceFileSpec)) dst.InvoiceFileSpec = src.InvoiceFileSpec;
        if (!string.IsNullOrWhiteSpace(src.InvoiceFilePath)) dst.InvoiceFilePath = src.InvoiceFilePath.Trim();
        if (!string.IsNullOrWhiteSpace(src.InvoicePDFFilePath)) dst.InvoicePDFFilePath = src.InvoicePDFFilePath.Trim();
        dst.TotalValInvoice = src.TotalValInvoice;
        dst.TotalValVAT = src.TotalValVAT;
        dst.TotalValPmt = src.TotalValPmt;
        if (!string.IsNullOrWhiteSpace(src.CurrencyCode)) dst.CurrencyCode = src.CurrencyCode.Trim();
        if (src.CurrencyRate > 0) dst.CurrencyRate = src.CurrencyRate;
        if (!string.IsNullOrWhiteSpace(src.Remark)) dst.Remark = src.Remark.Trim();
        if (!string.IsNullOrWhiteSpace(src.InvoiceStatus)) dst.InvoiceStatus = src.InvoiceStatus.Trim();
        if (!string.IsNullOrWhiteSpace(src.SignStatus)) dst.SignStatus = src.SignStatus.Trim();
        if (!string.IsNullOrWhiteSpace(src.OS_DMS_RefNo)) dst.OS_DMS_RefNo = src.OS_DMS_RefNo.Trim();
        if (!string.IsNullOrWhiteSpace(src.OS_DMS_RefID)) dst.OS_DMS_RefID = src.OS_DMS_RefID.Trim();
        dst.LUDTimeUTC = now;
        dst.LUBy = actor;
        dst.LogLUDTimeUTC = now;
        dst.LogLUBy = actor;
    }
}
