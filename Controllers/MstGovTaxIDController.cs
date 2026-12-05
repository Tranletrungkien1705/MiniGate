using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MstGovTaxIDController.cs (8 POST actions: Core + RptSv) — Danh mục Cơ quan thuế (Mst_GovTaxID).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/MstGovTaxIDController.cs &amp; Master.cs
/// </summary>
public class MstGovTaxIDController : MgApiControllerBase
{
    private const string CtrlName = "MstGovTaxID";

    public MstGovTaxIDController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? provinceCode, string? flagActive, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.MstGovTaxIDs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.GovTaxID, kw)
                              || EF.Functions.Like(x.GovTaxName, kw)
                              || EF.Functions.Like(x.Address, kw));
        }
        if (!string.IsNullOrWhiteSpace(provinceCode))
            qry = qry.Where(x => x.ProvinceCode == provinceCode.Trim());
        if (!string.IsNullOrWhiteSpace(flagActive))
            qry = qry.Where(x => x.FlagActive == flagActive.Trim());

        var total = await qry.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        ViewBag.Q = q ?? "";
        ViewBag.ProvinceCode = provinceCode ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = total;
        ViewBag.Provinces = await Db.MstProvinces.AsNoTracking().OrderBy(x => x.ProvinceCode).ToListAsync();
        ViewBag.Districts = await Db.MstDistricts.AsNoTracking().OrderBy(x => x.DistrictCode).ToListAsync();
        ViewBag.Items = await qry.OrderBy(x => x.GovTaxIDBUCode).ThenBy(x => x.GovTaxID)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View();
    }

    [HttpPost]
    public Task<IActionResult> WA_Mst_GovTaxID_Get(MgRQ_Mst_GovTaxID? objRQ_Mst_GovTaxID)
        => GetGovTaxIdsAsync(objRQ_Mst_GovTaxID, nameof(WA_Mst_GovTaxID_Get));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_GovTaxID_Get(MgRQ_Mst_GovTaxID? objRQ_Mst_GovTaxID)
        => GetGovTaxIdsAsync(objRQ_Mst_GovTaxID, nameof(WA_RptSv_Mst_GovTaxID_Get));

    [HttpPost]
    public Task<IActionResult> WA_Mst_GovTaxID_Create(MgRQ_Mst_GovTaxID? objRQ_Mst_GovTaxID)
        => CreateGovTaxIdsAsync(objRQ_Mst_GovTaxID, MgErr.Mst_GovTaxID_Create, nameof(WA_Mst_GovTaxID_Create));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_GovTaxID_Create(MgRQ_Mst_GovTaxID? objRQ_Mst_GovTaxID)
        => CreateGovTaxIdsAsync(objRQ_Mst_GovTaxID, MgErr.RptSv_Mst_GovTaxID_Create, nameof(WA_RptSv_Mst_GovTaxID_Create));

    [HttpPost]
    public Task<IActionResult> WA_Mst_GovTaxID_Update(MgRQ_Mst_GovTaxID? objRQ_Mst_GovTaxID)
        => UpdateGovTaxIdsAsync(objRQ_Mst_GovTaxID, MgErr.Mst_GovTaxID_Update, nameof(WA_Mst_GovTaxID_Update));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_GovTaxID_Update(MgRQ_Mst_GovTaxID? objRQ_Mst_GovTaxID)
        => UpdateGovTaxIdsAsync(objRQ_Mst_GovTaxID, MgErr.RptSv_Mst_GovTaxID_Update, nameof(WA_RptSv_Mst_GovTaxID_Update));

    [HttpPost]
    public Task<IActionResult> WA_Mst_GovTaxID_Delete(MgRQ_Mst_GovTaxID? objRQ_Mst_GovTaxID)
        => DeleteGovTaxIdsAsync(objRQ_Mst_GovTaxID, MgErr.Mst_GovTaxID_Delete, nameof(WA_Mst_GovTaxID_Delete));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_GovTaxID_Delete(MgRQ_Mst_GovTaxID? objRQ_Mst_GovTaxID)
        => DeleteGovTaxIdsAsync(objRQ_Mst_GovTaxID, MgErr.RptSv_Mst_GovTaxID_Delete, nameof(WA_RptSv_Mst_GovTaxID_Delete));

    private async Task<IActionResult> GetGovTaxIdsAsync(MgRQ_Mst_GovTaxID? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstGovTaxIDs.AsNoTracking().AsQueryable();

            var code = rq.Mst_GovTaxID?.GovTaxID?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.GovTaxID == code);
            var prov = !string.IsNullOrWhiteSpace(rq.provinceCode) ? rq.provinceCode.Trim() : rq.Mst_GovTaxID?.ProvinceCode?.Trim();
            if (!string.IsNullOrWhiteSpace(prov)) q = q.Where(x => x.ProvinceCode == prov);
            var dist = !string.IsNullOrWhiteSpace(rq.districtCode) ? rq.districtCode.Trim() : rq.Mst_GovTaxID?.DistrictCode?.Trim();
            if (!string.IsNullOrWhiteSpace(dist)) q = q.Where(x => x.DistrictCode == dist);
            var kwRaw = !string.IsNullOrWhiteSpace(rq.keyword) ? rq.keyword.Trim() : rq.Mst_GovTaxID?.GovTaxName?.Trim();
            if (!string.IsNullOrWhiteSpace(kwRaw))
            {
                var kw = $"%{kwRaw}%";
                q = q.Where(x => EF.Functions.Like(x.GovTaxID, kw) || EF.Functions.Like(x.GovTaxName, kw));
            }
            var flag = rq.Mst_GovTaxID?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag)) q = q.Where(x => x.FlagActive == flag);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.GovTaxID).Skip(start).Take(count).ToListAsync();

            return ServiceSuccess(new MgRT_Mst_GovTaxID
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_GovTaxID = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_GovTaxID(), CtrlName, actionName, tid); }
    }

    private async Task<IActionResult> CreateGovTaxIdsAsync(MgRQ_Mst_GovTaxID? bound, string errCode, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstGovTaxID>();
            if (rq.Mst_GovTaxID != null) items.Add(rq.Mst_GovTaxID);
            if (rq.Lst_Mst_GovTaxID != null) items.AddRange(rq.Lst_Mst_GovTaxID);
            if (items.Count == 0)
                throw new MgBizException(errCode, "Thiếu dữ liệu Mst_GovTaxID.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var created = new List<MstGovTaxID>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var code = it.GovTaxID?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(code))
                        throw new MgBizException(MgErr.Mst_GovTaxID_InvalidCode, "Thiếu mã GovTaxID.");

                    var name = it.GovTaxName?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(name))
                        throw new MgBizException(MgErr.Mst_GovTaxID_InvalidName_Create, "Thiếu tên GovTaxName.");

                    if (await Db.MstGovTaxIDs.AnyAsync(x => x.GovTaxID == code)
                        || created.Any(x => string.Equals(x.GovTaxID, code, StringComparison.OrdinalIgnoreCase)))
                        throw new MgBizException(MgErr.Mst_GovTaxID_Exist, $"Cơ quan thuế '{code}' đã tồn tại.");

                    var parentCode = it.GovTaxIDParent?.Trim() ?? "";
                    var buCode = code;
                    var buLevel = "1";
                    if (!string.IsNullOrWhiteSpace(parentCode))
                    {
                        var parent = await Db.MstGovTaxIDs.AsNoTracking().FirstOrDefaultAsync(x => x.GovTaxID == parentCode && x.FlagActive == "1")
                            ?? created.FirstOrDefault(x => string.Equals(x.GovTaxID, parentCode, StringComparison.OrdinalIgnoreCase))
                            ?? throw new MgBizException(MgErr.Mst_GovTaxID_NotFound, $"Không tìm thấy cơ quan thuế cha '{parentCode}' đang hoạt động.");
                        buCode = string.IsNullOrWhiteSpace(parent.GovTaxIDBUCode) ? $"{parentCode}.{code}" : $"{parent.GovTaxIDBUCode}.{code}";
                        buLevel = (int.TryParse(parent.GovTaxIDLevel, out var pl) ? pl + 1 : 2).ToString();
                    }

                    var provCode = it.ProvinceCode?.Trim() ?? "";
                    var distCode = it.DistrictCode?.Trim() ?? "";
                    if (!string.IsNullOrWhiteSpace(provCode)
                        && !await Db.MstProvinces.AnyAsync(x => x.ProvinceCode == provCode && x.FlagActive == "1"))
                        throw new MgBizException(MgErr.Mst_Province_NotFound, $"Không tìm thấy tỉnh/thành phố '{provCode}' đang hoạt động.");
                    if (!string.IsNullOrWhiteSpace(distCode)
                        && !await Db.MstDistricts.AnyAsync(x => x.DistrictCode == distCode && x.FlagActive == "1"))
                        throw new MgBizException(MgErr.Mst_District_NotFound, $"Không tìm thấy quận/huyện '{distCode}' đang hoạt động.");

                    var entity = new MstGovTaxID
                    {
                        GovTaxID = code,
                        NetworkID = string.IsNullOrWhiteSpace(it.NetworkID) ? (string.IsNullOrWhiteSpace(rq.NetworkID) ? netId : rq.NetworkID.Trim()) : it.NetworkID.Trim(),
                        GovTaxIDParent = parentCode,
                        GovTaxIDBUCode = buCode,
                        GovTaxIDBUPattern = $"{buCode}%",
                        ProvinceCode = provCode,
                        DistrictCode = distCode,
                        GovTaxIDLevel = buLevel,
                        GovTaxName = name,
                        Level = string.IsNullOrWhiteSpace(it.Level) ? buLevel : it.Level.Trim(),
                        Address = it.Address?.Trim() ?? "",
                        ContactEmail = it.ContactEmail?.Trim() ?? "",
                        ContactPhone = it.ContactPhone?.Trim() ?? "",
                        FlagActive = "1",
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    };
                    Db.MstGovTaxIDs.Add(entity);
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

            return ServiceSuccess(new MgRT_Mst_GovTaxID
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = created.Count, MyTotal = created.Count },
                Lst_Mst_GovTaxID = created
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_GovTaxID(), CtrlName, actionName, tid); }
    }

    private async Task<IActionResult> UpdateGovTaxIdsAsync(MgRQ_Mst_GovTaxID? bound, string errCode, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstGovTaxID>();
            if (rq.Mst_GovTaxID != null) items.Add(rq.Mst_GovTaxID);
            if (rq.Lst_Mst_GovTaxID != null) items.AddRange(rq.Lst_Mst_GovTaxID);
            if (items.Count == 0)
                throw new MgBizException(errCode, "Thiếu dữ liệu cập nhật Mst_GovTaxID.");

            var colSet = ParseColsSet(rq.Ft_Cols_Upd);
            var hasCols = colSet.Count > 0;
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<MstGovTaxID>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var code = it.GovTaxID?.Trim() ?? "";
                    var existing = await Db.MstGovTaxIDs.FirstOrDefaultAsync(x => x.GovTaxID == code)
                        ?? throw new MgBizException(MgErr.Mst_GovTaxID_NotFound, $"Không tìm thấy cơ quan thuế '{code}'.");

                    var provTouched = false;
                    var distTouched = false;
                    if (hasCols)
                    {
                        if (HasCol(colSet, "MST_GOVTAXID.GOVTAXNAME"))
                        {
                            if (string.IsNullOrWhiteSpace(it.GovTaxName))
                                throw new MgBizException(MgErr.Mst_GovTaxID_InvalidName_Update, "GovTaxName không được rỗng.");
                            existing.GovTaxName = it.GovTaxName.Trim();
                        }
                        if (HasCol(colSet, "MST_GOVTAXID.DISTRICTCODE"))
                        {
                            existing.DistrictCode = (it.DistrictCode ?? "").Trim();
                            distTouched = true;
                        }
                        if (HasCol(colSet, "MST_GOVTAXID.PROVINCECODE"))
                        {
                            existing.ProvinceCode = (it.ProvinceCode ?? "").Trim();
                            provTouched = true;
                        }
                        if (HasCol(colSet, "MST_GOVTAXID.LEVEL")) existing.Level = (it.Level ?? "").Trim();
                        if (HasCol(colSet, "MST_GOVTAXID.ADDRESS")) existing.Address = (it.Address ?? "").Trim();
                        if (HasCol(colSet, "MST_GOVTAXID.CONTACTEMAIL")) existing.ContactEmail = (it.ContactEmail ?? "").Trim();
                        if (HasCol(colSet, "MST_GOVTAXID.CONTACTPHONE")) existing.ContactPhone = (it.ContactPhone ?? "").Trim();
                        if (HasCol(colSet, "MST_GOVTAXID.FLAGACTIVE") && !string.IsNullOrWhiteSpace(it.FlagActive))
                            existing.FlagActive = it.FlagActive.Trim();
                    }
                    else
                    {
                        // Partial update anti-wipe
                        if (!string.IsNullOrWhiteSpace(it.GovTaxName)) existing.GovTaxName = it.GovTaxName.Trim();
                        if (!string.IsNullOrWhiteSpace(it.ProvinceCode))
                        {
                            existing.ProvinceCode = it.ProvinceCode.Trim();
                            provTouched = true;
                        }
                        if (!string.IsNullOrWhiteSpace(it.DistrictCode))
                        {
                            existing.DistrictCode = it.DistrictCode.Trim();
                            distTouched = true;
                        }
                        if (!string.IsNullOrWhiteSpace(it.Level)) existing.Level = it.Level.Trim();
                        if (!string.IsNullOrWhiteSpace(it.Address)) existing.Address = it.Address.Trim();
                        if (!string.IsNullOrWhiteSpace(it.ContactEmail)) existing.ContactEmail = it.ContactEmail.Trim();
                        if (!string.IsNullOrWhiteSpace(it.ContactPhone)) existing.ContactPhone = it.ContactPhone.Trim();
                        if (!string.IsNullOrWhiteSpace(it.FlagActive)) existing.FlagActive = it.FlagActive.Trim();
                    }

                    if (provTouched && !string.IsNullOrWhiteSpace(existing.ProvinceCode)
                        && !await Db.MstProvinces.AnyAsync(x => x.ProvinceCode == existing.ProvinceCode && x.FlagActive == "1"))
                        throw new MgBizException(MgErr.Mst_Province_NotFound, $"Không tìm thấy tỉnh/thành phố '{existing.ProvinceCode}' đang hoạt động.");

                    if (distTouched && !string.IsNullOrWhiteSpace(existing.DistrictCode)
                        && !await Db.MstDistricts.AnyAsync(x => x.DistrictCode == existing.DistrictCode && x.FlagActive == "1"))
                        throw new MgBizException(MgErr.Mst_District_NotFound, $"Không tìm thấy quận/huyện '{existing.DistrictCode}' đang hoạt động.");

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

            return ServiceSuccess(new MgRT_Mst_GovTaxID
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = updated.Count, MyTotal = updated.Count },
                Lst_Mst_GovTaxID = updated
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_GovTaxID(), CtrlName, actionName, tid); }
    }

    private async Task<IActionResult> DeleteGovTaxIdsAsync(MgRQ_Mst_GovTaxID? bound, string errCode, string actionName)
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
            if (!string.IsNullOrWhiteSpace(rq.Mst_GovTaxID?.GovTaxID)) codes.Add(rq.Mst_GovTaxID.GovTaxID.Trim());
            if (rq.Lst_Mst_GovTaxID != null)
                codes.AddRange(rq.Lst_Mst_GovTaxID.Where(x => !string.IsNullOrWhiteSpace(x.GovTaxID)).Select(x => x.GovTaxID.Trim()));
            codes = codes.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (codes.Count == 0)
                throw new MgBizException(errCode, "Thiếu mã GovTaxID để xóa.");

            await using var tx = await Db.Database.BeginTransactionAsync();
            List<MstGovTaxID> targets;
            try
            {
                targets = await Db.MstGovTaxIDs.Where(x => codes.Contains(x.GovTaxID)).ToListAsync();
                if (targets.Count == 0)
                    throw new MgBizException(MgErr.Mst_GovTaxID_NotFound, "Không tìm thấy cơ quan thuế cần xóa.");

                Db.MstGovTaxIDs.RemoveRange(targets);
                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            return ServiceSuccess(new MgRT_Mst_GovTaxID
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = targets.Count, MyTotal = targets.Count },
                Lst_Mst_GovTaxID = targets
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_GovTaxID(), CtrlName, actionName, tid); }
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
