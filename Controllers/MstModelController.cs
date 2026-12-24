using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MstModelController &amp; OS_PrdCenter_MstModelController — Danh mục Dòng sản phẩm (Mst_Model).
/// </summary>
[Authorize(Policy = "ApiMutation")]
public class MstModelController : MgApiControllerBase
{
    private const string CtrlName = "MstModel";
    public MstModelController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpPost]
    [HttpPost("/OS_PrdCenter_MstModel/WA_OS_PrdCenter_Mst_Model_Get")]
    [HttpGet("/api/v1/mobile-catalog/models")]
    public async Task<IActionResult> WA_Mst_Model_Get(MgRQ_Mst_Model? objRQ_Mst_Model = null)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Model);
        var tid = GetNextTId();
        try
        {
            if (HttpContext?.Request?.Method == "POST")
                CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);

            var q = Db.MstModels.AsNoTracking().AsQueryable();
            var code = !string.IsNullOrWhiteSpace(rq.modelCode) ? rq.modelCode.Trim() : rq.Mst_Model?.ModelCode?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.ModelCode == code);
            var brand = !string.IsNullOrWhiteSpace(rq.brandCode) ? rq.brandCode.Trim() : rq.Mst_Model?.BrandCode?.Trim();
            if (!string.IsNullOrWhiteSpace(brand)) q = q.Where(x => x.BrandCode == brand);
            if (!string.IsNullOrWhiteSpace(rq.Mst_Model?.FlagActive)) q = q.Where(x => x.FlagActive == rq.Mst_Model.FlagActive.Trim());
            if (!string.IsNullOrWhiteSpace(rq.modelKeyword))
            {
                var pat = Wave12Helper.EscapeLikePattern(rq.modelKeyword);
                q = q.Where(x => EF.Functions.Like(x.ModelCode, pat, "\\") || EF.Functions.Like(x.ModelName, pat, "\\"));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.ModelCode).Skip(start).Take(count).AsNoTracking().ToListAsync();

            return ServiceSuccess(new MgRT_Mst_Model
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_Model = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Model(), CtrlName, nameof(WA_Mst_Model_Get), tid); }
    }

    [HttpPost]
    [HttpPost("/OS_PrdCenter_MstModel/WA_OS_PrdCenter_Mst_Model_Create")]
    [HttpPost("/api/v1/mobile-catalog/models")]
    public async Task<IActionResult> WA_Mst_Model_Create([FromBody] MgRQ_Mst_Model? objRQ_Mst_Model)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Model);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstModel>();
            if (rq.Mst_Model != null) items.Add(rq.Mst_Model);
            if (rq.Lst_Mst_Model != null) items.AddRange(rq.Lst_Mst_Model);
            if (items.Count == 0) throw new MgBizException(MgErrW13.Mst_Model_Create, "Thiếu dữ liệu Mst_Model.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var created = new List<MstModel>();

            foreach (var it in items)
            {
                var code = it.ModelCode?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(it.ModelName))
                    throw new MgBizException(MgErrW13.Mst_Model_Create, "ModelCode và ModelName là bắt buộc.");
                if (await Db.MstModels.AnyAsync(x => x.ModelCode == code))
                    throw new MgBizException(MgErrW13.Mst_Model_Exist, $"Model '{code}' đã tồn tại.");

                it.Id = 0;
                it.ModelCode = code;
                it.ModelName = it.ModelName.Trim();
                it.OrgID = string.IsNullOrWhiteSpace(it.OrgID) ? orgId : it.OrgID.Trim();
                it.NetworkID = string.IsNullOrWhiteSpace(it.NetworkID) ? netId : it.NetworkID.Trim();
                if (string.IsNullOrWhiteSpace(it.NetworkModelCode)) it.NetworkModelCode = code;
                it.FlagActive = string.IsNullOrWhiteSpace(it.FlagActive) ? "1" : it.FlagActive.Trim();
                it.LogLUDTimeUTC = now;
                it.LogLUBy = actor;
                Db.MstModels.Add(it);
                created.Add(it);
            }
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Mst_Model
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = created.Count, MyTotal = created.Count },
                Lst_Mst_Model = created
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Model(), CtrlName, nameof(WA_Mst_Model_Create), tid); }
    }

    [HttpPost]
    [HttpPost("/OS_PrdCenter_MstModel/WA_OS_PrdCenter_Mst_Model_Update")]
    [HttpPut("/api/v1/mobile-catalog/models")]
    public async Task<IActionResult> WA_Mst_Model_Update([FromBody] MgRQ_Mst_Model? objRQ_Mst_Model)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Model);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstModel>();
            if (rq.Mst_Model != null) items.Add(rq.Mst_Model);
            if (rq.Lst_Mst_Model != null) items.AddRange(rq.Lst_Mst_Model);
            if (items.Count == 0) throw new MgBizException(MgErrW13.Mst_Model_Update, "Thiếu dữ liệu cập nhật Mst_Model.");

            var cols = Wave12Helper.ParseColsSet(rq.Ft_Cols_Upd);
            var hasCols = cols.Count > 0;
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<MstModel>();

            foreach (var it in items)
            {
                var code = it.ModelCode?.Trim() ?? "";
                var existing = await Db.MstModels.FirstOrDefaultAsync(x => x.ModelCode == code)
                    ?? throw new MgBizException(MgErrW13.Mst_Model_NotFound, $"Không tìm thấy Model '{code}'.");

                if ((!hasCols || Wave12Helper.HasCol(cols, "Mst_Model.ModelName")) && !string.IsNullOrWhiteSpace(it.ModelName))
                    existing.ModelName = it.ModelName.Trim();
                if ((!hasCols || Wave12Helper.HasCol(cols, "Mst_Model.BrandCode")) && !string.IsNullOrWhiteSpace(it.BrandCode))
                    existing.BrandCode = it.BrandCode.Trim();
                if ((!hasCols || Wave12Helper.HasCol(cols, "Mst_Model.Remark")) && it.Remark != null)
                    existing.Remark = it.Remark.Trim();
                if (Wave12Helper.HasCol(cols, "Mst_Model.MediaUrls"))
                    existing.MediaUrls = (it.MediaUrls ?? "").Trim();
                if ((!hasCols || Wave12Helper.HasCol(cols, "Mst_Model.FlagActive")) && !string.IsNullOrWhiteSpace(it.FlagActive))
                    existing.FlagActive = it.FlagActive.Trim();

                existing.LogLUDTimeUTC = now;
                existing.LogLUBy = actor;
                updated.Add(existing);
            }
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Mst_Model
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = updated.Count, MyTotal = updated.Count },
                Lst_Mst_Model = updated
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Model(), CtrlName, nameof(WA_Mst_Model_Update), tid); }
    }

    [HttpPost]
    [HttpPost("/OS_PrdCenter_MstModel/WA_OS_PrdCenter_Mst_Model_Delete")]
    public async Task<IActionResult> WA_Mst_Model_Delete([FromBody] MgRQ_Mst_Model? objRQ_Mst_Model)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Model);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var code = (rq.Mst_Model?.ModelCode ?? rq.modelCode)?.Trim() ?? "";
            var existing = await Db.MstModels.FirstOrDefaultAsync(x => x.ModelCode == code)
                ?? throw new MgBizException(MgErrW13.Mst_Model_NotFound, $"Không tìm thấy Model '{code}'.");

            Db.MstModels.Remove(existing);
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Mst_Model
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_Mst_Model = [existing]
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Model(), CtrlName, nameof(WA_Mst_Model_Delete), tid); }
    }
}
