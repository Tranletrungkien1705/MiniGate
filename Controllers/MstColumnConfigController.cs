using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MstColumnConfigController.cs (4 POST actions) — Cấu hình định dạng cột bảng (Mst_ColumnConfig).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/MstColumnConfigController.cs &amp; Master.cs
/// </summary>
public class MstColumnConfigController : MgApiControllerBase
{
    private const string CtrlName = "MstColumnConfig";

    public MstColumnConfigController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive)
    {
        var qry = Db.MstColumnConfigs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.TableName, kw) || EF.Functions.Like(x.ColumnName, kw) || EF.Functions.Like(x.ColumnDesc, kw));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
            qry = qry.Where(x => x.FlagActive == flagActive.Trim());

        ViewBag.Q = q ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.Items = await qry.OrderBy(x => x.TableName).ThenBy(x => x.ColumnName).Take(100).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_ColumnConfig_Get(MgRQ_Mst_ColumnConfig? objRQ_Mst_ColumnConfig)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_ColumnConfig);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstColumnConfigs.AsNoTracking().AsQueryable();
            var tbl = rq.Mst_ColumnConfig?.TableName?.Trim();
            if (!string.IsNullOrWhiteSpace(tbl)) q = q.Where(x => EF.Functions.Like(x.TableName, $"%{tbl}%"));
            var col = rq.Mst_ColumnConfig?.ColumnName?.Trim();
            if (!string.IsNullOrWhiteSpace(col)) q = q.Where(x => EF.Functions.Like(x.ColumnName, $"%{col}%"));
            var flag = rq.Mst_ColumnConfig?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag)) q = q.Where(x => x.FlagActive == flag);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.TableName).ThenBy(x => x.ColumnName).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_Mst_ColumnConfig
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_ColumnConfig = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_ColumnConfig(), CtrlName, nameof(WA_Mst_ColumnConfig_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_ColumnConfig_Create(MgRQ_Mst_ColumnConfig? objRQ_Mst_ColumnConfig)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_ColumnConfig);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstColumnConfig>();
            if (rq.Mst_ColumnConfig != null) items.Add(rq.Mst_ColumnConfig);
            if (rq.Lst_Mst_ColumnConfig != null) items.AddRange(rq.Lst_Mst_ColumnConfig);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Mst_ColumnConfig_Create, "Thiếu dữ liệu Mst_ColumnConfig.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var nextAuto = (await Db.MstColumnConfigs.MaxAsync(x => (long?)x.AutoId) ?? 0) + 1;
            var created = new List<MstColumnConfig>();

            foreach (var it in items)
            {
                var tbl = it.TableName?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(tbl))
                    throw new MgBizException(MgErr.Mst_ColumnConfig_InvalidTableName, "Thiếu TableName.");
                var col = it.ColumnName?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(col))
                    throw new MgBizException(MgErr.Mst_ColumnConfig_InvalidColumnName, "Thiếu ColumnName.");
                if (await Db.MstColumnConfigs.AnyAsync(x => x.TableName == tbl && x.ColumnName == col))
                    throw new MgBizException(MgErr.Mst_ColumnConfig_Exist, $"Cấu hình cột '{tbl}.{col}' đã tồn tại.");

                it.Id = 0;
                it.AutoId = it.AutoId > 0 ? it.AutoId : nextAuto++;
                it.TableName = tbl;
                it.ColumnName = col;
                it.FlagActive = "1";
                it.LogLUDTimeUTC = now;
                it.LogLUBy = actor;
                Db.MstColumnConfigs.Add(it);
                created.Add(it);
            }
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Mst_ColumnConfig
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = created.Count, MyTotal = created.Count },
                Lst_Mst_ColumnConfig = created
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_ColumnConfig(), CtrlName, nameof(WA_Mst_ColumnConfig_Create), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_ColumnConfig_Update(MgRQ_Mst_ColumnConfig? objRQ_Mst_ColumnConfig)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_ColumnConfig);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstColumnConfig>();
            if (rq.Mst_ColumnConfig != null) items.Add(rq.Mst_ColumnConfig);
            if (rq.Lst_Mst_ColumnConfig != null) items.AddRange(rq.Lst_Mst_ColumnConfig);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Mst_ColumnConfig_Update, "Thiếu dữ liệu cập nhật Mst_ColumnConfig.");

            var cols = (rq.Ft_Cols_Upd ?? "").ToUpperInvariant();
            var hasCols = !string.IsNullOrWhiteSpace(cols);
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<MstColumnConfig>();

            foreach (var it in items)
            {
                var tbl = it.TableName?.Trim() ?? "";
                var col = it.ColumnName?.Trim() ?? "";
                var existing = await Db.MstColumnConfigs.FirstOrDefaultAsync(x => x.TableName == tbl && x.ColumnName == col)
                    ?? throw new MgBizException(MgErr.Mst_ColumnConfig_NotFound, $"Không tìm thấy cấu hình cột '{tbl}.{col}'.");

                if (hasCols)
                {
                    if (cols.Contains("MST_COLUMNCONFIG.COLUMNFORMAT")) existing.ColumnFormat = (it.ColumnFormat ?? "").Trim();
                    if (cols.Contains("MST_COLUMNCONFIG.COLUMNDESC")) existing.ColumnDesc = (it.ColumnDesc ?? "").Trim();
                    if (cols.Contains("MST_COLUMNCONFIG.FLAGACTIVE") && !string.IsNullOrWhiteSpace(it.FlagActive))
                        existing.FlagActive = it.FlagActive.Trim();
                }
                else
                {
                    // Partial update anti-wipe
                    if (!string.IsNullOrWhiteSpace(it.ColumnFormat)) existing.ColumnFormat = it.ColumnFormat.Trim();
                    if (!string.IsNullOrWhiteSpace(it.ColumnDesc)) existing.ColumnDesc = it.ColumnDesc.Trim();
                    if (!string.IsNullOrWhiteSpace(it.FlagActive)) existing.FlagActive = it.FlagActive.Trim();
                }
                existing.LogLUDTimeUTC = now;
                existing.LogLUBy = actor;
                updated.Add(existing);
            }
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Mst_ColumnConfig
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = updated.Count, MyTotal = updated.Count },
                Lst_Mst_ColumnConfig = updated
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_ColumnConfig(), CtrlName, nameof(WA_Mst_ColumnConfig_Update), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_ColumnConfig_Delete(MgRQ_Mst_ColumnConfig? objRQ_Mst_ColumnConfig)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_ColumnConfig);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstColumnConfig>();
            if (rq.Mst_ColumnConfig != null) items.Add(rq.Mst_ColumnConfig);
            if (rq.Lst_Mst_ColumnConfig != null) items.AddRange(rq.Lst_Mst_ColumnConfig);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Mst_ColumnConfig_Delete, "Thiếu thông tin TableName/ColumnName để xóa.");

            var deleted = new List<MstColumnConfig>();
            foreach (var it in items)
            {
                var tbl = it.TableName?.Trim() ?? "";
                var col = it.ColumnName?.Trim() ?? "";
                var existing = await Db.MstColumnConfigs.FirstOrDefaultAsync(x => x.TableName == tbl && x.ColumnName == col)
                    ?? throw new MgBizException(MgErr.Mst_ColumnConfig_NotFound, $"Không tìm thấy cấu hình cột '{tbl}.{col}'.");
                Db.MstColumnConfigs.Remove(existing);
                deleted.Add(existing);
            }
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Mst_ColumnConfig
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = deleted.Count, MyTotal = deleted.Count },
                Lst_Mst_ColumnConfig = deleted
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_ColumnConfig(), CtrlName, nameof(WA_Mst_ColumnConfig_Delete), tid); }
    }
}
