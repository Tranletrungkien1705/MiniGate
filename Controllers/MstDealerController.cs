using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MstDealerController.cs (8 POST actions: Core + RptSv) — Danh mục Đại lý (Mst_Dealer).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/MstDealerController.cs &amp; Master.cs
/// </summary>
public class MstDealerController : MgApiControllerBase
{
    private const string CtrlName = "MstDealer";

    public MstDealerController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.MstDealers.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.DLCode, kw)
                              || EF.Functions.Like(x.DLName, kw)
                              || EF.Functions.Like(x.DLEmail, kw)
                              || EF.Functions.Like(x.DLPhoneNo, kw));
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
        ViewBag.Provinces = await Db.MstProvinces.AsNoTracking().OrderBy(x => x.ProvinceCode).ToListAsync();
        ViewBag.Items = await qry.OrderBy(x => x.DLBUCode).ThenBy(x => x.DLCode)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View();
    }

    [HttpPost]
    public Task<IActionResult> WA_Mst_Dealer_Get(MgRQ_Mst_Dealer? objRQ_Mst_Dealer)
        => GetDealersAsync(objRQ_Mst_Dealer, nameof(WA_Mst_Dealer_Get));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_Dealer_Get(MgRQ_Mst_Dealer? objRQ_Mst_Dealer)
        => GetDealersAsync(objRQ_Mst_Dealer, nameof(WA_RptSv_Mst_Dealer_Get));

    [HttpPost]
    public Task<IActionResult> WA_Mst_Dealer_Create(MgRQ_Mst_Dealer? objRQ_Mst_Dealer)
        => CreateDealersAsync(objRQ_Mst_Dealer, nameof(WA_Mst_Dealer_Create));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_Dealer_Create(MgRQ_Mst_Dealer? objRQ_Mst_Dealer)
        => CreateDealersAsync(objRQ_Mst_Dealer, nameof(WA_RptSv_Mst_Dealer_Create));

    [HttpPost]
    public Task<IActionResult> WA_Mst_Dealer_Update(MgRQ_Mst_Dealer? objRQ_Mst_Dealer)
        => UpdateDealersAsync(objRQ_Mst_Dealer, nameof(WA_Mst_Dealer_Update));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_Dealer_Update(MgRQ_Mst_Dealer? objRQ_Mst_Dealer)
        => UpdateDealersAsync(objRQ_Mst_Dealer, nameof(WA_RptSv_Mst_Dealer_Update));

    [HttpPost]
    public Task<IActionResult> WA_Mst_Dealer_Delete(MgRQ_Mst_Dealer? objRQ_Mst_Dealer)
        => DeleteDealersAsync(objRQ_Mst_Dealer, nameof(WA_Mst_Dealer_Delete));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_Dealer_Delete(MgRQ_Mst_Dealer? objRQ_Mst_Dealer)
        => DeleteDealersAsync(objRQ_Mst_Dealer, nameof(WA_RptSv_Mst_Dealer_Delete));

    private async Task<IActionResult> GetDealersAsync(MgRQ_Mst_Dealer? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstDealers.AsNoTracking().AsQueryable();

            var code = rq.Mst_Dealer?.DLCode?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.DLCode == code);
            var parent = rq.Mst_Dealer?.DLCodeParent?.Trim();
            if (!string.IsNullOrWhiteSpace(parent)) q = q.Where(x => x.DLCodeParent == parent);
            var prov = rq.Mst_Dealer?.ProvinceCode?.Trim();
            if (!string.IsNullOrWhiteSpace(prov)) q = q.Where(x => x.ProvinceCode == prov);
            var name = rq.Mst_Dealer?.DLName?.Trim();
            if (!string.IsNullOrWhiteSpace(name)) q = q.Where(x => EF.Functions.Like(x.DLName, $"%{name}%"));
            var flag = rq.Mst_Dealer?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag)) q = q.Where(x => x.FlagActive == flag);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.DLBUCode).ThenBy(x => x.DLCode).Skip(start).Take(count).ToListAsync();

            var provMap = await Db.MstProvinces.AsNoTracking().ToDictionaryAsync(p => p.ProvinceCode, p => p.ProvinceName);
            foreach (var d in list)
            {
                if (!string.IsNullOrWhiteSpace(d.ProvinceCode))
                {
                    d.mp_ProvinceCode = d.ProvinceCode;
                    if (provMap.TryGetValue(d.ProvinceCode, out var pname)) d.mp_ProvinceName = pname;
                }
            }

            return ServiceSuccess(new MgRT_Mst_Dealer
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_Dealer = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Dealer(), CtrlName, actionName, tid); }
    }

    private async Task<IActionResult> CreateDealersAsync(MgRQ_Mst_Dealer? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstDealer>();
            if (rq.Mst_Dealer != null) items.Add(rq.Mst_Dealer);
            if (rq.Lst_Mst_Dealer != null) items.AddRange(rq.Lst_Mst_Dealer);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Mst_Dealer_Create, "Thiếu dữ liệu Mst_Dealer.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var created = new List<MstDealer>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var code = it.DLCode?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(code))
                        throw new MgBizException(MgErr.Mst_Dealer_InvalidCode, "Thiếu mã DLCode.");

                    var name = it.DLName?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(name))
                        throw new MgBizException(MgErr.Mst_Dealer_InvalidName_Create, "Thiếu tên DLName.");

                    if (await Db.MstDealers.AnyAsync(x => x.DLCode == code)
                        || created.Any(x => string.Equals(x.DLCode, code, StringComparison.OrdinalIgnoreCase)))
                        throw new MgBizException(MgErr.Mst_Dealer_Exist, $"Đại lý '{code}' đã tồn tại.");

                    var provCode = it.ProvinceCode?.Trim() ?? "";
                    var provName = "";
                    if (!string.IsNullOrWhiteSpace(provCode))
                    {
                        var prov = await Db.MstProvinces.AsNoTracking().FirstOrDefaultAsync(x => x.ProvinceCode == provCode && x.FlagActive == "1")
                            ?? throw new MgBizException(MgErr.Mst_Province_NotFound, $"Không tìm thấy tỉnh/thành phố '{provCode}' đang hoạt động.");
                        provName = prov.ProvinceName;
                    }

                    var parentCode = it.DLCodeParent?.Trim() ?? "";
                    var buCode = code;
                    var level = "1";
                    if (!string.IsNullOrWhiteSpace(parentCode))
                    {
                        var parent = await Db.MstDealers.AsNoTracking().FirstOrDefaultAsync(x => x.DLCode == parentCode && x.FlagActive == "1")
                            ?? created.FirstOrDefault(x => string.Equals(x.DLCode, parentCode, StringComparison.OrdinalIgnoreCase))
                            ?? throw new MgBizException(MgErr.Mst_Dealer_NotFound, $"Không tìm thấy đại lý cha '{parentCode}' đang hoạt động.");
                        buCode = string.IsNullOrWhiteSpace(parent.DLBUCode) ? $"{parentCode}.{code}" : $"{parent.DLBUCode}.{code}";
                        level = (int.TryParse(parent.DLLevel, out var pl) ? pl + 1 : 2).ToString();
                    }

                    var entity = new MstDealer
                    {
                        DLCode = code,
                        DLCodeParent = parentCode,
                        NetworkID = string.IsNullOrWhiteSpace(it.NetworkID) ? (string.IsNullOrWhiteSpace(rq.NetworkID) ? netId : rq.NetworkID.Trim()) : it.NetworkID.Trim(),
                        DLBUCode = buCode,
                        DLBUPattern = $"{buCode}%",
                        DLLevel = level,
                        ProvinceCode = provCode,
                        DLName = name,
                        DLType = it.DLType?.Trim() ?? "",
                        DLAddress = it.DLAddress?.Trim() ?? "",
                        DLPresentBy = it.DLPresentBy?.Trim() ?? "",
                        DLGovIDNumber = it.DLGovIDNumber?.Trim() ?? "",
                        DLEmail = it.DLEmail?.Trim() ?? "",
                        DLPhoneNo = it.DLPhoneNo?.Trim() ?? "",
                        FlagActive = "1",
                        LogLUDTimeUTC = now,
                        LogLUBy = actor,
                        count_MST = it.count_MST,
                        mp_ProvinceCode = provCode,
                        mp_ProvinceName = provName
                    };
                    Db.MstDealers.Add(entity);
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

            return ServiceSuccess(new MgRT_Mst_Dealer
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = created.Count, MyTotal = created.Count },
                Lst_Mst_Dealer = created
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Dealer(), CtrlName, actionName, tid); }
    }

    private async Task<IActionResult> UpdateDealersAsync(MgRQ_Mst_Dealer? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstDealer>();
            if (rq.Mst_Dealer != null) items.Add(rq.Mst_Dealer);
            if (rq.Lst_Mst_Dealer != null) items.AddRange(rq.Lst_Mst_Dealer);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Mst_Dealer_Update, "Thiếu dữ liệu cập nhật Mst_Dealer.");

            var colSet = ParseColsSet(rq.Ft_Cols_Upd);
            var hasCols = colSet.Count > 0;
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<MstDealer>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var code = it.DLCode?.Trim() ?? "";
                    var existing = await Db.MstDealers.FirstOrDefaultAsync(x => x.DLCode == code)
                        ?? throw new MgBizException(MgErr.Mst_Dealer_NotFound, $"Không tìm thấy đại lý '{code}'.");

                    var provTouched = false;
                    if (hasCols)
                    {
                        if (HasCol(colSet, "MST_DEALER.DLNAME"))
                        {
                            if (string.IsNullOrWhiteSpace(it.DLName))
                                throw new MgBizException(MgErr.Mst_Dealer_InvalidName_Update, "DLName không được rỗng.");
                            existing.DLName = it.DLName.Trim();
                        }
                        if (HasCol(colSet, "MST_DEALER.PROVINCECODE"))
                        {
                            existing.ProvinceCode = (it.ProvinceCode ?? "").Trim();
                            provTouched = true;
                        }
                        if (HasCol(colSet, "MST_DEALER.DLTYPE")) existing.DLType = (it.DLType ?? "").Trim();
                        if (HasCol(colSet, "MST_DEALER.DLADDRESS")) existing.DLAddress = (it.DLAddress ?? "").Trim();
                        if (HasCol(colSet, "MST_DEALER.DLPRESENTBY")) existing.DLPresentBy = (it.DLPresentBy ?? "").Trim();
                        if (HasCol(colSet, "MST_DEALER.DLGOVIDNUMBER")) existing.DLGovIDNumber = (it.DLGovIDNumber ?? "").Trim();
                        if (HasCol(colSet, "MST_DEALER.DLEMAIL")) existing.DLEmail = (it.DLEmail ?? "").Trim();
                        if (HasCol(colSet, "MST_DEALER.DLPHONENO")) existing.DLPhoneNo = (it.DLPhoneNo ?? "").Trim();
                        if (HasCol(colSet, "MST_DEALER.FLAGACTIVE") && !string.IsNullOrWhiteSpace(it.FlagActive))
                            existing.FlagActive = it.FlagActive.Trim();
                    }
                    else
                    {
                        // Partial update anti-wipe
                        if (!string.IsNullOrWhiteSpace(it.DLName)) existing.DLName = it.DLName.Trim();
                        if (!string.IsNullOrWhiteSpace(it.ProvinceCode))
                        {
                            existing.ProvinceCode = it.ProvinceCode.Trim();
                            provTouched = true;
                        }
                        if (!string.IsNullOrWhiteSpace(it.DLType)) existing.DLType = it.DLType.Trim();
                        if (!string.IsNullOrWhiteSpace(it.DLAddress)) existing.DLAddress = it.DLAddress.Trim();
                        if (!string.IsNullOrWhiteSpace(it.DLPresentBy)) existing.DLPresentBy = it.DLPresentBy.Trim();
                        if (!string.IsNullOrWhiteSpace(it.DLGovIDNumber)) existing.DLGovIDNumber = it.DLGovIDNumber.Trim();
                        if (!string.IsNullOrWhiteSpace(it.DLEmail)) existing.DLEmail = it.DLEmail.Trim();
                        if (!string.IsNullOrWhiteSpace(it.DLPhoneNo)) existing.DLPhoneNo = it.DLPhoneNo.Trim();
                        if (!string.IsNullOrWhiteSpace(it.FlagActive)) existing.FlagActive = it.FlagActive.Trim();
                    }

                    if (provTouched)
                    {
                        if (string.IsNullOrWhiteSpace(existing.ProvinceCode))
                        {
                            existing.mp_ProvinceCode = "";
                            existing.mp_ProvinceName = "";
                        }
                        else
                        {
                            var prov = await Db.MstProvinces.AsNoTracking().FirstOrDefaultAsync(x => x.ProvinceCode == existing.ProvinceCode && x.FlagActive == "1")
                                ?? throw new MgBizException(MgErr.Mst_Province_NotFound, $"Không tìm thấy tỉnh/thành phố '{existing.ProvinceCode}' đang hoạt động.");
                            existing.mp_ProvinceCode = prov.ProvinceCode;
                            existing.mp_ProvinceName = prov.ProvinceName;
                        }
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

            return ServiceSuccess(new MgRT_Mst_Dealer
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = updated.Count, MyTotal = updated.Count },
                Lst_Mst_Dealer = updated
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Dealer(), CtrlName, actionName, tid); }
    }

    private async Task<IActionResult> DeleteDealersAsync(MgRQ_Mst_Dealer? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var codes = new List<string>();
            if (!string.IsNullOrWhiteSpace(rq.Mst_Dealer?.DLCode)) codes.Add(rq.Mst_Dealer.DLCode.Trim());
            if (rq.Lst_Mst_Dealer != null)
                codes.AddRange(rq.Lst_Mst_Dealer.Where(x => !string.IsNullOrWhiteSpace(x.DLCode)).Select(x => x.DLCode.Trim()));
            codes = codes.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (codes.Count == 0)
                throw new MgBizException(MgErr.Mst_Dealer_Delete, "Thiếu mã DLCode để xóa.");

            await using var tx = await Db.Database.BeginTransactionAsync();
            List<MstDealer> targets;
            try
            {
                targets = await Db.MstDealers.Where(x => codes.Contains(x.DLCode)).ToListAsync();
                if (targets.Count == 0)
                    throw new MgBizException(MgErr.Mst_Dealer_NotFound, "Không tìm thấy đại lý cần xóa.");

                Db.MstDealers.RemoveRange(targets);
                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            return ServiceSuccess(new MgRT_Mst_Dealer
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = targets.Count, MyTotal = targets.Count },
                Lst_Mst_Dealer = targets
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_Dealer(), CtrlName, actionName, tid); }
    }

    private static HashSet<string> ParseColsSet(string? raw)
        => string.IsNullOrWhiteSpace(raw)
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : raw.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                 .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static bool HasCol(HashSet<string> cols, string fullName)
    {
        var shortName = fullName.Contains('.') ? fullName[(fullName.IndexOf('.') + 1)..] : fullName;
        return cols.Contains(fullName) || cols.Contains(shortName);
    }
}
