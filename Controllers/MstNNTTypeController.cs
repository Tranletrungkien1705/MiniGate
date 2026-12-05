using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MstNNTTypeController.cs (5 POST actions) — Danh mục Loại người nộp thuế (Mst_NNTType).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/MstNNTTypeController.cs &amp; Master.cs
/// </summary>
public class MstNNTTypeController : MgApiControllerBase
{
    private const string CtrlName = "MstNNTType";

    public MstNNTTypeController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.MstNNTTypes.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.NNTType, kw) || EF.Functions.Like(x.NNTTypeName, kw));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
            qry = qry.Where(x => x.FlagActive == flagActive.Trim());

        var total = await qry.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        ViewBag.Q = q ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = total;
        ViewBag.Items = await qry.OrderBy(x => x.NNTType).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View();
    }

    [HttpPost]
    public Task<IActionResult> WA_Mst_NNTType_Get(MgRQ_Mst_NNTType? objRQ_Mst_NNTType)
        => GetNntTypesAsync(objRQ_Mst_NNTType, nameof(WA_Mst_NNTType_Get));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_NNTType_Get(MgRQ_Mst_NNTType? objRQ_Mst_NNTType)
        => GetNntTypesAsync(objRQ_Mst_NNTType, nameof(WA_RptSv_Mst_NNTType_Get));

    private async Task<IActionResult> GetNntTypesAsync(MgRQ_Mst_NNTType? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstNNTTypes.AsNoTracking().AsQueryable();

            var code = rq.Mst_NNTType?.NNTType?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.NNTType == code);
            var name = rq.Mst_NNTType?.NNTTypeName?.Trim();
            if (!string.IsNullOrWhiteSpace(name)) q = q.Where(x => EF.Functions.Like(x.NNTTypeName, $"%{name}%"));
            var flag = rq.Mst_NNTType?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag)) q = q.Where(x => x.FlagActive == flag);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.NNTType).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_Mst_NNTType
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_NNTType = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_NNTType(), CtrlName, actionName, tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_NNTType_Create(MgRQ_Mst_NNTType? objRQ_Mst_NNTType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_NNTType);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstNNTType>();
            if (rq.Mst_NNTType != null) items.Add(rq.Mst_NNTType);
            if (rq.Lst_Mst_NNTType != null) items.AddRange(rq.Lst_Mst_NNTType);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Mst_NNTType_Create, "Thiếu dữ liệu Mst_NNTType.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var created = new List<MstNNTType>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var code = it.NNTType?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(code))
                        throw new MgBizException(MgErr.Mst_NNTType_InvalidCode, "Thiếu mã NNTType.");
                    var name = it.NNTTypeName?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(name))
                        throw new MgBizException(MgErr.Mst_NNTType_InvalidName_Create, "Thiếu tên NNTTypeName.");
                    if (await Db.MstNNTTypes.AnyAsync(x => x.NNTType == code)
                        || created.Any(x => string.Equals(x.NNTType, code, StringComparison.OrdinalIgnoreCase)))
                        throw new MgBizException(MgErr.Mst_NNTType_Exist, $"Loại NNT '{code}' đã tồn tại.");

                    var entity = new MstNNTType
                    {
                        NNTType = code,
                        NNTTypeName = name,
                        FlagActive = "1",
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    };
                    Db.MstNNTTypes.Add(entity);
                    created.Add(entity);
                }

                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            return ServiceSuccess(new MgRT_Mst_NNTType
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = created.Count, MyTotal = created.Count },
                Lst_Mst_NNTType = created
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_NNTType(), CtrlName, nameof(WA_Mst_NNTType_Create), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_NNTType_Update(MgRQ_Mst_NNTType? objRQ_Mst_NNTType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_NNTType);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstNNTType>();
            if (rq.Mst_NNTType != null) items.Add(rq.Mst_NNTType);
            if (rq.Lst_Mst_NNTType != null) items.AddRange(rq.Lst_Mst_NNTType);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Mst_NNTType_Update, "Thiếu dữ liệu cập nhật Mst_NNTType.");

            var cols = (rq.Ft_Cols_Upd ?? "").ToUpperInvariant();
            var hasCols = !string.IsNullOrWhiteSpace(cols);
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<MstNNTType>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var code = it.NNTType?.Trim() ?? "";
                    var existing = await Db.MstNNTTypes.FirstOrDefaultAsync(x => x.NNTType == code)
                        ?? throw new MgBizException(MgErr.Mst_NNTType_NotFound, $"Không tìm thấy loại NNT '{code}'.");

                    if (hasCols)
                    {
                        if (cols.Contains("MST_NNTTYPE.NNTTYPENAME"))
                        {
                            if (string.IsNullOrWhiteSpace(it.NNTTypeName))
                                throw new MgBizException(MgErr.Mst_NNTType_InvalidName_Update, "NNTTypeName không được rỗng.");
                            existing.NNTTypeName = it.NNTTypeName.Trim();
                        }
                        if (cols.Contains("MST_NNTTYPE.FLAGACTIVE") && !string.IsNullOrWhiteSpace(it.FlagActive))
                            existing.FlagActive = it.FlagActive.Trim();
                    }
                    else
                    {
                        // Partial update anti-wipe
                        if (!string.IsNullOrWhiteSpace(it.NNTTypeName)) existing.NNTTypeName = it.NNTTypeName.Trim();
                        if (!string.IsNullOrWhiteSpace(it.FlagActive)) existing.FlagActive = it.FlagActive.Trim();
                    }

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
                throw;
            }

            return ServiceSuccess(new MgRT_Mst_NNTType
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = updated.Count, MyTotal = updated.Count },
                Lst_Mst_NNTType = updated
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_NNTType(), CtrlName, nameof(WA_Mst_NNTType_Update), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_NNTType_Delete(MgRQ_Mst_NNTType? objRQ_Mst_NNTType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_NNTType);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var codes = new List<string>();
            if (!string.IsNullOrWhiteSpace(rq.Mst_NNTType?.NNTType)) codes.Add(rq.Mst_NNTType.NNTType.Trim());
            if (rq.Lst_Mst_NNTType != null)
                codes.AddRange(rq.Lst_Mst_NNTType.Where(x => !string.IsNullOrWhiteSpace(x.NNTType)).Select(x => x.NNTType.Trim()));
            codes = codes.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (codes.Count == 0)
                throw new MgBizException(MgErr.Mst_NNTType_Delete, "Thiếu mã NNTType để xóa.");

            await using var tx = await Db.Database.BeginTransactionAsync();
            List<MstNNTType> targets;
            try
            {
                targets = await Db.MstNNTTypes.Where(x => codes.Contains(x.NNTType)).ToListAsync();
                if (targets.Count == 0)
                    throw new MgBizException(MgErr.Mst_NNTType_NotFound, "Không tìm thấy loại NNT cần xóa.");

                Db.MstNNTTypes.RemoveRange(targets);
                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            return ServiceSuccess(new MgRT_Mst_NNTType
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = targets.Count, MyTotal = targets.Count },
                Lst_Mst_NNTType = targets
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_NNTType(), CtrlName, nameof(WA_Mst_NNTType_Delete), tid); }
    }
}
