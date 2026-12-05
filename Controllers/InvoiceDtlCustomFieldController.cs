using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 InvoiceDtlCustomFieldController.cs (4 POST actions) — Danh mục trường tùy biến chi tiết hóa đơn.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/InvoiceDtlCustomFieldController.cs
/// </summary>
public class InvoiceDtlCustomFieldController : MgApiControllerBase
{
    private const string CtrlName = "InvoiceDtlCustomField";

    public InvoiceDtlCustomFieldController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive)
    {
        var qry = Db.InvoiceDtlCustomFields.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.InvoiceDtlCustomFieldCode, kw) || EF.Functions.Like(x.InvoiceDtlCustomFieldName, kw));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
            qry = qry.Where(x => x.FlagActive == flagActive.Trim());

        ViewBag.Q = q ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.Items = await qry.OrderBy(x => x.InvoiceDtlCustomFieldCode).Take(100).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_Invoice_DtlCustomField_Get(MgRQ_Invoice_DtlCustomField? objRQ_Invoice_DtlCustomField)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_DtlCustomField);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvoiceDtlCustomFields.AsNoTracking().AsQueryable();
            var code = rq.Invoice_DtlCustomField?.InvoiceDtlCustomFieldCode?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.InvoiceDtlCustomFieldCode == code);
            var name = rq.Invoice_DtlCustomField?.InvoiceDtlCustomFieldName?.Trim();
            if (!string.IsNullOrWhiteSpace(name)) q = q.Where(x => EF.Functions.Like(x.InvoiceDtlCustomFieldName, $"%{name}%"));
            var flag = rq.Invoice_DtlCustomField?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag)) q = q.Where(x => x.FlagActive == flag);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.InvoiceDtlCustomFieldCode).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_Invoice_DtlCustomField
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Invoice_DtlCustomField = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_DtlCustomField(), CtrlName, nameof(WA_Invoice_DtlCustomField_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Invoice_DtlCustomField_Create(MgRQ_Invoice_DtlCustomField? objRQ_Invoice_DtlCustomField)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_DtlCustomField);
        var (_, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<InvoiceDtlCustomField>();
            if (rq.Invoice_DtlCustomField != null) items.Add(rq.Invoice_DtlCustomField);
            if (rq.Lst_Invoice_DtlCustomField != null) items.AddRange(rq.Lst_Invoice_DtlCustomField);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Invoice_DtlCustomField_Create, "Thiếu dữ liệu Invoice_DtlCustomField.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var created = new List<InvoiceDtlCustomField>();

            foreach (var it in items)
            {
                var code = it.InvoiceDtlCustomFieldCode?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(code))
                    throw new MgBizException(MgErr.Invoice_DtlCustomField_InvalidCode, "Thiếu mã InvoiceDtlCustomFieldCode.");

                if (await Db.InvoiceDtlCustomFields.AnyAsync(x => x.InvoiceDtlCustomFieldCode == code))
                    throw new MgBizException(MgErr.Invoice_DtlCustomField_Exist, $"Trường chi tiết '{code}' đã tồn tại.");

                it.Id = 0;
                it.InvoiceDtlCustomFieldCode = code;
                if (string.IsNullOrWhiteSpace(it.OrgID)) it.OrgID = string.IsNullOrWhiteSpace(rq.OrgID) ? orgId : rq.OrgID.Trim();
                if (string.IsNullOrWhiteSpace(it.NetworkID)) it.NetworkID = string.IsNullOrWhiteSpace(rq.NetworkID) ? netId : rq.NetworkID.Trim();
                if (string.IsNullOrWhiteSpace(it.DBPhysicalType)) it.DBPhysicalType = "NVARCHAR";
                if (string.IsNullOrWhiteSpace(it.FlagActive)) it.FlagActive = "1";
                it.LogLUDTimeUTC = now;
                it.LogLUBy = actor;
                Db.InvoiceDtlCustomFields.Add(it);
                created.Add(it);
            }
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Invoice_DtlCustomField
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = created.Count, MyTotal = created.Count },
                Lst_Invoice_DtlCustomField = created
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_DtlCustomField(), CtrlName, nameof(WA_Invoice_DtlCustomField_Create), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Invoice_DtlCustomField_Update(MgRQ_Invoice_DtlCustomField? objRQ_Invoice_DtlCustomField)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_DtlCustomField);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<InvoiceDtlCustomField>();
            if (rq.Invoice_DtlCustomField != null) items.Add(rq.Invoice_DtlCustomField);
            if (rq.Lst_Invoice_DtlCustomField != null) items.AddRange(rq.Lst_Invoice_DtlCustomField);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Invoice_DtlCustomField_Update, "Thiếu dữ liệu cập nhật Invoice_DtlCustomField.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<InvoiceDtlCustomField>();

            foreach (var it in items)
            {
                var code = it.InvoiceDtlCustomFieldCode?.Trim() ?? "";
                var existing = await Db.InvoiceDtlCustomFields.FirstOrDefaultAsync(x => x.InvoiceDtlCustomFieldCode == code)
                    ?? throw new MgBizException(MgErr.Invoice_DtlCustomField_NotFound, $"Không tìm thấy trường chi tiết '{code}'.");

                if (!string.IsNullOrWhiteSpace(it.InvoiceDtlCustomFieldName)) existing.InvoiceDtlCustomFieldName = it.InvoiceDtlCustomFieldName.Trim();
                if (!string.IsNullOrWhiteSpace(it.DBPhysicalType)) existing.DBPhysicalType = it.DBPhysicalType.Trim();
                if (!string.IsNullOrWhiteSpace(it.FlagActive)) existing.FlagActive = it.FlagActive.Trim();
                if (!string.IsNullOrWhiteSpace(it.OrgID)) existing.OrgID = it.OrgID.Trim();
                if (!string.IsNullOrWhiteSpace(it.NetworkID)) existing.NetworkID = it.NetworkID.Trim();
                existing.LogLUDTimeUTC = now;
                existing.LogLUBy = actor;
                updated.Add(existing);
            }
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Invoice_DtlCustomField
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = updated.Count, MyTotal = updated.Count },
                Lst_Invoice_DtlCustomField = updated
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_DtlCustomField(), CtrlName, nameof(WA_Invoice_DtlCustomField_Update), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Invoice_DtlCustomField_Delete(MgRQ_Invoice_DtlCustomField? objRQ_Invoice_DtlCustomField)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_DtlCustomField);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var codes = new List<string>();
            if (!string.IsNullOrWhiteSpace(rq.Invoice_DtlCustomField?.InvoiceDtlCustomFieldCode))
                codes.Add(rq.Invoice_DtlCustomField.InvoiceDtlCustomFieldCode.Trim());
            if (rq.Lst_Invoice_DtlCustomField != null)
                codes.AddRange(rq.Lst_Invoice_DtlCustomField.Where(x => !string.IsNullOrWhiteSpace(x.InvoiceDtlCustomFieldCode)).Select(x => x.InvoiceDtlCustomFieldCode.Trim()));
            codes = codes.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (codes.Count == 0)
                throw new MgBizException(MgErr.Invoice_DtlCustomField_Delete, "Thiếu mã InvoiceDtlCustomFieldCode để xóa.");

            var targets = await Db.InvoiceDtlCustomFields.Where(x => codes.Contains(x.InvoiceDtlCustomFieldCode)).ToListAsync();
            if (targets.Count == 0)
                throw new MgBizException(MgErr.Invoice_DtlCustomField_NotFound, "Không tìm thấy trường chi tiết cần xóa.");

            Db.InvoiceDtlCustomFields.RemoveRange(targets);
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Invoice_DtlCustomField
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = targets.Count, MyTotal = targets.Count },
                Lst_Invoice_DtlCustomField = targets
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_DtlCustomField(), CtrlName, nameof(WA_Invoice_DtlCustomField_Delete), tid); }
    }
}
