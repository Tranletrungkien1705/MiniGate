using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 InvoiceTempCustomFieldController.cs (4 POST actions) — Trường tùy biến theo Mẫu hóa đơn.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/InvoiceTempCustomFieldController.cs
/// </summary>
public class InvoiceTempCustomFieldController : MgApiControllerBase
{
    private const string CtrlName = "InvoiceTempCustomField";

    public InvoiceTempCustomFieldController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive)
    {
        var qry = Db.InvoiceTempCustomFields.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.TInvoiceCode, kw) || EF.Functions.Like(x.DBFieldName, kw) || EF.Functions.Like(x.DisplayName, kw));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
            qry = qry.Where(x => x.FlagActive == flagActive.Trim());

        ViewBag.Q = q ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.Items = await qry.OrderBy(x => x.TInvoiceCode).ThenBy(x => x.DBFieldName).Take(100).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_Invoice_TempCustomField_Get(MgRQ_Invoice_TempCustomField? objRQ_Invoice_TempCustomField)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_TempCustomField);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvoiceTempCustomFields.AsNoTracking().AsQueryable();
            var tCode = rq.Invoice_TempCustomField?.TInvoiceCode?.Trim();
            if (!string.IsNullOrWhiteSpace(tCode)) q = q.Where(x => x.TInvoiceCode == tCode);
            var dbField = rq.Invoice_TempCustomField?.DBFieldName?.Trim();
            if (!string.IsNullOrWhiteSpace(dbField)) q = q.Where(x => x.DBFieldName == dbField);
            var disp = rq.Invoice_TempCustomField?.DisplayName?.Trim();
            if (!string.IsNullOrWhiteSpace(disp)) q = q.Where(x => EF.Functions.Like(x.DisplayName, $"%{disp}%"));
            var flag = rq.Invoice_TempCustomField?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag)) q = q.Where(x => x.FlagActive == flag);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.TInvoiceCode).ThenBy(x => x.DBFieldName).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_Invoice_TempCustomField
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Invoice_TempCustomField = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_TempCustomField(), CtrlName, nameof(WA_Invoice_TempCustomField_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Invoice_TempCustomField_Create(MgRQ_Invoice_TempCustomField? objRQ_Invoice_TempCustomField)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_TempCustomField);
        var (_, netId, _, _) = ExtractHeaders();
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<InvoiceTempCustomField>();
            if (rq.Invoice_TempCustomField != null) items.Add(rq.Invoice_TempCustomField);
            if (rq.Lst_Invoice_TempCustomField != null) items.AddRange(rq.Lst_Invoice_TempCustomField);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Invoice_TempCustomField_Create, "Thiếu dữ liệu Invoice_TempCustomField.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var created = new List<InvoiceTempCustomField>();

            foreach (var it in items)
            {
                var tCode = it.TInvoiceCode?.Trim() ?? "";
                var dbField = it.DBFieldName?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(tCode) || string.IsNullOrWhiteSpace(dbField))
                    throw new MgBizException(MgErr.Invoice_TempCustomField_Create, "Thiếu TInvoiceCode hoặc DBFieldName.");

                if (await Db.InvoiceTempCustomFields.AnyAsync(x => x.TInvoiceCode == tCode && x.DBFieldName == dbField))
                    throw new MgBizException(MgErr.Invoice_TempCustomField_Exist, $"Trường mẫu '{tCode}.{dbField}' đã tồn tại.");

                it.Id = 0;
                it.TInvoiceCode = tCode;
                it.DBFieldName = dbField;
                if (string.IsNullOrWhiteSpace(it.NetworkID)) it.NetworkID = string.IsNullOrWhiteSpace(rq.NetworkID) ? netId : rq.NetworkID.Trim();
                if (string.IsNullOrWhiteSpace(it.TCFType)) it.TCFType = "INVOICE";
                if (string.IsNullOrWhiteSpace(it.DBPhysicalType)) it.DBPhysicalType = "NVARCHAR";
                if (string.IsNullOrWhiteSpace(it.FlagActive)) it.FlagActive = "1";
                it.LogLUDTimeUTC = now;
                it.LogLUBy = actor;
                Db.InvoiceTempCustomFields.Add(it);
                created.Add(it);
            }
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Invoice_TempCustomField
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = created.Count, MyTotal = created.Count },
                Lst_Invoice_TempCustomField = created
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_TempCustomField(), CtrlName, nameof(WA_Invoice_TempCustomField_Create), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Invoice_TempCustomField_Update(MgRQ_Invoice_TempCustomField? objRQ_Invoice_TempCustomField)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_TempCustomField);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<InvoiceTempCustomField>();
            if (rq.Invoice_TempCustomField != null) items.Add(rq.Invoice_TempCustomField);
            if (rq.Lst_Invoice_TempCustomField != null) items.AddRange(rq.Lst_Invoice_TempCustomField);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Invoice_TempCustomField_Update, "Thiếu dữ liệu cập nhật Invoice_TempCustomField.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<InvoiceTempCustomField>();

            foreach (var it in items)
            {
                var tCode = it.TInvoiceCode?.Trim() ?? "";
                var dbField = it.DBFieldName?.Trim() ?? "";
                var existing = await Db.InvoiceTempCustomFields.FirstOrDefaultAsync(x => x.TInvoiceCode == tCode && x.DBFieldName == dbField)
                    ?? throw new MgBizException(MgErr.Invoice_TempCustomField_NotFound, $"Không tìm thấy trường mẫu '{tCode}.{dbField}'.");

                if (!string.IsNullOrWhiteSpace(it.TCFType)) existing.TCFType = it.TCFType.Trim();
                if (!string.IsNullOrWhiteSpace(it.DisplayName)) existing.DisplayName = it.DisplayName.Trim();
                if (!string.IsNullOrWhiteSpace(it.DBPhysicalType)) existing.DBPhysicalType = it.DBPhysicalType.Trim();
                if (!string.IsNullOrWhiteSpace(it.FlagActive)) existing.FlagActive = it.FlagActive.Trim();
                if (!string.IsNullOrWhiteSpace(it.NetworkID)) existing.NetworkID = it.NetworkID.Trim();
                existing.LogLUDTimeUTC = now;
                existing.LogLUBy = actor;
                updated.Add(existing);
            }
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Invoice_TempCustomField
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = updated.Count, MyTotal = updated.Count },
                Lst_Invoice_TempCustomField = updated
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_TempCustomField(), CtrlName, nameof(WA_Invoice_TempCustomField_Update), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Invoice_TempCustomField_Delete(MgRQ_Invoice_TempCustomField? objRQ_Invoice_TempCustomField)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_TempCustomField);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<InvoiceTempCustomField>();
            if (rq.Invoice_TempCustomField != null) items.Add(rq.Invoice_TempCustomField);
            if (rq.Lst_Invoice_TempCustomField != null) items.AddRange(rq.Lst_Invoice_TempCustomField);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Invoice_TempCustomField_Delete, "Thiếu thông tin Invoice_TempCustomField cần xóa.");

            var removed = new List<InvoiceTempCustomField>();
            foreach (var it in items)
            {
                var tCode = it.TInvoiceCode?.Trim() ?? "";
                var dbField = it.DBFieldName?.Trim() ?? "";
                var target = await Db.InvoiceTempCustomFields.FirstOrDefaultAsync(x => x.TInvoiceCode == tCode && x.DBFieldName == dbField)
                    ?? throw new MgBizException(MgErr.Invoice_TempCustomField_NotFound, $"Không tìm thấy trường mẫu '{tCode}.{dbField}'.");
                Db.InvoiceTempCustomFields.Remove(target);
                removed.Add(target);
            }
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Invoice_TempCustomField
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = removed.Count, MyTotal = removed.Count },
                Lst_Invoice_TempCustomField = removed
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_TempCustomField(), CtrlName, nameof(WA_Invoice_TempCustomField_Delete), tid); }
    }
}
