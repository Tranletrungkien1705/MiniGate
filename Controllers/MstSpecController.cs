using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MstSpecController &amp; OS_PrdCenter_MstSpecController — Danh mục Đặc tả hàng hóa (Mst_Spec).
/// Đủ 6 actions: Get, Add, Upd, Del, Exist_Active_Get, CheckListDB.
/// </summary>
[Authorize(Policy = "ApiMutation")]
public class MstSpecController : MgApiControllerBase
{
    private const string CtrlName = "MstSpec";
    public MstSpecController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpPost]
    [HttpPost("/OS_PrdCenter_MstSpec/WA_OS_PrdCenter_Mst_Spec_Get")]
    [HttpGet("/api/v1/mobile-catalog/specs")]
    public async Task<IActionResult> WA_Mst_Spec_Get(MgRQ_Mst_Spec? objRQ_Mst_Spec = null)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Spec);
        var tid = GetNextTId();
        try
        {
            if (HttpContext?.Request?.Method == "POST")
                CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);

            var q = Db.MstSpecs.AsNoTracking().AsQueryable();
            var code = !string.IsNullOrWhiteSpace(rq.specCode) ? rq.specCode.Trim() : rq.Mst_Spec?.SpecCode?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.SpecCode == code);
            var model = !string.IsNullOrWhiteSpace(rq.modelCode) ? rq.modelCode.Trim() : rq.Mst_Spec?.ModelCode?.Trim();
            if (!string.IsNullOrWhiteSpace(model)) q = q.Where(x => x.ModelCode == model);
            var active = !string.IsNullOrWhiteSpace(rq.flagActive) ? rq.flagActive.Trim() : rq.Mst_Spec?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(active)) q = q.Where(x => x.FlagActive == active);
            if (!string.IsNullOrWhiteSpace(rq.specKeyword))
            {
                var pat = Wave12Helper.EscapeLikePattern(rq.specKeyword);
                q = q.Where(x => EF.Functions.Like(x.SpecCode, pat, "\\") || EF.Functions.Like(x.SpecName, pat, "\\") || EF.Functions.Like(x.SpecDesc, pat, "\\"));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.SpecCode).Skip(start).Take(count).AsNoTracking().ToListAsync();

            return ServiceSuccess(new MgRT_Mst_Spec
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_Spec = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Spec(), CtrlName, nameof(WA_Mst_Spec_Get), tid); }
    }

    [HttpPost]
    [HttpPost("/OS_PrdCenter_MstSpec/WA_OS_PrdCenter_Mst_Spec_Add")]
    [HttpPost("/api/v1/mobile-catalog/specs")]
    public async Task<IActionResult> WA_Mst_Spec_Add([FromBody] MgRQ_Mst_Spec? objRQ_Mst_Spec)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Spec);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstSpec>();
            if (rq.Mst_Spec != null) items.Add(rq.Mst_Spec);
            if (rq.Lst_Mst_Spec != null) items.AddRange(rq.Lst_Mst_Spec);
            if (items.Count == 0) throw new MgBizException(MgErrW13.Mst_Spec_Add, "Thiếu dữ liệu Mst_Spec.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var created = new List<MstSpec>();

            foreach (var it in items)
            {
                var code = it.SpecCode?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(it.SpecName))
                    throw new MgBizException(MgErrW13.Mst_Spec_Add, "SpecCode và SpecName là bắt buộc.");
                if (await Db.MstSpecs.AnyAsync(x => x.SpecCode == code))
                    throw new MgBizException(MgErrW13.Mst_Spec_Exist, $"Đặc tả '{code}' đã tồn tại.");

                it.Id = 0;
                it.SpecCode = code;
                it.SpecName = it.SpecName.Trim();
                it.OrgID = string.IsNullOrWhiteSpace(it.OrgID) ? orgId : it.OrgID.Trim();
                it.NetworkID = string.IsNullOrWhiteSpace(it.NetworkID) ? netId : it.NetworkID.Trim();
                if (string.IsNullOrWhiteSpace(it.NetworkSpecCode)) it.NetworkSpecCode = code;
                it.FlagActive = string.IsNullOrWhiteSpace(it.FlagActive) ? "1" : it.FlagActive.Trim();
                it.FlagExist = "1";
                it.LogLUDTimeUTC = now;
                it.LogLUBy = actor;
                Db.MstSpecs.Add(it);
                created.Add(it);
            }
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Mst_Spec
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = created.Count, MyTotal = created.Count },
                Lst_Mst_Spec = created
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Spec(), CtrlName, nameof(WA_Mst_Spec_Add), tid); }
    }

    [HttpPost]
    [HttpPost("/OS_PrdCenter_MstSpec/WA_OS_PrdCenter_Mst_Spec_Upd")]
    [HttpPut("/api/v1/mobile-catalog/specs")]
    public async Task<IActionResult> WA_Mst_Spec_Upd([FromBody] MgRQ_Mst_Spec? objRQ_Mst_Spec)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Spec);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstSpec>();
            if (rq.Mst_Spec != null) items.Add(rq.Mst_Spec);
            if (rq.Lst_Mst_Spec != null) items.AddRange(rq.Lst_Mst_Spec);
            if (items.Count == 0) throw new MgBizException(MgErrW13.Mst_Spec_Upd, "Thiếu dữ liệu cập nhật Mst_Spec.");

            var cols = Wave12Helper.ParseColsSet(rq.Ft_Cols_Upd);
            var hasCols = cols.Count > 0;
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<MstSpec>();

            foreach (var it in items)
            {
                var code = it.SpecCode?.Trim() ?? "";
                var existing = await Db.MstSpecs.FirstOrDefaultAsync(x => x.SpecCode == code)
                    ?? throw new MgBizException(MgErrW13.Mst_Spec_NotFound, $"Không tìm thấy Spec '{code}'.");

                if ((!hasCols || Wave12Helper.HasCol(cols, "Mst_Spec.SpecName")) && !string.IsNullOrWhiteSpace(it.SpecName))
                    existing.SpecName = it.SpecName.Trim();
                if ((!hasCols || Wave12Helper.HasCol(cols, "Mst_Spec.SpecDesc")) && !string.IsNullOrWhiteSpace(it.SpecDesc))
                    existing.SpecDesc = it.SpecDesc.Trim();
                if ((!hasCols || Wave12Helper.HasCol(cols, "Mst_Spec.ModelCode")) && !string.IsNullOrWhiteSpace(it.ModelCode))
                    existing.ModelCode = it.ModelCode.Trim();
                if ((!hasCols || Wave12Helper.HasCol(cols, "Mst_Spec.Color")) && !string.IsNullOrWhiteSpace(it.Color))
                    existing.Color = it.Color.Trim();
                if ((!hasCols || Wave12Helper.HasCol(cols, "Mst_Spec.FlagActive")) && !string.IsNullOrWhiteSpace(it.FlagActive))
                    existing.FlagActive = it.FlagActive.Trim();
                if ((!hasCols || Wave12Helper.HasCol(cols, "Mst_Spec.Remark")) && it.Remark != null)
                    existing.Remark = it.Remark.Trim();
                if (Wave12Helper.HasCol(cols, "Mst_Spec.MediaUrls"))
                    existing.MediaUrls = (it.MediaUrls ?? "").Trim();

                existing.LogLUDTimeUTC = now;
                existing.LogLUBy = actor;
                updated.Add(existing);
            }
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Mst_Spec
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = updated.Count, MyTotal = updated.Count },
                Lst_Mst_Spec = updated
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Spec(), CtrlName, nameof(WA_Mst_Spec_Upd), tid); }
    }

    [HttpPost]
    [HttpPost("/OS_PrdCenter_MstSpec/WA_OS_PrdCenter_Mst_Spec_Del")]
    public async Task<IActionResult> WA_Mst_Spec_Del([FromBody] MgRQ_Mst_Spec? objRQ_Mst_Spec)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Spec);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var code = (rq.Mst_Spec?.SpecCode ?? rq.specCode)?.Trim() ?? "";
            var existing = await Db.MstSpecs.FirstOrDefaultAsync(x => x.SpecCode == code)
                ?? throw new MgBizException(MgErrW13.Mst_Spec_NotFound, $"Không tìm thấy Spec '{code}'.");

            Db.MstSpecs.Remove(existing);
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Mst_Spec
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_Mst_Spec = [existing]
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Spec(), CtrlName, nameof(WA_Mst_Spec_Del), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Spec_Exist_Active_Get([FromBody] MgRQ_Mst_Spec? objRQ_Mst_Spec)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Spec);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var list = await Db.MstSpecs.AsNoTracking().Where(x => x.FlagActive == "1" && x.FlagExist == "1").OrderBy(x => x.SpecCode).ToListAsync();
            return ServiceSuccess(new MgRT_Mst_Spec
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = list.Count, MyTotal = list.Count },
                Lst_Mst_Spec = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Spec(), CtrlName, nameof(WA_Mst_Spec_Exist_Active_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Spec_CheckListDB([FromBody] MgRQ_Mst_Spec? objRQ_Mst_Spec)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Spec);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var codes = (rq.Lst_Mst_Spec ?? []).Select(x => x.SpecCode.Trim()).Where(s => s.Length > 0).ToList();
            if (!string.IsNullOrWhiteSpace(rq.specCode)) codes.Add(rq.specCode.Trim());
            var list = await Db.MstSpecs.AsNoTracking().Where(x => codes.Contains(x.SpecCode)).ToListAsync();
            return ServiceSuccess(new MgRT_Mst_Spec
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = list.Count, MyTotal = list.Count },
                Lst_Mst_Spec = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Spec(), CtrlName, nameof(WA_Mst_Spec_CheckListDB), tid); }
    }
}
