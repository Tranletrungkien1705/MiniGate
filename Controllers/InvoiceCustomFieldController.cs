using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 InvoiceCustomFieldController.cs (4 POST actions) — Danh mục trường tùy biến phần đầu hóa đơn.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/InvoiceCustomFieldController.cs
/// </summary>
public class InvoiceCustomFieldController : MgApiControllerBase
{
    private const string CtrlName = "InvoiceCustomField";

    public InvoiceCustomFieldController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive)
    {
        var qry = Db.InvoiceCustomFields.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.InvoiceCustomFieldCode, kw) || EF.Functions.Like(x.InvoiceCustomFieldName, kw));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
            qry = qry.Where(x => x.FlagActive == flagActive.Trim());

        ViewBag.Q = q ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.Items = await qry.OrderBy(x => x.InvoiceCustomFieldCode).Take(100).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_Invoice_CustomField_Get(MgRQ_Invoice_CustomField? objRQ_Invoice_CustomField)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_CustomField);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvoiceCustomFields.AsNoTracking().AsQueryable();
            var code = rq.Invoice_CustomField?.InvoiceCustomFieldCode?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.InvoiceCustomFieldCode == code);
            var name = rq.Invoice_CustomField?.InvoiceCustomFieldName?.Trim();
            if (!string.IsNullOrWhiteSpace(name)) q = q.Where(x => EF.Functions.Like(x.InvoiceCustomFieldName, $"%{name}%"));
            var org = rq.Invoice_CustomField?.OrgID?.Trim();
            if (!string.IsNullOrWhiteSpace(org)) q = q.Where(x => x.OrgID == org);
            var flag = rq.Invoice_CustomField?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag)) q = q.Where(x => x.FlagActive == flag);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.InvoiceCustomFieldCode).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_Invoice_CustomField
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Invoice_CustomField = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_CustomField(), CtrlName, nameof(WA_Invoice_CustomField_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Invoice_CustomField_Create(MgRQ_Invoice_CustomField? objRQ_Invoice_CustomField)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_CustomField);
        var (_, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<InvoiceCustomField>();
            if (rq.Invoice_CustomField != null) items.Add(rq.Invoice_CustomField);
            if (rq.Lst_Invoice_CustomField != null) items.AddRange(rq.Lst_Invoice_CustomField);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Invoice_CustomField_Create, "Thiếu dữ liệu Invoice_CustomField.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var created = new List<InvoiceCustomField>();

            foreach (var it in items)
            {
                var code = it.InvoiceCustomFieldCode?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(code))
                    throw new MgBizException(MgErr.Invoice_CustomField_InvalidCode, "Thiếu mã InvoiceCustomFieldCode.");

                if (await Db.InvoiceCustomFields.AnyAsync(x => x.InvoiceCustomFieldCode == code))
                    throw new MgBizException(MgErr.Invoice_CustomField_Exist, $"Trường tùy biến '{code}' đã tồn tại.");

                it.Id = 0;
                it.InvoiceCustomFieldCode = code;
                if (string.IsNullOrWhiteSpace(it.OrgID)) it.OrgID = string.IsNullOrWhiteSpace(rq.OrgID) ? orgId : rq.OrgID.Trim();
                if (string.IsNullOrWhiteSpace(it.NetworkID)) it.NetworkID = string.IsNullOrWhiteSpace(rq.NetworkID) ? netId : rq.NetworkID.Trim();
                if (string.IsNullOrWhiteSpace(it.DBPhysicalType)) it.DBPhysicalType = "NVARCHAR";
                if (string.IsNullOrWhiteSpace(it.FlagActive)) it.FlagActive = "1";
                it.LogLUDTimeUTC = now;
                it.LogLUBy = actor;
                Db.InvoiceCustomFields.Add(it);
                created.Add(it);
            }
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Invoice_CustomField
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = created.Count, MyTotal = created.Count },
                Lst_Invoice_CustomField = created
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_CustomField(), CtrlName, nameof(WA_Invoice_CustomField_Create), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Invoice_CustomField_Update(MgRQ_Invoice_CustomField? objRQ_Invoice_CustomField)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_CustomField);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<InvoiceCustomField>();
            if (rq.Invoice_CustomField != null) items.Add(rq.Invoice_CustomField);
            if (rq.Lst_Invoice_CustomField != null) items.AddRange(rq.Lst_Invoice_CustomField);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Invoice_CustomField_Update, "Thiếu dữ liệu cập nhật Invoice_CustomField.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<InvoiceCustomField>();

            foreach (var it in items)
            {
                var code = it.InvoiceCustomFieldCode?.Trim() ?? "";
                var existing = await Db.InvoiceCustomFields.FirstOrDefaultAsync(x => x.InvoiceCustomFieldCode == code)
                    ?? throw new MgBizException(MgErr.Invoice_CustomField_NotFound, $"Không tìm thấy trường tùy biến '{code}'.");

                // Partial update anti-wipe: giữ nguyên giá trị cũ nếu payload bỏ trống
                if (!string.IsNullOrWhiteSpace(it.InvoiceCustomFieldName)) existing.InvoiceCustomFieldName = it.InvoiceCustomFieldName.Trim();
                if (!string.IsNullOrWhiteSpace(it.DBPhysicalType)) existing.DBPhysicalType = it.DBPhysicalType.Trim();
                if (!string.IsNullOrWhiteSpace(it.FlagActive)) existing.FlagActive = it.FlagActive.Trim();
                if (!string.IsNullOrWhiteSpace(it.OrgID)) existing.OrgID = it.OrgID.Trim();
                if (!string.IsNullOrWhiteSpace(it.NetworkID)) existing.NetworkID = it.NetworkID.Trim();
                existing.LogLUDTimeUTC = now;
                existing.LogLUBy = actor;
                updated.Add(existing);
            }
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Invoice_CustomField
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = updated.Count, MyTotal = updated.Count },
                Lst_Invoice_CustomField = updated
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_CustomField(), CtrlName, nameof(WA_Invoice_CustomField_Update), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Invoice_CustomField_Delete(MgRQ_Invoice_CustomField? objRQ_Invoice_CustomField)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Invoice_CustomField);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var codes = new List<string>();
            if (!string.IsNullOrWhiteSpace(rq.Invoice_CustomField?.InvoiceCustomFieldCode))
                codes.Add(rq.Invoice_CustomField.InvoiceCustomFieldCode.Trim());
            if (rq.Lst_Invoice_CustomField != null)
                codes.AddRange(rq.Lst_Invoice_CustomField.Where(x => !string.IsNullOrWhiteSpace(x.InvoiceCustomFieldCode)).Select(x => x.InvoiceCustomFieldCode.Trim()));
            codes = codes.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (codes.Count == 0)
                throw new MgBizException(MgErr.Invoice_CustomField_Delete, "Thiếu mã InvoiceCustomFieldCode để xóa.");

            var targets = await Db.InvoiceCustomFields.Where(x => codes.Contains(x.InvoiceCustomFieldCode)).ToListAsync();
            if (targets.Count == 0)
                throw new MgBizException(MgErr.Invoice_CustomField_NotFound, "Không tìm thấy trường tùy biến cần xóa.");

            Db.InvoiceCustomFields.RemoveRange(targets);
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Invoice_CustomField
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = targets.Count, MyTotal = targets.Count },
                Lst_Invoice_CustomField = targets
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_CustomField(), CtrlName, nameof(WA_Invoice_CustomField_Delete), tid); }
    }
}
