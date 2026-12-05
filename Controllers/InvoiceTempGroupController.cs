using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 100% InvoiceTempGroupController.cs (8 POST actions) — Nhóm mẫu hóa đơn &amp; trường động (Invoice_TempGroup / RptSv_Invoice_TempGroup).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/InvoiceTempGroupController.cs
/// </summary>
public class InvoiceTempGroupController : MgApiControllerBase
{
    private const string CtrlName = "InvoiceTempGroup";

    public InvoiceTempGroupController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    // ========================================================================
    // Razor Admin UI (/InvoiceTempGroup)
    // ========================================================================
    [HttpGet]
    public async Task<IActionResult> Index(string? q)
    {
        var qry = Db.InvoiceTempGroups.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.InvoiceTGroupCode, kw) || EF.Functions.Like(x.InvoiceTGroupName, kw) || EF.Functions.Like(x.MST, kw));
        }
        ViewBag.Q = q ?? "";
        ViewBag.Groups = await qry.OrderBy(x => x.InvoiceTGroupCode).Take(100).ToListAsync();
        ViewBag.Fields = await Db.InvoiceTempGroupFields.AsNoTracking().OrderBy(x => x.InvoiceTGroupCode).Take(100).ToListAsync();
        return View();
    }

    // ========================================================================
    // 1-4. WA_Invoice_TempGroup_Get / Create / Update / Delete
    // ========================================================================
    [HttpPost] public Task<IActionResult> WA_Invoice_TempGroup_Get(MgRQ_Invoice_TempGroup? rq) => GetCoreAsync(rq, nameof(WA_Invoice_TempGroup_Get));
    [HttpPost] public Task<IActionResult> WA_RptSv_Invoice_TempGroup_Get(MgRQ_Invoice_TempGroup? rq) => GetCoreAsync(rq, nameof(WA_RptSv_Invoice_TempGroup_Get));

    private async Task<IActionResult> GetCoreAsync(MgRQ_Invoice_TempGroup? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.InvoiceTempGroups.AsNoTracking();
            var code = rq.invoiceTGroupCode?.Trim() ?? rq.Invoice_TempGroup?.InvoiceTGroupCode?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.InvoiceTGroupCode == code);
            if (!string.IsNullOrWhiteSpace(rq.mST)) q = q.Where(x => x.MST == rq.mST.Trim());

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.InvoiceTGroupCode).Skip(start).Take(count).ToListAsync();
            var codes = list.Select(x => x.InvoiceTGroupCode).ToList();
            var fields = codes.Count > 0 ? await Db.InvoiceTempGroupFields.AsNoTracking().Where(x => codes.Contains(x.InvoiceTGroupCode)).ToListAsync() : new();

            return ServiceSuccess(new MgRT_Invoice_TempGroup
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Invoice_TempGroup = list,
                Lst_Invoice_TempGroupField = fields
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_TempGroup(), CtrlName, actionName, tid); }
    }

    [HttpPost] public Task<IActionResult> WA_Invoice_TempGroup_Create(MgRQ_Invoice_TempGroup? rq) => CreateCoreAsync(rq, nameof(WA_Invoice_TempGroup_Create), MgErr.Invoice_TempGroup_Create);
    [HttpPost] public Task<IActionResult> WA_RptSv_Invoice_TempGroup_Create(MgRQ_Invoice_TempGroup? rq) => CreateCoreAsync(rq, nameof(WA_RptSv_Invoice_TempGroup_Create), MgErr.RptSv_Invoice_TempGroup_Create);

    private async Task<IActionResult> CreateCoreAsync(MgRQ_Invoice_TempGroup? bound, string actionName, string errCode)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (_, netId, _, _) = ExtractHeaders();
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var g = rq.Invoice_TempGroup ?? throw new MgBizException(errCode, "Thiếu đối tượng Invoice_TempGroup.");
            var code = g.InvoiceTGroupCode?.Trim();
            if (string.IsNullOrWhiteSpace(code))
                throw new MgBizException(errCode, "Thiếu InvoiceTGroupCode.");
            if (await Db.InvoiceTempGroups.AnyAsync(x => x.InvoiceTGroupCode == code))
                throw new MgBizException(MgErr.Invoice_TempGroup_Exist, $"Nhóm mẫu '{code}' đã tồn tại.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            g.Id = 0;
            g.InvoiceTGroupCode = code;
            if (string.IsNullOrWhiteSpace(g.FlagActive)) g.FlagActive = "1";
            if (string.IsNullOrWhiteSpace(g.TTType)) g.TTType = "TT78";
            Db.InvoiceTempGroups.Add(g);

            var fields = new List<InvoiceTempGroupField>();
            if (rq.Lst_Invoice_TempGroupField != null)
            {
                foreach (var f in rq.Lst_Invoice_TempGroupField)
                {
                    f.Id = 0;
                    f.InvoiceTGroupCode = code;
                    if (string.IsNullOrWhiteSpace(f.NetworkID)) f.NetworkID = netId;
                    if (string.IsNullOrWhiteSpace(f.FlagActive)) f.FlagActive = "1";
                    f.LogLUDTimeUTC = now; f.LogLUBy = actor;
                    Db.InvoiceTempGroupFields.Add(f);
                    fields.Add(f);
                }
            }
            await Db.SaveChangesAsync();
            return ServiceSuccess(new MgRT_Invoice_TempGroup
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Lst_Invoice_TempGroup = new List<InvoiceTempGroup> { g },
                Lst_Invoice_TempGroupField = fields
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_TempGroup(), CtrlName, actionName, tid); }
    }

    [HttpPost] public Task<IActionResult> WA_Invoice_TempGroup_Update(MgRQ_Invoice_TempGroup? rq) => UpdateCoreAsync(rq, nameof(WA_Invoice_TempGroup_Update), MgErr.Invoice_TempGroup_Update);
    [HttpPost] public Task<IActionResult> WA_RptSv_Invoice_TempGroup_Update(MgRQ_Invoice_TempGroup? rq) => UpdateCoreAsync(rq, nameof(WA_RptSv_Invoice_TempGroup_Update), MgErr.RptSv_Invoice_TempGroup_Update);

    private async Task<IActionResult> UpdateCoreAsync(MgRQ_Invoice_TempGroup? bound, string actionName, string errCode)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (_, netId, _, _) = ExtractHeaders();
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var g = rq.Invoice_TempGroup ?? throw new MgBizException(errCode, "Thiếu đối tượng Invoice_TempGroup.");
            var code = g.InvoiceTGroupCode?.Trim();
            if (string.IsNullOrWhiteSpace(code))
                throw new MgBizException(errCode, "Thiếu InvoiceTGroupCode.");

            var existing = await Db.InvoiceTempGroups.FirstOrDefaultAsync(x => x.InvoiceTGroupCode == code)
                ?? throw new MgBizException(MgErr.Invoice_TempGroup_NotFound, $"Không tìm thấy nhóm mẫu '{code}'.");

            if (!string.IsNullOrWhiteSpace(g.MST)) existing.MST = g.MST;
            if (!string.IsNullOrWhiteSpace(g.VATType)) existing.VATType = g.VATType;
            if (!string.IsNullOrWhiteSpace(g.InvoiceTGroupName)) existing.InvoiceTGroupName = g.InvoiceTGroupName;
            if (!string.IsNullOrWhiteSpace(g.InvoiceTGroupBody)) existing.InvoiceTGroupBody = g.InvoiceTGroupBody;
            if (!string.IsNullOrWhiteSpace(g.FilePathThumbnail)) existing.FilePathThumbnail = g.FilePathThumbnail;
            if (!string.IsNullOrWhiteSpace(g.Spec_Prd_Type)) existing.Spec_Prd_Type = g.Spec_Prd_Type;
            if (!string.IsNullOrWhiteSpace(g.FlagActive)) existing.FlagActive = g.FlagActive;
            if (!string.IsNullOrWhiteSpace(g.TTType)) existing.TTType = g.TTType;

            if (rq.Lst_Invoice_TempGroupField != null)
            {
                var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
                var now = NowUtcStr();
                var oldFields = await Db.InvoiceTempGroupFields.Where(x => x.InvoiceTGroupCode == code).ToListAsync();
                if (oldFields.Count > 0) Db.InvoiceTempGroupFields.RemoveRange(oldFields);
                foreach (var f in rq.Lst_Invoice_TempGroupField)
                {
                    f.Id = 0;
                    f.InvoiceTGroupCode = code;
                    if (string.IsNullOrWhiteSpace(f.NetworkID)) f.NetworkID = netId;
                    f.LogLUDTimeUTC = now; f.LogLUBy = actor;
                    Db.InvoiceTempGroupFields.Add(f);
                }
            }
            await Db.SaveChangesAsync();
            var fields = await Db.InvoiceTempGroupFields.AsNoTracking().Where(x => x.InvoiceTGroupCode == code).ToListAsync();
            return ServiceSuccess(new MgRT_Invoice_TempGroup
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Lst_Invoice_TempGroup = new List<InvoiceTempGroup> { existing },
                Lst_Invoice_TempGroupField = fields
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_TempGroup(), CtrlName, actionName, tid); }
    }

    [HttpPost] public Task<IActionResult> WA_Invoice_TempGroup_Delete(MgRQ_Invoice_TempGroup? rq) => DeleteCoreAsync(rq, nameof(WA_Invoice_TempGroup_Delete), MgErr.Invoice_TempGroup_Delete);
    [HttpPost] public Task<IActionResult> WA_RptSv_Invoice_TempGroup_Delete(MgRQ_Invoice_TempGroup? rq) => DeleteCoreAsync(rq, nameof(WA_RptSv_Invoice_TempGroup_Delete), MgErr.RptSv_Invoice_TempGroup_Delete);

    private async Task<IActionResult> DeleteCoreAsync(MgRQ_Invoice_TempGroup? bound, string actionName, string errCode)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var code = rq.Invoice_TempGroup?.InvoiceTGroupCode?.Trim() ?? rq.invoiceTGroupCode?.Trim();
            if (string.IsNullOrWhiteSpace(code))
                throw new MgBizException(errCode, "Thiếu InvoiceTGroupCode cần xóa.");

            var existing = await Db.InvoiceTempGroups.FirstOrDefaultAsync(x => x.InvoiceTGroupCode == code)
                ?? throw new MgBizException(MgErr.Invoice_TempGroup_NotFound, $"Không tìm thấy nhóm mẫu '{code}'.");

            var fields = await Db.InvoiceTempGroupFields.Where(x => x.InvoiceTGroupCode == code).ToListAsync();
            if (fields.Count > 0) Db.InvoiceTempGroupFields.RemoveRange(fields);
            Db.InvoiceTempGroups.Remove(existing);
            await Db.SaveChangesAsync();
            return ServiceSuccess(new MgRT_Invoice_TempGroup { c_K_DT_Sys = BuildSysInfo(tid), Lst_Invoice_TempGroup = new List<InvoiceTempGroup> { existing } });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Invoice_TempGroup(), CtrlName, actionName, tid); }
    }
}
