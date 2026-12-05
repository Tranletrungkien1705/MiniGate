using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 100% InvoiceTempInvoiceController.cs (6 POST actions) — Mẫu hóa đơn điện tử (Get, Save, UpdQtyInvoiceNo, Issued, InActive, Cancel).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/InvoiceTempInvoiceController.cs
/// </summary>
public class InvoiceTempInvoiceController : MgApiControllerBase
{
    private const string CtrlName = "InvoiceTempInvoice";

    public InvoiceTempInvoiceController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    // ========================================================================
    // Razor Admin UI (/InvoiceTempInvoice)
    // ========================================================================
    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? status)
    {
        var qry = Db.InvoiceTempInvoices.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.TInvoiceCode, kw) || EF.Functions.Like(x.TInvoiceName, kw) || EF.Functions.Like(x.FormNo, kw) || EF.Functions.Like(x.Sign, kw));
        }
        if (!string.IsNullOrWhiteSpace(status))
            qry = qry.Where(x => x.TInvoiceStatus == status.Trim());

        ViewBag.Q = q ?? "";
        ViewBag.Status = status ?? "";
        ViewBag.Templates = await qry.OrderByDescending(x => x.Id).Take(100).ToListAsync();
        return View();
    }

    // ========================================================================
    // 1. WA_Invoice_TempInvoice_Get
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Invoice_TempInvoice_Get(MgRQ_Invoice_TempInvoice? objRQ_Invoice_TempInvoice)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_TempInvoice);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvoiceTempInvoices.AsNoTracking();
            var code = rq.tInvoiceCode?.Trim() ?? rq.Invoice_TempInvoice?.TInvoiceCode?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.TInvoiceCode == code);
            if (!string.IsNullOrWhiteSpace(rq.mST)) q = q.Where(x => x.MST == rq.mST.Trim());
            if (!string.IsNullOrWhiteSpace(rq.tInvoiceStatus))
            {
                var sts = SplitStatusList(rq.tInvoiceStatus);
                if (sts.Count > 0) q = q.Where(x => sts.Contains(x.TInvoiceStatus));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            var codes = list.Select(x => x.TInvoiceCode).ToList();
            var cfs = codes.Count > 0 ? await Db.InvoiceTempCustomFields.AsNoTracking().Where(x => codes.Contains(x.TInvoiceCode)).ToListAsync() : new();

            return ServiceSuccess(new MgRT_Invoice_TempInvoice
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Invoice_TempInvoice = list,
                Lst_Invoice_TempCustomField = cfs
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_TempInvoice(), CtrlName, nameof(WA_Invoice_TempInvoice_Get), tid); }
    }

    // ========================================================================
    // 2. WA_Invoice_TempInvoice_Save
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Invoice_TempInvoice_Save(MgRQ_Invoice_TempInvoice? objRQ_Invoice_TempInvoice)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_TempInvoice);
        var (_, netId, _, _) = ExtractHeaders();
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var tpl = rq.Invoice_TempInvoice ?? throw new MgBizException(MgErr.Invoice_TempInvoice_Save, "Thiếu đối tượng Invoice_TempInvoice.");
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var code = string.IsNullOrWhiteSpace(tpl.TInvoiceCode) ? await NextSeqAsync("TINVOICECODE", "TPLINV") : tpl.TInvoiceCode.Trim();
            var existing = await Db.InvoiceTempInvoices.FirstOrDefaultAsync(x => x.TInvoiceCode == code);

            if (rq.FlagIsDelete == "1")
            {
                if (existing == null)
                    throw new MgBizException(MgErr.Invoice_TempInvoice_NotFound, $"Không tìm thấy mẫu '{code}'.");
                if (existing.TInvoiceStatus == "ISSUED")
                    throw new MgBizException(MgErr.Invoice_TempInvoice_StatusNotMatched, $"Mẫu '{code}' đã ISSUED, không thể xóa.");
                var oldCfs = await Db.InvoiceTempCustomFields.Where(x => x.TInvoiceCode == code).ToListAsync();
                if (oldCfs.Count > 0) Db.InvoiceTempCustomFields.RemoveRange(oldCfs);
                Db.InvoiceTempInvoices.Remove(existing);
                await Db.SaveChangesAsync();
                return ServiceSuccess(new MgRT_Invoice_TempInvoice { c_K_DT_Sys = BuildSysInfo(tid), Lst_Invoice_TempInvoice = new List<InvoiceTempInvoice> { existing } });
            }

            if (existing == null)
            {
                tpl.Id = 0;
                tpl.TInvoiceCode = code;
                if (string.IsNullOrWhiteSpace(tpl.NetworkID)) tpl.NetworkID = netId;
                if (string.IsNullOrWhiteSpace(tpl.TInvoiceStatus)) tpl.TInvoiceStatus = "PENDING";
                if (string.IsNullOrWhiteSpace(tpl.FlagActive)) tpl.FlagActive = "1";
                tpl.CreateDTimeUTC = now; tpl.CreateBy = actor;
                tpl.LUDTimeUTC = now; tpl.LUBy = actor;
                tpl.LogLUDTimeUTC = now; tpl.LogLUBy = actor;
                Db.InvoiceTempInvoices.Add(tpl);
                existing = tpl;
            }
            else
            {
                if (existing.TInvoiceStatus is "CANCELED" or "CANCEL" or "INACTIVE")
                    throw new MgBizException(MgErr.Invoice_TempInvoice_StatusNotMatched, $"Mẫu '{code}' ở trạng thái '{existing.TInvoiceStatus}', không thể chỉnh sửa.");
                if (!string.IsNullOrWhiteSpace(tpl.MST)) existing.MST = tpl.MST;
                if (!string.IsNullOrWhiteSpace(tpl.PaymentMethodCode)) existing.PaymentMethodCode = tpl.PaymentMethodCode;
                if (!string.IsNullOrWhiteSpace(tpl.InvoiceType)) existing.InvoiceType = tpl.InvoiceType;
                if (!string.IsNullOrWhiteSpace(tpl.TInvoiceName)) existing.TInvoiceName = tpl.TInvoiceName;
                if (!string.IsNullOrWhiteSpace(tpl.FormNo)) existing.FormNo = tpl.FormNo;
                if (!string.IsNullOrWhiteSpace(tpl.Sign)) existing.Sign = tpl.Sign;
                if (!string.IsNullOrWhiteSpace(tpl.NNTName)) existing.NNTName = tpl.NNTName;
                if (!string.IsNullOrWhiteSpace(tpl.NNTAddress)) existing.NNTAddress = tpl.NNTAddress;
                if (!string.IsNullOrWhiteSpace(tpl.LogoFilePath)) existing.LogoFilePath = tpl.LogoFilePath;
                if (!string.IsNullOrWhiteSpace(tpl.TInvoiceBody)) existing.TInvoiceBody = tpl.TInvoiceBody;
                if (!string.IsNullOrWhiteSpace(tpl.WatermarkFilePath)) existing.WatermarkFilePath = tpl.WatermarkFilePath;
                if (!string.IsNullOrWhiteSpace(tpl.InvoiceTGroupCode)) existing.InvoiceTGroupCode = tpl.InvoiceTGroupCode;
                if (!string.IsNullOrWhiteSpace(tpl.Remark)) existing.Remark = tpl.Remark;
                existing.LUDTimeUTC = now; existing.LUBy = actor;
                existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
            }

            if (rq.Lst_Invoice_TempCustomField != null)
            {
                var oldCfs = await Db.InvoiceTempCustomFields.Where(x => x.TInvoiceCode == code).ToListAsync();
                if (oldCfs.Count > 0) Db.InvoiceTempCustomFields.RemoveRange(oldCfs);
                foreach (var cf in rq.Lst_Invoice_TempCustomField)
                {
                    cf.Id = 0;
                    cf.TInvoiceCode = code;
                    if (string.IsNullOrWhiteSpace(cf.NetworkID)) cf.NetworkID = existing.NetworkID;
                    cf.LogLUDTimeUTC = now; cf.LogLUBy = actor;
                    Db.InvoiceTempCustomFields.Add(cf);
                }
            }

            await Db.SaveChangesAsync();
            var cfs = await Db.InvoiceTempCustomFields.AsNoTracking().Where(x => x.TInvoiceCode == code).ToListAsync();
            return ServiceSuccess(new MgRT_Invoice_TempInvoice
            {
                c_K_DT_Sys = BuildSysInfo(tid, code),
                Lst_Invoice_TempInvoice = new List<InvoiceTempInvoice> { existing },
                Lst_Invoice_TempCustomField = cfs
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_TempInvoice(), CtrlName, nameof(WA_Invoice_TempInvoice_Save), tid); }
    }

    // ========================================================================
    // 3. WA_Invoice_TempInvoice_UpdQtyInvoiceNo
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Invoice_TempInvoice_UpdQtyInvoiceNo(MgRQ_Invoice_TempInvoice? objRQ_Invoice_TempInvoice)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_TempInvoice);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var tpl = rq.Invoice_TempInvoice ?? throw new MgBizException(MgErr.Invoice_TempInvoice_UpdQtyInvoiceNo, "Thiếu Invoice_TempInvoice.");
            var code = tpl.TInvoiceCode?.Trim();
            if (string.IsNullOrWhiteSpace(code))
                throw new MgBizException(MgErr.Invoice_TempInvoice_UpdQtyInvoiceNo, "Thiếu TInvoiceCode.");

            var existing = await Db.InvoiceTempInvoices.FirstOrDefaultAsync(x => x.TInvoiceCode == code)
                ?? throw new MgBizException(MgErr.Invoice_TempInvoice_NotFound, $"Không tìm thấy mẫu '{code}'.");

            if (tpl.StartInvoiceNo > 0) existing.StartInvoiceNo = tpl.StartInvoiceNo;
            if (tpl.EndInvoiceNo > 0) existing.EndInvoiceNo = tpl.EndInvoiceNo;
            if (existing.EndInvoiceNo < existing.StartInvoiceNo)
                throw new MgBizException(MgErr.Invoice_TempInvoice_UpdQtyInvoiceNo, "EndInvoiceNo phải >= StartInvoiceNo.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            existing.UpdQtyInvoiceNoDTimeUTC = now; existing.UpdQtyInvoiceBy = actor;
            existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Invoice_TempInvoice { c_K_DT_Sys = BuildSysInfo(tid), Lst_Invoice_TempInvoice = new List<InvoiceTempInvoice> { existing } });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_TempInvoice(), CtrlName, nameof(WA_Invoice_TempInvoice_UpdQtyInvoiceNo), tid); }
    }

    // ========================================================================
    // 4-6. Issued / InActive / Cancel
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Invoice_TempInvoice_Issued(MgRQ_Invoice_TempInvoice? objRQ_Invoice_TempInvoice)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_TempInvoice);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var code = rq.Invoice_TempInvoice?.TInvoiceCode?.Trim() ?? rq.tInvoiceCode?.Trim();
            if (string.IsNullOrWhiteSpace(code))
                throw new MgBizException(MgErr.Invoice_TempInvoice_Issued, "Thiếu TInvoiceCode.");

            var existing = await Db.InvoiceTempInvoices.FirstOrDefaultAsync(x => x.TInvoiceCode == code)
                ?? throw new MgBizException(MgErr.Invoice_TempInvoice_NotFound, $"Không tìm thấy mẫu '{code}'.");
            if (existing.TInvoiceStatus != "PENDING" || existing.FlagActive != "1")
                throw new MgBizException(MgErr.Invoice_TempInvoice_StatusNotMatched, $"Chỉ được phát hành mẫu khi đang PENDING & Active (hiện tại: '{existing.TInvoiceStatus}').");
            if (existing.StartInvoiceNo <= 0 || existing.EndInvoiceNo < existing.StartInvoiceNo)
                throw new MgBizException(MgErr.Invoice_TempInvoice_Issued_InvalidRange, "Dải số hóa đơn StartInvoiceNo/EndInvoiceNo không hợp lệ.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            if (!string.IsNullOrWhiteSpace(rq.Invoice_TempInvoice?.EffDateStart)) existing.EffDateStart = rq.Invoice_TempInvoice.EffDateStart;
            if (!string.IsNullOrWhiteSpace(rq.Invoice_TempInvoice?.Remark)) existing.Remark = rq.Invoice_TempInvoice.Remark;
            existing.TInvoiceStatus = "ISSUED";
            existing.IssuedDTimeUTC = now; existing.Issuedby = actor;
            existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Invoice_TempInvoice { c_K_DT_Sys = BuildSysInfo(tid), Lst_Invoice_TempInvoice = new List<InvoiceTempInvoice> { existing } });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_TempInvoice(), CtrlName, nameof(WA_Invoice_TempInvoice_Issued), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Invoice_TempInvoice_InActive(MgRQ_Invoice_TempInvoice? objRQ_Invoice_TempInvoice)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_TempInvoice);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var code = rq.Invoice_TempInvoice?.TInvoiceCode?.Trim() ?? rq.tInvoiceCode?.Trim();
            if (string.IsNullOrWhiteSpace(code))
                throw new MgBizException(MgErr.Invoice_TempInvoice_InActive, "Thiếu TInvoiceCode.");

            var existing = await Db.InvoiceTempInvoices.FirstOrDefaultAsync(x => x.TInvoiceCode == code)
                ?? throw new MgBizException(MgErr.Invoice_TempInvoice_NotFound, $"Không tìm thấy mẫu '{code}'.");
            if (existing.TInvoiceStatus != "ISSUED" || existing.FlagActive != "1")
                throw new MgBizException(MgErr.Invoice_TempInvoice_StatusNotMatched, $"Chỉ được ngưng sử dụng mẫu khi đang ISSUED & Active (hiện tại: '{existing.TInvoiceStatus}').");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            existing.FlagActive = "0";
            existing.InActiveDTimeUTC = now; existing.InActiveBy = actor;
            existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Invoice_TempInvoice { c_K_DT_Sys = BuildSysInfo(tid), Lst_Invoice_TempInvoice = new List<InvoiceTempInvoice> { existing } });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_TempInvoice(), CtrlName, nameof(WA_Invoice_TempInvoice_InActive), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Invoice_TempInvoice_Cancel(MgRQ_Invoice_TempInvoice? objRQ_Invoice_TempInvoice)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_TempInvoice);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var code = rq.Invoice_TempInvoice?.TInvoiceCode?.Trim() ?? rq.tInvoiceCode?.Trim();
            if (string.IsNullOrWhiteSpace(code))
                throw new MgBizException(MgErr.Invoice_TempInvoice_StatusNotMatched, "Thiếu TInvoiceCode.");

            var existing = await Db.InvoiceTempInvoices.FirstOrDefaultAsync(x => x.TInvoiceCode == code)
                ?? throw new MgBizException(MgErr.Invoice_TempInvoice_NotFound, $"Không tìm thấy mẫu '{code}'.");
            if (existing.TInvoiceStatus != "ISSUED" || existing.FlagActive != "1")
                throw new MgBizException(MgErr.Invoice_TempInvoice_StatusNotMatched, $"Chỉ được hủy thông báo phát hành mẫu khi đang ISSUED & Active (hiện tại: '{existing.TInvoiceStatus}').");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            existing.TInvoiceStatus = "CANCEL";
            existing.QtyCancel = Math.Max(0, existing.EndInvoiceNo - existing.QtyUsed);
            existing.FlagActive = "0";
            existing.LUDTimeUTC = now; existing.LUBy = actor;
            if (!string.IsNullOrWhiteSpace(rq.Invoice_TempInvoice?.Remark)) existing.Remark = rq.Invoice_TempInvoice.Remark;
            existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Invoice_TempInvoice { c_K_DT_Sys = BuildSysInfo(tid), Lst_Invoice_TempInvoice = new List<InvoiceTempInvoice> { existing } });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_TempInvoice(), CtrlName, nameof(WA_Invoice_TempInvoice_Cancel), tid); }
    }
}
