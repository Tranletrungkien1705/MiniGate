using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MstCustomerNNTTypeController.cs (4 POST actions) — Danh mục Loại khách hàng NNT (Mst_CustomerNNTType).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/MstCustomerNNTTypeController.cs &amp; Master.cs
/// </summary>
public class MstCustomerNNTTypeController : MgApiControllerBase
{
    private const string CtrlName = "MstCustomerNNTType";

    public MstCustomerNNTTypeController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.MstCustomerNNTTypes.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.CustomerNNTType, kw)
                              || EF.Functions.Like(x.CustomerNNTTypeName, kw)
                              || EF.Functions.Like(x.Remark, kw));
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
        ViewBag.Items = await qry.OrderBy(x => x.CustomerNNTType).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_CustomerNNTType_Get(MgRQ_Mst_CustomerNNTType? objRQ_Mst_CustomerNNTType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_CustomerNNTType);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstCustomerNNTTypes.AsNoTracking().AsQueryable();

            var code = rq.Mst_CustomerNNTType?.CustomerNNTType?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.CustomerNNTType == code);
            var name = rq.Mst_CustomerNNTType?.CustomerNNTTypeName?.Trim();
            if (!string.IsNullOrWhiteSpace(name)) q = q.Where(x => EF.Functions.Like(x.CustomerNNTTypeName, $"%{name}%"));
            var flag = rq.Mst_CustomerNNTType?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag)) q = q.Where(x => x.FlagActive == flag);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.CustomerNNTType).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_Mst_CustomerNNTType
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_CustomerNNTType = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_CustomerNNTType(), CtrlName, nameof(WA_Mst_CustomerNNTType_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_CustomerNNTType_Create(MgRQ_Mst_CustomerNNTType? objRQ_Mst_CustomerNNTType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_CustomerNNTType);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstCustomerNNTType>();
            if (rq.Mst_CustomerNNTType != null) items.Add(rq.Mst_CustomerNNTType);
            if (rq.Lst_Mst_CustomerNNTType != null) items.AddRange(rq.Lst_Mst_CustomerNNTType);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Mst_CustomerNNTType_Create, "Thiếu dữ liệu Mst_CustomerNNTType.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var created = new List<MstCustomerNNTType>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var code = it.CustomerNNTType?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(code))
                        throw new MgBizException(MgErr.Mst_CustomerNNTType_InvalidCode, "Thiếu mã CustomerNNTType.");
                    var name = it.CustomerNNTTypeName?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(name))
                        throw new MgBizException(MgErr.Mst_CustomerNNTType_InvalidName_Create, "Thiếu tên CustomerNNTTypeName.");
                    if (await Db.MstCustomerNNTTypes.AnyAsync(x => x.CustomerNNTType == code)
                        || created.Any(x => string.Equals(x.CustomerNNTType, code, StringComparison.OrdinalIgnoreCase)))
                        throw new MgBizException(MgErr.Mst_CustomerNNTType_Exist, $"Loại khách hàng NNT '{code}' đã tồn tại.");

                    var entity = new MstCustomerNNTType
                    {
                        CustomerNNTType = code,
                        NetworkID = string.IsNullOrWhiteSpace(it.NetworkID) ? (string.IsNullOrWhiteSpace(rq.NetworkID) ? netId : rq.NetworkID.Trim()) : it.NetworkID.Trim(),
                        CustomerNNTTypeName = name,
                        Remark = it.Remark?.Trim() ?? "",
                        FlagActive = "1",
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    };
                    Db.MstCustomerNNTTypes.Add(entity);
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

            return ServiceSuccess(new MgRT_Mst_CustomerNNTType
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = created.Count, MyTotal = created.Count },
                Lst_Mst_CustomerNNTType = created
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_CustomerNNTType(), CtrlName, nameof(WA_Mst_CustomerNNTType_Create), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_CustomerNNTType_Update(MgRQ_Mst_CustomerNNTType? objRQ_Mst_CustomerNNTType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_CustomerNNTType);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstCustomerNNTType>();
            if (rq.Mst_CustomerNNTType != null) items.Add(rq.Mst_CustomerNNTType);
            if (rq.Lst_Mst_CustomerNNTType != null) items.AddRange(rq.Lst_Mst_CustomerNNTType);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Mst_CustomerNNTType_Update, "Thiếu dữ liệu cập nhật Mst_CustomerNNTType.");

            var cols = (rq.Ft_Cols_Upd ?? "").ToUpperInvariant();
            var hasCols = !string.IsNullOrWhiteSpace(cols);
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<MstCustomerNNTType>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var code = it.CustomerNNTType?.Trim() ?? "";
                    var existing = await Db.MstCustomerNNTTypes.FirstOrDefaultAsync(x => x.CustomerNNTType == code)
                        ?? throw new MgBizException(MgErr.Mst_CustomerNNTType_NotFound, $"Không tìm thấy loại khách hàng NNT '{code}'.");

                    if (hasCols)
                    {
                        if (cols.Contains("MST_CUSTOMERNNTTYPE.CUSTOMERNNTTYPENAME"))
                        {
                            if (string.IsNullOrWhiteSpace(it.CustomerNNTTypeName))
                                throw new MgBizException(MgErr.Mst_CustomerNNTType_InvalidName_Update, "CustomerNNTTypeName không được rỗng.");
                            existing.CustomerNNTTypeName = it.CustomerNNTTypeName.Trim();
                        }
                        if (cols.Contains("MST_CUSTOMERNNTTYPE.REMARK")) existing.Remark = (it.Remark ?? "").Trim();
                        if (cols.Contains("MST_CUSTOMERNNTTYPE.FLAGACTIVE") && !string.IsNullOrWhiteSpace(it.FlagActive))
                            existing.FlagActive = it.FlagActive.Trim();
                    }
                    else
                    {
                        // Partial update anti-wipe
                        if (!string.IsNullOrWhiteSpace(it.CustomerNNTTypeName)) existing.CustomerNNTTypeName = it.CustomerNNTTypeName.Trim();
                        if (!string.IsNullOrWhiteSpace(it.Remark)) existing.Remark = it.Remark.Trim();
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

            return ServiceSuccess(new MgRT_Mst_CustomerNNTType
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = updated.Count, MyTotal = updated.Count },
                Lst_Mst_CustomerNNTType = updated
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_CustomerNNTType(), CtrlName, nameof(WA_Mst_CustomerNNTType_Update), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_CustomerNNTType_Delete(MgRQ_Mst_CustomerNNTType? objRQ_Mst_CustomerNNTType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_CustomerNNTType);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var codes = new List<string>();
            if (!string.IsNullOrWhiteSpace(rq.Mst_CustomerNNTType?.CustomerNNTType)) codes.Add(rq.Mst_CustomerNNTType.CustomerNNTType.Trim());
            if (rq.Lst_Mst_CustomerNNTType != null)
                codes.AddRange(rq.Lst_Mst_CustomerNNTType.Where(x => !string.IsNullOrWhiteSpace(x.CustomerNNTType)).Select(x => x.CustomerNNTType.Trim()));
            codes = codes.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (codes.Count == 0)
                throw new MgBizException(MgErr.Mst_CustomerNNTType_Delete, "Thiếu mã CustomerNNTType để xóa.");

            await using var tx = await Db.Database.BeginTransactionAsync();
            List<MstCustomerNNTType> targets;
            try
            {
                targets = await Db.MstCustomerNNTTypes.Where(x => codes.Contains(x.CustomerNNTType)).ToListAsync();
                if (targets.Count == 0)
                    throw new MgBizException(MgErr.Mst_CustomerNNTType_NotFound, "Không tìm thấy loại khách hàng NNT cần xóa.");

                Db.MstCustomerNNTTypes.RemoveRange(targets);
                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            return ServiceSuccess(new MgRT_Mst_CustomerNNTType
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = targets.Count, MyTotal = targets.Count },
                Lst_Mst_CustomerNNTType = targets
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_CustomerNNTType(), CtrlName, nameof(WA_Mst_CustomerNNTType_Delete), tid); }
    }
}
