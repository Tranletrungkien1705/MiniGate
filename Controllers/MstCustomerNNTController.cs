using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MstCustomerNNTController.cs (4 POST actions) — Danh mục Khách hàng người nộp thuế (Mst_CustomerNNT).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/MstCustomerNNTController.cs &amp; Master.cs
/// </summary>
public class MstCustomerNNTController : MgApiControllerBase
{
    private const string CtrlName = "MstCustomerNNT";

    public MstCustomerNNTController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.MstCustomerNNTs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.CustomerNNTCode, kw)
                              || EF.Functions.Like(x.CustomerNNTName, kw)
                              || EF.Functions.Like(x.MST, kw)
                              || EF.Functions.Like(x.CustomerMST, kw)
                              || EF.Functions.Like(x.ContactEmail, kw));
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
        ViewBag.Types = await Db.MstCustomerNNTTypes.AsNoTracking().OrderBy(x => x.CustomerNNTType).ToListAsync();
        ViewBag.Provinces = await Db.MstProvinces.AsNoTracking().OrderBy(x => x.ProvinceCode).ToListAsync();
        ViewBag.Items = await qry.OrderBy(x => x.CustomerNNTCode).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_CustomerNNT_Get(MgRQ_Mst_CustomerNNT? objRQ_Mst_CustomerNNT)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_CustomerNNT);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstCustomerNNTs.AsNoTracking().AsQueryable();

            var code = rq.Mst_CustomerNNT?.CustomerNNTCode?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.CustomerNNTCode == code);
            var mst = rq.Mst_CustomerNNT?.MST?.Trim();
            if (!string.IsNullOrWhiteSpace(mst)) q = q.Where(x => x.MST == mst);
            var ctype = rq.Mst_CustomerNNT?.CustomerNNTType?.Trim();
            if (!string.IsNullOrWhiteSpace(ctype)) q = q.Where(x => x.CustomerNNTType == ctype);
            var name = rq.Mst_CustomerNNT?.CustomerNNTName?.Trim();
            if (!string.IsNullOrWhiteSpace(name)) q = q.Where(x => EF.Functions.Like(x.CustomerNNTName, $"%{name}%"));
            var flag = rq.Mst_CustomerNNT?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag)) q = q.Where(x => x.FlagActive == flag);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.CustomerNNTCode).Skip(start).Take(count).ToListAsync();

            var provMap = await Db.MstProvinces.AsNoTracking().ToDictionaryAsync(p => p.ProvinceCode, p => p.ProvinceName);
            var distMap = await Db.MstDistricts.AsNoTracking().ToDictionaryAsync(d => d.DistrictCode, d => d.DistrictName);
            foreach (var c in list)
            {
                if (!string.IsNullOrWhiteSpace(c.ProvinceCode))
                {
                    c.mp_ProvinceCode = c.ProvinceCode;
                    if (provMap.TryGetValue(c.ProvinceCode, out var pn)) c.mp_ProvinceName = pn;
                }
                if (!string.IsNullOrWhiteSpace(c.DistrictCode))
                {
                    c.md_DistrictCode = c.DistrictCode;
                    if (distMap.TryGetValue(c.DistrictCode, out var dn)) c.md_DistrictName = dn;
                }
            }

            return ServiceSuccess(new MgRT_Mst_CustomerNNT
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_CustomerNNT = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_CustomerNNT(), CtrlName, nameof(WA_Mst_CustomerNNT_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_CustomerNNT_Create(MgRQ_Mst_CustomerNNT? objRQ_Mst_CustomerNNT)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_CustomerNNT);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstCustomerNNT>();
            if (rq.Mst_CustomerNNT != null) items.Add(rq.Mst_CustomerNNT);
            if (rq.Lst_Mst_CustomerNNT != null) items.AddRange(rq.Lst_Mst_CustomerNNT);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Mst_CustomerNNT_Create, "Thiếu dữ liệu Mst_CustomerNNT.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var created = new List<MstCustomerNNT>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var code = it.CustomerNNTCode?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(code))
                        throw new MgBizException(MgErr.Mst_CustomerNNT_InvalidCode, "Thiếu mã CustomerNNTCode.");

                    var mst = it.MST?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(mst))
                        throw new MgBizException(MgErr.Mst_CustomerNNT_InvalidMST, "Thiếu mã số thuế MST.");

                    var ctype = it.CustomerNNTType?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(ctype))
                        throw new MgBizException(MgErr.Mst_CustomerNNT_InvalidType_Create, "Thiếu loại khách hàng CustomerNNTType.");

                    if (!await Db.MstCustomerNNTTypes.AnyAsync(x => x.CustomerNNTType == ctype && x.FlagActive == "1"))
                        throw new MgBizException(MgErr.Mst_CustomerNNTType_NotFound, $"Không tìm thấy loại khách hàng '{ctype}'.");

                    var email = it.ContactEmail?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(email))
                        throw new MgBizException(MgErr.Mst_CustomerNNT_InvalidEmail_Create, "Thiếu ContactEmail.");

                    if (await Db.MstCustomerNNTs.AnyAsync(x => x.CustomerNNTCode == code && x.MST == mst)
                        || created.Any(x => string.Equals(x.CustomerNNTCode, code, StringComparison.OrdinalIgnoreCase)
                                         && string.Equals(x.MST, mst, StringComparison.OrdinalIgnoreCase)))
                        throw new MgBizException(MgErr.Mst_CustomerNNT_Exist, $"Khách hàng NNT '{code}' (MST '{mst}') đã tồn tại.");

                    var provCode = it.ProvinceCode?.Trim() ?? "";
                    var distCode = it.DistrictCode?.Trim() ?? "";
                    var provName = "";
                    if (!string.IsNullOrWhiteSpace(provCode))
                    {
                        var prov = await Db.MstProvinces.AsNoTracking().FirstOrDefaultAsync(p => p.ProvinceCode == provCode && p.FlagActive == "1")
                            ?? throw new MgBizException(MgErr.Mst_Province_NotFound, $"Không tìm thấy tỉnh/thành phố '{provCode}' đang hoạt động.");
                        provName = prov.ProvinceName;
                    }
                    var distName = "";
                    if (!string.IsNullOrWhiteSpace(distCode))
                    {
                        var dist = await Db.MstDistricts.AsNoTracking().FirstOrDefaultAsync(d => d.DistrictCode == distCode && d.FlagActive == "1")
                            ?? throw new MgBizException(MgErr.Mst_District_NotFound, $"Không tìm thấy quận/huyện '{distCode}' đang hoạt động.");
                        distName = dist.DistrictName;
                    }

                    var entity = new MstCustomerNNT
                    {
                        CustomerNNTCode = code,
                        MST = mst,
                        NetworkID = string.IsNullOrWhiteSpace(it.NetworkID) ? (string.IsNullOrWhiteSpace(rq.NetworkID) ? netId : rq.NetworkID.Trim()) : it.NetworkID.Trim(),
                        AccCenterCode = it.AccCenterCode?.Trim() ?? "",
                        CustomerNNTName = it.CustomerNNTName?.Trim() ?? "",
                        CustomerNNTType = ctype,
                        CustomerNNTAddress = it.CustomerNNTAddress?.Trim() ?? "",
                        CustomerNNTEmail = it.CustomerNNTEmail?.Trim() ?? "",
                        CustomerNNTPhone = it.CustomerNNTPhone?.Trim() ?? "",
                        CustomerNNTFax = it.CustomerNNTFax?.Trim() ?? "",
                        ContactName = it.ContactName?.Trim() ?? "",
                        ContactPhone = it.ContactPhone?.Trim() ?? "",
                        ContactEmail = email,
                        CustomerNNTDOB = it.CustomerNNTDOB?.Trim() ?? "",
                        CustomerMST = it.CustomerMST?.Trim() ?? "",
                        ProvinceCode = provCode,
                        DistrictCode = distCode,
                        AccNo = it.AccNo?.Trim() ?? "",
                        BankName = it.BankName?.Trim() ?? "",
                        GovIDType = it.GovIDType?.Trim() ?? "",
                        GovID = it.GovID?.Trim() ?? "",
                        Remark = it.Remark?.Trim() ?? "",
                        FlagActive = "1",
                        LogLUDTimeUTC = now,
                        LogLUBy = actor,
                        mp_ProvinceCode = provCode,
                        mp_ProvinceName = provName,
                        md_DistrictCode = distCode,
                        md_DistrictName = distName
                    };
                    Db.MstCustomerNNTs.Add(entity);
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

            return ServiceSuccess(new MgRT_Mst_CustomerNNT
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = created.Count, MyTotal = created.Count },
                Lst_Mst_CustomerNNT = created
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_CustomerNNT(), CtrlName, nameof(WA_Mst_CustomerNNT_Create), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_CustomerNNT_Update(MgRQ_Mst_CustomerNNT? objRQ_Mst_CustomerNNT)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_CustomerNNT);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstCustomerNNT>();
            if (rq.Mst_CustomerNNT != null) items.Add(rq.Mst_CustomerNNT);
            if (rq.Lst_Mst_CustomerNNT != null) items.AddRange(rq.Lst_Mst_CustomerNNT);
            if (items.Count == 0)
                throw new MgBizException(MgErr.Mst_CustomerNNT_Update, "Thiếu dữ liệu cập nhật Mst_CustomerNNT.");

            var colSet = ParseColsSet(rq.Ft_Cols_Upd);
            var hasCols = colSet.Count > 0;
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<MstCustomerNNT>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var code = it.CustomerNNTCode?.Trim() ?? "";
                    var mst = it.MST?.Trim() ?? "";
                    var existing = string.IsNullOrWhiteSpace(mst)
                        ? await Db.MstCustomerNNTs.FirstOrDefaultAsync(x => x.CustomerNNTCode == code)
                        : await Db.MstCustomerNNTs.FirstOrDefaultAsync(x => x.CustomerNNTCode == code && x.MST == mst);
                    if (existing == null)
                        throw new MgBizException(MgErr.Mst_CustomerNNT_NotFound, $"Không tìm thấy khách hàng NNT '{code}'.");

                    var provinceTouched = false;
                    var districtTouched = false;

                    if (hasCols)
                    {
                        if (HasCol(colSet, "MST_CUSTOMERNNT.CUSTOMERNNTNAME")) existing.CustomerNNTName = (it.CustomerNNTName ?? "").Trim();
                        if (HasCol(colSet, "MST_CUSTOMERNNT.CUSTOMERNNTTYPE") && !string.IsNullOrWhiteSpace(it.CustomerNNTType))
                        {
                            var ct = it.CustomerNNTType.Trim();
                            if (!await Db.MstCustomerNNTTypes.AnyAsync(x => x.CustomerNNTType == ct && x.FlagActive == "1"))
                                throw new MgBizException(MgErr.Mst_CustomerNNTType_NotFound, $"Không tìm thấy loại khách hàng '{ct}'.");
                            existing.CustomerNNTType = ct;
                        }
                        if (HasCol(colSet, "MST_CUSTOMERNNT.CUSTOMERNNTADDRESS")) existing.CustomerNNTAddress = (it.CustomerNNTAddress ?? "").Trim();
                        if (HasCol(colSet, "MST_CUSTOMERNNT.CUSTOMERNNTEMAIL")) existing.CustomerNNTEmail = (it.CustomerNNTEmail ?? "").Trim();
                        if (HasCol(colSet, "MST_CUSTOMERNNT.CUSTOMERNNTPHONE")) existing.CustomerNNTPhone = (it.CustomerNNTPhone ?? "").Trim();
                        if (HasCol(colSet, "MST_CUSTOMERNNT.CUSTOMERNNTFAX")) existing.CustomerNNTFax = (it.CustomerNNTFax ?? "").Trim();
                        if (HasCol(colSet, "MST_CUSTOMERNNT.CONTACTNAME")) existing.ContactName = (it.ContactName ?? "").Trim();
                        if (HasCol(colSet, "MST_CUSTOMERNNT.CONTACTPHONE")) existing.ContactPhone = (it.ContactPhone ?? "").Trim();
                        if (HasCol(colSet, "MST_CUSTOMERNNT.CONTACTEMAIL"))
                        {
                            if (string.IsNullOrWhiteSpace(it.ContactEmail))
                                throw new MgBizException(MgErr.Mst_CustomerNNT_InvalidEmail_Update, "ContactEmail không được rỗng.");
                            existing.ContactEmail = it.ContactEmail.Trim();
                        }
                        if (HasCol(colSet, "MST_CUSTOMERNNT.CUSTOMERNNTDOB")) existing.CustomerNNTDOB = (it.CustomerNNTDOB ?? "").Trim();
                        if (HasCol(colSet, "MST_CUSTOMERNNT.CUSTOMERMST")) existing.CustomerMST = (it.CustomerMST ?? "").Trim();
                        if (HasCol(colSet, "MST_CUSTOMERNNT.PROVINCECODE"))
                        {
                            existing.ProvinceCode = (it.ProvinceCode ?? "").Trim();
                            provinceTouched = true;
                        }
                        if (HasCol(colSet, "MST_CUSTOMERNNT.DISTRICTCODE"))
                        {
                            existing.DistrictCode = (it.DistrictCode ?? "").Trim();
                            districtTouched = true;
                        }
                        if (HasCol(colSet, "MST_CUSTOMERNNT.ACCNO")) existing.AccNo = (it.AccNo ?? "").Trim();
                        if (HasCol(colSet, "MST_CUSTOMERNNT.BANKNAME")) existing.BankName = (it.BankName ?? "").Trim();
                        if (HasCol(colSet, "MST_CUSTOMERNNT.GOVIDTYPE")) existing.GovIDType = (it.GovIDType ?? "").Trim();
                        if (HasCol(colSet, "MST_CUSTOMERNNT.GOVID")) existing.GovID = (it.GovID ?? "").Trim();
                        if (HasCol(colSet, "MST_CUSTOMERNNT.REMARK")) existing.Remark = (it.Remark ?? "").Trim();
                        if (HasCol(colSet, "MST_CUSTOMERNNT.FLAGACTIVE") && !string.IsNullOrWhiteSpace(it.FlagActive))
                            existing.FlagActive = it.FlagActive.Trim();
                    }
                    else
                    {
                        // Partial update anti-wipe
                        if (!string.IsNullOrWhiteSpace(it.CustomerNNTName)) existing.CustomerNNTName = it.CustomerNNTName.Trim();
                        if (!string.IsNullOrWhiteSpace(it.CustomerNNTType))
                        {
                            var ct = it.CustomerNNTType.Trim();
                            if (!await Db.MstCustomerNNTTypes.AnyAsync(x => x.CustomerNNTType == ct && x.FlagActive == "1"))
                                throw new MgBizException(MgErr.Mst_CustomerNNTType_NotFound, $"Không tìm thấy loại khách hàng '{ct}'.");
                            existing.CustomerNNTType = ct;
                        }
                        if (!string.IsNullOrWhiteSpace(it.CustomerNNTAddress)) existing.CustomerNNTAddress = it.CustomerNNTAddress.Trim();
                        if (!string.IsNullOrWhiteSpace(it.CustomerNNTEmail)) existing.CustomerNNTEmail = it.CustomerNNTEmail.Trim();
                        if (!string.IsNullOrWhiteSpace(it.CustomerNNTPhone)) existing.CustomerNNTPhone = it.CustomerNNTPhone.Trim();
                        if (!string.IsNullOrWhiteSpace(it.CustomerNNTFax)) existing.CustomerNNTFax = it.CustomerNNTFax.Trim();
                        if (!string.IsNullOrWhiteSpace(it.ContactName)) existing.ContactName = it.ContactName.Trim();
                        if (!string.IsNullOrWhiteSpace(it.ContactPhone)) existing.ContactPhone = it.ContactPhone.Trim();
                        if (!string.IsNullOrWhiteSpace(it.ContactEmail)) existing.ContactEmail = it.ContactEmail.Trim();
                        if (!string.IsNullOrWhiteSpace(it.CustomerNNTDOB)) existing.CustomerNNTDOB = it.CustomerNNTDOB.Trim();
                        if (!string.IsNullOrWhiteSpace(it.CustomerMST)) existing.CustomerMST = it.CustomerMST.Trim();
                        if (!string.IsNullOrWhiteSpace(it.ProvinceCode))
                        {
                            existing.ProvinceCode = it.ProvinceCode.Trim();
                            provinceTouched = true;
                        }
                        if (!string.IsNullOrWhiteSpace(it.DistrictCode))
                        {
                            existing.DistrictCode = it.DistrictCode.Trim();
                            districtTouched = true;
                        }
                        if (!string.IsNullOrWhiteSpace(it.AccNo)) existing.AccNo = it.AccNo.Trim();
                        if (!string.IsNullOrWhiteSpace(it.BankName)) existing.BankName = it.BankName.Trim();
                        if (!string.IsNullOrWhiteSpace(it.GovIDType)) existing.GovIDType = it.GovIDType.Trim();
                        if (!string.IsNullOrWhiteSpace(it.GovID)) existing.GovID = it.GovID.Trim();
                        if (!string.IsNullOrWhiteSpace(it.Remark)) existing.Remark = it.Remark.Trim();
                        if (!string.IsNullOrWhiteSpace(it.FlagActive)) existing.FlagActive = it.FlagActive.Trim();
                    }

                    if (provinceTouched)
                    {
                        if (string.IsNullOrWhiteSpace(existing.ProvinceCode))
                        {
                            existing.mp_ProvinceCode = "";
                            existing.mp_ProvinceName = "";
                        }
                        else
                        {
                            var prov = await Db.MstProvinces.AsNoTracking().FirstOrDefaultAsync(p => p.ProvinceCode == existing.ProvinceCode && p.FlagActive == "1")
                                ?? throw new MgBizException(MgErr.Mst_Province_NotFound, $"Không tìm thấy tỉnh/thành phố '{existing.ProvinceCode}' đang hoạt động.");
                            existing.mp_ProvinceCode = prov.ProvinceCode;
                            existing.mp_ProvinceName = prov.ProvinceName;
                        }
                    }

                    if (districtTouched)
                    {
                        if (string.IsNullOrWhiteSpace(existing.DistrictCode))
                        {
                            existing.md_DistrictCode = "";
                            existing.md_DistrictName = "";
                        }
                        else
                        {
                            var dist = await Db.MstDistricts.AsNoTracking().FirstOrDefaultAsync(d => d.DistrictCode == existing.DistrictCode && d.FlagActive == "1")
                                ?? throw new MgBizException(MgErr.Mst_District_NotFound, $"Không tìm thấy quận/huyện '{existing.DistrictCode}' đang hoạt động.");
                            existing.md_DistrictCode = dist.DistrictCode;
                            existing.md_DistrictName = dist.DistrictName;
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

            return ServiceSuccess(new MgRT_Mst_CustomerNNT
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = updated.Count, MyTotal = updated.Count },
                Lst_Mst_CustomerNNT = updated
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_CustomerNNT(), CtrlName, nameof(WA_Mst_CustomerNNT_Update), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_CustomerNNT_Delete(MgRQ_Mst_CustomerNNT? objRQ_Mst_CustomerNNT)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_CustomerNNT);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var keys = new List<(string Code, string Mst)>();
            if (!string.IsNullOrWhiteSpace(rq.Mst_CustomerNNT?.CustomerNNTCode))
                keys.Add((rq.Mst_CustomerNNT.CustomerNNTCode.Trim(), rq.Mst_CustomerNNT.MST?.Trim() ?? ""));
            if (rq.Lst_Mst_CustomerNNT != null)
            {
                foreach (var it in rq.Lst_Mst_CustomerNNT.Where(x => !string.IsNullOrWhiteSpace(x.CustomerNNTCode)))
                    keys.Add((it.CustomerNNTCode.Trim(), it.MST?.Trim() ?? ""));
            }
            if (keys.Count == 0)
                throw new MgBizException(MgErr.Mst_CustomerNNT_Delete, "Thiếu mã CustomerNNTCode để xóa.");

            await using var tx = await Db.Database.BeginTransactionAsync();
            var targets = new List<MstCustomerNNT>();
            try
            {
                foreach (var (code, mst) in keys)
                {
                    var match = string.IsNullOrWhiteSpace(mst)
                        ? await Db.MstCustomerNNTs.FirstOrDefaultAsync(x => x.CustomerNNTCode == code)
                        : await Db.MstCustomerNNTs.FirstOrDefaultAsync(x => x.CustomerNNTCode == code && x.MST == mst);
                    if (match != null && !targets.Any(t => t.Id == match.Id))
                        targets.Add(match);
                }
                if (targets.Count == 0)
                    throw new MgBizException(MgErr.Mst_CustomerNNT_NotFound, "Không tìm thấy khách hàng NNT cần xóa.");

                Db.MstCustomerNNTs.RemoveRange(targets);
                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            return ServiceSuccess(new MgRT_Mst_CustomerNNT
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = targets.Count, MyTotal = targets.Count },
                Lst_Mst_CustomerNNT = targets
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_CustomerNNT(), CtrlName, nameof(WA_Mst_CustomerNNT_Delete), tid); }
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
