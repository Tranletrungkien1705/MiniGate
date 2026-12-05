using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MstNNTController.cs (16 POST actions: Core + RptSv) — Doanh nghiệp / Người nộp thuế (Mst_NNT).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/MstNNTController.cs &amp; Master.cs
/// </summary>
public class MstNNTController : MgApiControllerBase
{
    private const string CtrlName = "MstNNT";

    public MstNNTController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive, string? registerStatus, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.MstNNTs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.MST, kw)
                              || EF.Functions.Like(x.NNTFullName, kw)
                              || EF.Functions.Like(x.ContactEmail, kw)
                              || EF.Functions.Like(x.DLCode, kw));
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
            qry = qry.Where(x => x.FlagActive == flagActive.Trim());
        if (!string.IsNullOrWhiteSpace(registerStatus))
            qry = qry.Where(x => x.RegisterStatus == registerStatus.Trim());

        var total = await qry.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (page > totalPages) page = totalPages;

        var rows = await qry.OrderBy(x => x.MSTBUCode).ThenBy(x => x.MST)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        ViewBag.Q = q ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.RegisterStatus = registerStatus ?? "";
        ViewBag.Page = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalCount = total;
        ViewBag.Items = rows.Select(RedactNnt).ToList();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_NNT_Get(MgRQ_Mst_NNT? objRQ_Mst_NNT)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_NNT);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstNNTs.AsNoTracking().AsQueryable();

            var mst = !string.IsNullOrWhiteSpace(rq.MST) ? rq.MST.Trim() : rq.Mst_NNT?.MST?.Trim();
            if (!string.IsNullOrWhiteSpace(mst)) q = q.Where(x => x.MST == mst);

            var dlCode = !string.IsNullOrWhiteSpace(rq.DLCode) ? rq.DLCode.Trim() : rq.Mst_NNT?.DLCode?.Trim();
            if (!string.IsNullOrWhiteSpace(dlCode)) q = q.Where(x => x.DLCode == dlCode);

            var mstParent = rq.Mst_NNT?.MSTParent?.Trim();
            if (!string.IsNullOrWhiteSpace(mstParent)) q = q.Where(x => x.MSTParent == mstParent);

            var flag = rq.Mst_NNT?.FlagActive?.Trim();
            if (!string.IsNullOrWhiteSpace(flag)) q = q.Where(x => x.FlagActive == flag);

            var regStatus = rq.Mst_NNT?.RegisterStatus?.Trim();
            if (!string.IsNullOrWhiteSpace(regStatus)) q = q.Where(x => x.RegisterStatus == regStatus);

            var kwRaw = !string.IsNullOrWhiteSpace(rq.nntKeyword) ? rq.nntKeyword.Trim() : rq.Mst_NNT?.NNTFullName?.Trim();
            if (!string.IsNullOrWhiteSpace(kwRaw))
            {
                var kw = $"%{kwRaw}%";
                q = q.Where(x => EF.Functions.Like(x.MST, kw)
                              || EF.Functions.Like(x.NNTFullName, kw)
                              || EF.Functions.Like(x.ContactEmail, kw));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var rows = await q.OrderBy(x => x.MSTBUCode).ThenBy(x => x.MST).Skip(start).Take(count).ToListAsync();

            var provMap = await Db.MstProvinces.AsNoTracking().ToDictionaryAsync(p => p.ProvinceCode, p => p.ProvinceName);
            var distMap = await Db.MstDistricts.AsNoTracking().ToDictionaryAsync(d => d.DistrictCode, d => d.DistrictName);
            var taxMap = await Db.MstGovTaxIDs.AsNoTracking().ToDictionaryAsync(g => g.GovTaxID, g => g.GovTaxName);

            var list = rows.Select(r =>
            {
                var item = RedactNnt(r);
                if (!string.IsNullOrWhiteSpace(item.ProvinceCode) && provMap.TryGetValue(item.ProvinceCode, out var pn))
                {
                    item.mp_ProvinceCode = item.ProvinceCode;
                    item.mp_ProvinceName = pn;
                }
                if (!string.IsNullOrWhiteSpace(item.DistrictCode) && distMap.TryGetValue(item.DistrictCode, out var dn))
                {
                    item.md_DistrictCode = item.DistrictCode;
                    item.md_DistrictName = dn;
                }
                if (!string.IsNullOrWhiteSpace(item.GovTaxID) && taxMap.TryGetValue(item.GovTaxID, out var gn))
                {
                    item.mgt_GovTaxID = item.GovTaxID;
                    item.mgt_GovTaxName = gn;
                }
                return item;
            }).ToList();

            return ServiceSuccess(new MgRT_Mst_NNT
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Mst_NNT = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_NNT(), CtrlName, nameof(WA_Mst_NNT_Get), tid); }
    }

    [HttpPost]
    public Task<IActionResult> WA_Mst_NNT_Create(MgRQ_Mst_NNT? objRQ_Mst_NNT)
        => CreateNntAsync(objRQ_Mst_NNT, MgErr.Mst_NNT_Create, nameof(WA_Mst_NNT_Create), "APPROVED");

    [HttpPost]
    public Task<IActionResult> WA_Mst_NNT_Registry(MgRQ_Mst_NNT? objRQ_Mst_NNT)
        => CreateNntAsync(objRQ_Mst_NNT, MgErr.Mst_NNT_Registry, nameof(WA_Mst_NNT_Registry), "PENDING");

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_NNT_Add(MgRQ_Mst_NNT? objRQ_Mst_NNT)
        => CreateNntAsync(objRQ_Mst_NNT, MgErr.Mst_NNT_Registry, nameof(WA_RptSv_Mst_NNT_Add), "APPROVED");

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_NNT_AddByUserExist(MgRQ_Mst_NNT? objRQ_Mst_NNT)
        => CreateNntAsync(objRQ_Mst_NNT, MgErr.RptSv_Mst_NNT_AddByUserExist, nameof(WA_RptSv_Mst_NNT_AddByUserExist), "APPROVED");

    [HttpPost]
    public async Task<IActionResult> WA_Mst_NNT_MSTChild_Registry(MgRQ_Mst_NNT? objRQ_Mst_NNT)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_NNT);
        var (token, _, orgId, _) = ExtractHeaders();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var uCode = !string.IsNullOrWhiteSpace(rq.WAUserCode) ? rq.WAUserCode.Trim() : user;
            var sysUser = await Db.SysUserAccounts.AsNoTracking().FirstOrDefaultAsync(x => x.UserCode == uCode)
                ?? throw new MgBizException(MgErr.Sys_User_UserCodeNotFound, $"Không tìm thấy người dùng '{uCode}'.");
            if (sysUser.FlagActive != "1")
                throw new MgBizException(MgErr.Sys_User_FlagActiveNotMatched, $"Người dùng '{uCode}' không hoạt động.");
            if (sysUser.FlagSysAdmin != "1")
                throw new MgBizException(MgErr.Mst_NNT_MSTChild_Registry_InvalidFlagSysAdmin_User, $"Người dùng '{uCode}' không có quyền SysAdmin để đăng ký MST con.");

            if (rq.Mst_NNT != null && string.IsNullOrWhiteSpace(rq.Mst_NNT.MSTParent) && !string.IsNullOrWhiteSpace(sysUser.MST))
                rq.Mst_NNT.MSTParent = sysUser.MST.Trim();
            if (rq.Lst_Mst_NNT != null && !string.IsNullOrWhiteSpace(sysUser.MST))
            {
                foreach (var it in rq.Lst_Mst_NNT)
                {
                    if (string.IsNullOrWhiteSpace(it.MSTParent))
                        it.MSTParent = sysUser.MST.Trim();
                }
            }
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_NNT(), CtrlName, nameof(WA_Mst_NNT_MSTChild_Registry), tid); }

        return await CreateNntAsync(rq, MgErr.Mst_NNT_MSTChild_Registry, nameof(WA_Mst_NNT_MSTChild_Registry), "PENDING");
    }

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_NNT_Calc(MgRQ_Mst_NNT? objRQ_Mst_NNT)
        => CalcNntOrderAsync(objRQ_Mst_NNT, MgErr.Mst_NNT_Registry, nameof(WA_RptSv_Mst_NNT_Calc));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_NNT_CalcByUserExist(MgRQ_Mst_NNT? objRQ_Mst_NNT)
        => CalcNntOrderAsync(objRQ_Mst_NNT, MgErr.RptSv_Mst_NNT_CalcByUserExist, nameof(WA_RptSv_Mst_NNT_CalcByUserExist));

    [HttpPost]
    public Task<IActionResult> WA_Mst_NNT_Update(MgRQ_Mst_NNT? objRQ_Mst_NNT)
        => UpdateNntAsync(objRQ_Mst_NNT, MgErr.Mst_NNT_Update, nameof(WA_Mst_NNT_Update));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_NNT_Update(MgRQ_Mst_NNT? objRQ_Mst_NNT)
        => UpdateNntAsync(objRQ_Mst_NNT, MgErr.RptSv_Mst_NNT_Update, nameof(WA_RptSv_Mst_NNT_Update));

    [HttpPost]
    public Task<IActionResult> WA_Mst_NNT_UpdateRegisterStatus(MgRQ_Mst_NNT? objRQ_Mst_NNT)
        => UpdateRegisterStatusAsync(objRQ_Mst_NNT, MgErr.Mst_NNT_UpdateRegisterStatus, nameof(WA_Mst_NNT_UpdateRegisterStatus));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_NNT_UpdateRegisterStatus(MgRQ_Mst_NNT? objRQ_Mst_NNT)
        => UpdateRegisterStatusAsync(objRQ_Mst_NNT, MgErr.RptSv_Mst_NNT_UpdateRegisterStatus, nameof(WA_RptSv_Mst_NNT_UpdateRegisterStatus));

    [HttpPost]
    public Task<IActionResult> WA_Mst_NNT_Delete(MgRQ_Mst_NNT? objRQ_Mst_NNT)
        => DeleteNntAsync(objRQ_Mst_NNT, MgErr.Mst_NNT_Delete, nameof(WA_Mst_NNT_Delete));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_NNT_Delete(MgRQ_Mst_NNT? objRQ_Mst_NNT)
        => DeleteNntAsync(objRQ_Mst_NNT, MgErr.RptSv_Mst_NNT_Delete, nameof(WA_RptSv_Mst_NNT_Delete));

    [HttpPost]
    public Task<IActionResult> WA_Mst_NNT_CreateForNetwork(MgRQ_Mst_NNT? objRQ_Mst_NNT)
        => CreateForNetworkAsync(objRQ_Mst_NNT, MgErr.Mst_NNT_CreateForNetwork, nameof(WA_Mst_NNT_CreateForNetwork));

    [HttpPost]
    public Task<IActionResult> WA_RptSv_Mst_NNT_CreateForNetwork(MgRQ_Mst_NNT? objRQ_Mst_NNT)
        => CreateForNetworkAsync(objRQ_Mst_NNT, MgErr.RptSv_Mst_NNT_CreateForNetwork, nameof(WA_RptSv_Mst_NNT_CreateForNetwork));

    private async Task<IActionResult> CreateNntAsync(MgRQ_Mst_NNT? bound, string errCode, string actionName, string defaultRegStatus)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstNNT>();
            if (rq.Mst_NNT != null) items.Add(rq.Mst_NNT);
            if (rq.Lst_Mst_NNT != null) items.AddRange(rq.Lst_Mst_NNT);
            if (items.Count == 0)
                throw new MgBizException(errCode, "Thiếu dữ liệu Mst_NNT.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            var created = new List<MstNNT>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var mst = it.MST?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(mst))
                        throw new MgBizException(MgErr.Mst_NNT_InvalidMST_Create, "Thiếu mã số thuế MST.");

                    var fullName = it.NNTFullName?.Trim() ?? "";
                    if (string.IsNullOrWhiteSpace(fullName))
                        throw new MgBizException(MgErr.Mst_NNT_InvalidName_Create, "Thiếu tên doanh nghiệp NNTFullName.");

                    if (await Db.MstNNTs.AnyAsync(x => x.MST == mst)
                        || created.Any(x => string.Equals(x.MST, mst, StringComparison.OrdinalIgnoreCase)))
                        throw new MgBizException(MgErr.Mst_NNT_Exist, $"Doanh nghiệp MST '{mst}' đã tồn tại.");

                    var mstParent = it.MSTParent?.Trim() ?? "";
                    string buCode = mst;
                    string level = "1";
                    if (!string.IsNullOrWhiteSpace(mstParent))
                    {
                        var parent = await Db.MstNNTs.AsNoTracking().FirstOrDefaultAsync(x => x.MST == mstParent && x.FlagActive == "1")
                            ?? created.FirstOrDefault(x => string.Equals(x.MST, mstParent, StringComparison.OrdinalIgnoreCase) && x.FlagActive == "1")
                            ?? throw new MgBizException(MgErr.Mst_NNT_NotFound, $"Không tìm thấy MST cha '{mstParent}' đang hoạt động.");
                        buCode = string.IsNullOrWhiteSpace(parent.MSTBUCode) ? $"{mstParent}.{mst}" : $"{parent.MSTBUCode}.{mst}";
                        level = (int.TryParse(parent.MSTLevel, out var pl) ? pl + 1 : 2).ToString();
                    }

                    var provCode = it.ProvinceCode?.Trim() ?? "";
                    var provName = "";
                    if (!string.IsNullOrWhiteSpace(provCode))
                    {
                        var prov = await Db.MstProvinces.AsNoTracking().FirstOrDefaultAsync(x => x.ProvinceCode == provCode && x.FlagActive == "1")
                            ?? throw new MgBizException(MgErr.Mst_Province_NotFound, $"Không tìm thấy tỉnh/thành '{provCode}' đang hoạt động.");
                        provName = prov.ProvinceName;
                    }

                    var distCode = it.DistrictCode?.Trim() ?? "";
                    var distName = "";
                    if (!string.IsNullOrWhiteSpace(distCode))
                    {
                        var dist = await Db.MstDistricts.AsNoTracking()
                            .FirstOrDefaultAsync(x => x.DistrictCode == distCode && x.FlagActive == "1" && (string.IsNullOrEmpty(provCode) || x.ProvinceCode == provCode))
                            ?? throw new MgBizException(MgErr.Mst_District_NotFound, $"Không tìm thấy quận/huyện '{distCode}' đang hoạt động.");
                        distName = dist.DistrictName;
                    }

                    var dlCode = it.DLCode?.Trim() ?? "";
                    if (!string.IsNullOrWhiteSpace(dlCode))
                    {
                        if (!await Db.MstDealers.AsNoTracking().AnyAsync(x => x.DLCode == dlCode && x.FlagActive == "1"))
                            throw new MgBizException(MgErr.Mst_Dealer_NotFound, $"Không tìm thấy đại lý '{dlCode}' đang hoạt động.");
                    }

                    var govTaxId = it.GovTaxID?.Trim() ?? "";
                    var govTaxName = "";
                    if (!string.IsNullOrWhiteSpace(govTaxId))
                    {
                        var gov = await Db.MstGovTaxIDs.AsNoTracking().FirstOrDefaultAsync(x => x.GovTaxID == govTaxId && x.FlagActive == "1")
                            ?? throw new MgBizException(MgErr.Mst_GovTaxID_NotFound, $"Không tìm thấy cơ quan thuế '{govTaxId}' đang hoạt động.");
                        govTaxName = gov.GovTaxName;
                    }

                    var entity = new MstNNT
                    {
                        TempCode = it.TempCode?.Trim() ?? "",
                        MST = mst,
                        OrgID = string.IsNullOrWhiteSpace(it.OrgID) ? (string.IsNullOrWhiteSpace(rq.OrgID) ? orgId : rq.OrgID.Trim()) : it.OrgID.Trim(),
                        NNTFullName = fullName,
                        NetworkID = string.IsNullOrWhiteSpace(it.NetworkID) ? (string.IsNullOrWhiteSpace(rq.NetworkID) ? netId : rq.NetworkID.Trim()) : it.NetworkID.Trim(),
                        MSTParent = mstParent,
                        MSTBUCode = buCode,
                        MSTBUPattern = $"{buCode}%",
                        MSTLevel = level,
                        ProvinceCode = provCode,
                        mp_ProvinceCode = provCode,
                        mp_ProvinceName = provName,
                        DistrictCode = distCode,
                        md_DistrictCode = distCode,
                        md_DistrictName = distName,
                        DLCode = dlCode,
                        NNTAddress = it.NNTAddress?.Trim() ?? "",
                        NNTMobile = it.NNTMobile?.Trim() ?? "",
                        NNTPhone = it.NNTPhone?.Trim() ?? "",
                        NNTFax = it.NNTFax?.Trim() ?? "",
                        PresentBy = it.PresentBy?.Trim() ?? "",
                        BusinessRegNo = it.BusinessRegNo?.Trim() ?? "",
                        NNTPosition = it.NNTPosition?.Trim() ?? "",
                        PresentIDNo = it.PresentIDNo?.Trim() ?? "",
                        PresentIDType = it.PresentIDType?.Trim() ?? "",
                        GovTaxID = govTaxId,
                        mgt_GovTaxID = govTaxId,
                        mgt_GovTaxName = govTaxName,
                        ContactName = it.ContactName?.Trim() ?? "",
                        ContactPhone = it.ContactPhone?.Trim() ?? "",
                        ContactEmail = it.ContactEmail?.Trim() ?? "",
                        Website = it.Website?.Trim() ?? "",
                        CANumber = it.CANumber?.Trim() ?? "",
                        CAOrg = it.CAOrg?.Trim() ?? "",
                        CAEffDTimeUTCStart = it.CAEffDTimeUTCStart?.Trim() ?? "",
                        CAEffDTimeUTCEnd = it.CAEffDTimeUTCEnd?.Trim() ?? "",
                        PackageCode = it.PackageCode?.Trim() ?? "",
                        CreatedDate = string.IsNullOrWhiteSpace(it.CreatedDate) ? today : it.CreatedDate.Trim(),
                        CreateDTime = string.IsNullOrWhiteSpace(it.CreateDTime) ? now : it.CreateDTime.Trim(),
                        CreateDTimeUTC = now,
                        CreateBy = actor,
                        AccNo = it.AccNo?.Trim() ?? "",
                        AccHolder = it.AccHolder?.Trim() ?? "",
                        BankName = it.BankName?.Trim() ?? "",
                        BizType = it.BizType?.Trim() ?? "",
                        BizFieldCode = it.BizFieldCode?.Trim() ?? "",
                        BizSizeCode = it.BizSizeCode?.Trim() ?? "",
                        RegisterStatus = defaultRegStatus == "PENDING" ? "PENDING" : (string.IsNullOrWhiteSpace(it.RegisterStatus) ? defaultRegStatus : it.RegisterStatus.Trim()),
                        TCTStatus = string.IsNullOrWhiteSpace(it.TCTStatus) ? "ACTIVE" : it.TCTStatus.Trim(),
                        FlagActive = string.IsNullOrWhiteSpace(it.FlagActive) ? "1" : it.FlagActive.Trim(),
                        Remark = it.Remark?.Trim() ?? "",
                        LogoFilePathFull = it.LogoFilePathFull?.Trim() ?? "",
                        DepartmentCode = it.DepartmentCode?.Trim() ?? "",
                        DepartmentName = it.DepartmentName?.Trim() ?? "",
                        UserName = it.UserName?.Trim() ?? "",
                        QtyLicense = it.QtyLicense,
                        CTSPath = it.CTSPath?.Trim() ?? "",
                        NNTType = it.NNTType?.Trim() ?? "",
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    };
                    Db.MstNNTs.Add(entity);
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

            return ServiceSuccess(new MgRT_Mst_NNT
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = created.Count, MyTotal = created.Count },
                Lst_Mst_NNT = created.Select(RedactNnt).ToList()
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_NNT(), CtrlName, actionName, tid); }
    }

    private async Task<IActionResult> CalcNntOrderAsync(MgRQ_Mst_NNT? bound, string errCode, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var nnt = rq.Mst_NNT ?? throw new MgBizException(errCode, "Thiếu thông tin Mst_NNT để tính toán.");
            var mst = nnt.MST?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(mst))
                throw new MgBizException(MgErr.Mst_NNT_InvalidMST_Create, "Thiếu mã số thuế MST.");

            var qty = Math.Max(1, nnt.QtyLicense > 0 ? nnt.QtyLicense : (rq.Inos_LicOrder?.QtyLicense ?? 1));
            var basePrice = 500_000d;
            var gross = qty * basePrice;
            var discountAmt = rq.Inos_LicOrder?.DiscountAmount > 0 ? rq.Inos_LicOrder.DiscountAmount : 0d;
            if (!string.IsNullOrWhiteSpace(rq.Inos_LicOrder?.DiscountCode) && discountAmt <= 0)
                discountAmt = gross * 0.1d;
            var totalCost = Math.Max(0d, gross - discountAmt);
            var commission = Math.Round(totalCost * 0.15d, 2);

            var licOrder = new MgInos_LicOrder
            {
                OrderId = string.IsNullOrWhiteSpace(rq.Inos_LicOrder?.OrderId) ? $"ORD-{mst}-{DateTime.UtcNow:yyyyMMddHHmmss}" : rq.Inos_LicOrder.OrderId,
                PackageCode = string.IsNullOrWhiteSpace(nnt.PackageCode) ? (rq.Inos_LicOrder?.PackageCode ?? "PKG_STD") : nnt.PackageCode,
                QtyLicense = qty,
                TotalCost = totalCost,
                DiscountCode = rq.Inos_LicOrder?.DiscountCode ?? "",
                DiscountAmount = discountAmt,
                DiscountType = rq.Inos_LicOrder?.DiscountType ?? "PERCENT",
                Commission = commission,
                Status = "CALCULATED"
            };

            return ServiceSuccess(new MgRT_Mst_NNT
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_Mst_NNT = new List<MstNNT> { RedactNnt(nnt) },
                Inos_LicOrder = licOrder,
                Lst_Inos_LicOrder = new List<MgInos_LicOrder> { licOrder }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_NNT(), CtrlName, actionName, tid); }
    }

    private async Task<IActionResult> UpdateNntAsync(MgRQ_Mst_NNT? bound, string errCode, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<MstNNT>();
            if (rq.Mst_NNT != null) items.Add(rq.Mst_NNT);
            if (rq.Lst_Mst_NNT != null) items.AddRange(rq.Lst_Mst_NNT);
            if (items.Count == 0)
                throw new MgBizException(errCode, "Thiếu dữ liệu cập nhật Mst_NNT.");

            var colSet = ParseColsSet(rq.Ft_Cols_Upd);
            var hasCols = colSet.Count > 0;
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var updated = new List<MstNNT>();

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                foreach (var it in items)
                {
                    var mst = it.MST?.Trim() ?? "";
                    var existing = await Db.MstNNTs.FirstOrDefaultAsync(x => x.MST == mst)
                        ?? throw new MgBizException(MgErr.Mst_NNT_NotFound, $"Không tìm thấy doanh nghiệp MST '{mst}'.");

                    if (hasCols)
                    {
                        if (HasCol(colSet, "MST_NNT.NNTFULLNAME"))
                        {
                            if (string.IsNullOrWhiteSpace(it.NNTFullName))
                                throw new MgBizException(MgErr.Mst_NNT_InvalidName_Update, "NNTFullName không được rỗng.");
                            existing.NNTFullName = it.NNTFullName.Trim();
                        }
                        if (HasCol(colSet, "MST_NNT.NNTADDRESS")) existing.NNTAddress = (it.NNTAddress ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.NNTMOBILE")) existing.NNTMobile = (it.NNTMobile ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.NNTPHONE")) existing.NNTPhone = (it.NNTPhone ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.NNTFAX")) existing.NNTFax = (it.NNTFax ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.PRESENTBY")) existing.PresentBy = (it.PresentBy ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.BUSINESSREGNO")) existing.BusinessRegNo = (it.BusinessRegNo ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.NNTPOSITION")) existing.NNTPosition = (it.NNTPosition ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.PRESENTIDNO")) existing.PresentIDNo = (it.PresentIDNo ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.PRESENTIDTYPE")) existing.PresentIDType = (it.PresentIDType ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.GOVTAXID"))
                        {
                            var govTaxId = (it.GovTaxID ?? "").Trim();
                            existing.GovTaxID = govTaxId;
                            if (!string.IsNullOrWhiteSpace(govTaxId))
                            {
                                var gov = await Db.MstGovTaxIDs.AsNoTracking().FirstOrDefaultAsync(x => x.GovTaxID == govTaxId && x.FlagActive == "1")
                                    ?? throw new MgBizException(MgErr.Mst_GovTaxID_NotFound, $"Không tìm thấy cơ quan thuế '{govTaxId}' đang hoạt động.");
                                existing.mgt_GovTaxID = gov.GovTaxID;
                                existing.mgt_GovTaxName = gov.GovTaxName;
                            }
                            else
                            {
                                existing.mgt_GovTaxID = "";
                                existing.mgt_GovTaxName = "";
                            }
                        }
                        if (HasCol(colSet, "MST_NNT.PROVINCECODE"))
                        {
                            var provCode = (it.ProvinceCode ?? "").Trim();
                            existing.ProvinceCode = provCode;
                            if (!string.IsNullOrWhiteSpace(provCode))
                            {
                                var prov = await Db.MstProvinces.AsNoTracking().FirstOrDefaultAsync(x => x.ProvinceCode == provCode && x.FlagActive == "1")
                                    ?? throw new MgBizException(MgErr.Mst_Province_NotFound, $"Không tìm thấy tỉnh/thành '{provCode}' đang hoạt động.");
                                existing.mp_ProvinceCode = prov.ProvinceCode;
                                existing.mp_ProvinceName = prov.ProvinceName;
                            }
                            else
                            {
                                existing.mp_ProvinceCode = "";
                                existing.mp_ProvinceName = "";
                            }
                        }
                        if (HasCol(colSet, "MST_NNT.DISTRICTCODE"))
                        {
                            var distCode = (it.DistrictCode ?? "").Trim();
                            existing.DistrictCode = distCode;
                            if (!string.IsNullOrWhiteSpace(distCode))
                            {
                                var dist = await Db.MstDistricts.AsNoTracking()
                                    .FirstOrDefaultAsync(x => x.DistrictCode == distCode && x.FlagActive == "1" && (string.IsNullOrEmpty(existing.ProvinceCode) || x.ProvinceCode == existing.ProvinceCode))
                                    ?? throw new MgBizException(MgErr.Mst_District_NotFound, $"Không tìm thấy quận/huyện '{distCode}' đang hoạt động.");
                                existing.md_DistrictCode = dist.DistrictCode;
                                existing.md_DistrictName = dist.DistrictName;
                            }
                            else
                            {
                                existing.md_DistrictCode = "";
                                existing.md_DistrictName = "";
                            }
                        }
                        if (HasCol(colSet, "MST_NNT.DLCODE"))
                        {
                            var dlCode = (it.DLCode ?? "").Trim();
                            if (!string.IsNullOrWhiteSpace(dlCode)
                                && !await Db.MstDealers.AsNoTracking().AnyAsync(x => x.DLCode == dlCode && x.FlagActive == "1"))
                                throw new MgBizException(MgErr.Mst_Dealer_NotFound, $"Không tìm thấy đại lý '{dlCode}' đang hoạt động.");
                            existing.DLCode = dlCode;
                        }
                        if (HasCol(colSet, "MST_NNT.CONTACTNAME")) existing.ContactName = (it.ContactName ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.CONTACTPHONE")) existing.ContactPhone = (it.ContactPhone ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.CONTACTEMAIL")) existing.ContactEmail = (it.ContactEmail ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.WEBSITE")) existing.Website = (it.Website ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.CANUMBER")) existing.CANumber = (it.CANumber ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.CAORG")) existing.CAOrg = (it.CAOrg ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.CAEFFDTIMEUTCSTART")) existing.CAEffDTimeUTCStart = (it.CAEffDTimeUTCStart ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.CAEFFDTIMEUTCEND")) existing.CAEffDTimeUTCEnd = (it.CAEffDTimeUTCEnd ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.PACKAGECODE")) existing.PackageCode = (it.PackageCode ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.ACCNO")) existing.AccNo = (it.AccNo ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.ACCHOLDER")) existing.AccHolder = (it.AccHolder ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.BANKNAME")) existing.BankName = (it.BankName ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.BIZTYPE")) existing.BizType = (it.BizType ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.BIZFIELDCODE")) existing.BizFieldCode = (it.BizFieldCode ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.BIZSIZECODE")) existing.BizSizeCode = (it.BizSizeCode ?? "").Trim();
                        if (HasCol(colSet, "MST_NNT.TCTSTATUS") && !string.IsNullOrWhiteSpace(it.TCTStatus)) existing.TCTStatus = it.TCTStatus.Trim();
                        if (HasCol(colSet, "MST_NNT.FLAGACTIVE") && !string.IsNullOrWhiteSpace(it.FlagActive)) existing.FlagActive = it.FlagActive.Trim();
                        if (HasCol(colSet, "MST_NNT.REMARK")) existing.Remark = (it.Remark ?? "").Trim();
                    }
                    else
                    {
                        // Partial update anti-wipe
                        if (!string.IsNullOrWhiteSpace(it.NNTFullName)) existing.NNTFullName = it.NNTFullName.Trim();
                        if (!string.IsNullOrWhiteSpace(it.NNTAddress)) existing.NNTAddress = it.NNTAddress.Trim();
                        if (!string.IsNullOrWhiteSpace(it.NNTMobile)) existing.NNTMobile = it.NNTMobile.Trim();
                        if (!string.IsNullOrWhiteSpace(it.NNTPhone)) existing.NNTPhone = it.NNTPhone.Trim();
                        if (!string.IsNullOrWhiteSpace(it.NNTFax)) existing.NNTFax = it.NNTFax.Trim();
                        if (!string.IsNullOrWhiteSpace(it.PresentBy)) existing.PresentBy = it.PresentBy.Trim();
                        if (!string.IsNullOrWhiteSpace(it.BusinessRegNo)) existing.BusinessRegNo = it.BusinessRegNo.Trim();
                        if (!string.IsNullOrWhiteSpace(it.NNTPosition)) existing.NNTPosition = it.NNTPosition.Trim();
                        if (!string.IsNullOrWhiteSpace(it.PresentIDNo)) existing.PresentIDNo = it.PresentIDNo.Trim();
                        if (!string.IsNullOrWhiteSpace(it.PresentIDType)) existing.PresentIDType = it.PresentIDType.Trim();
                        if (!string.IsNullOrWhiteSpace(it.GovTaxID))
                        {
                            var govTaxId = it.GovTaxID.Trim();
                            var gov = await Db.MstGovTaxIDs.AsNoTracking().FirstOrDefaultAsync(x => x.GovTaxID == govTaxId && x.FlagActive == "1")
                                ?? throw new MgBizException(MgErr.Mst_GovTaxID_NotFound, $"Không tìm thấy cơ quan thuế '{govTaxId}' đang hoạt động.");
                            existing.GovTaxID = govTaxId;
                            existing.mgt_GovTaxID = gov.GovTaxID;
                            existing.mgt_GovTaxName = gov.GovTaxName;
                        }
                        if (!string.IsNullOrWhiteSpace(it.ProvinceCode))
                        {
                            var provCode = it.ProvinceCode.Trim();
                            var prov = await Db.MstProvinces.AsNoTracking().FirstOrDefaultAsync(x => x.ProvinceCode == provCode && x.FlagActive == "1")
                                ?? throw new MgBizException(MgErr.Mst_Province_NotFound, $"Không tìm thấy tỉnh/thành '{provCode}' đang hoạt động.");
                            existing.ProvinceCode = provCode;
                            existing.mp_ProvinceCode = prov.ProvinceCode;
                            existing.mp_ProvinceName = prov.ProvinceName;
                        }
                        if (!string.IsNullOrWhiteSpace(it.DistrictCode))
                        {
                            var distCode = it.DistrictCode.Trim();
                            var dist = await Db.MstDistricts.AsNoTracking()
                                .FirstOrDefaultAsync(x => x.DistrictCode == distCode && x.FlagActive == "1" && (string.IsNullOrEmpty(existing.ProvinceCode) || x.ProvinceCode == existing.ProvinceCode))
                                ?? throw new MgBizException(MgErr.Mst_District_NotFound, $"Không tìm thấy quận/huyện '{distCode}' đang hoạt động.");
                            existing.DistrictCode = distCode;
                            existing.md_DistrictCode = dist.DistrictCode;
                            existing.md_DistrictName = dist.DistrictName;
                        }
                        if (!string.IsNullOrWhiteSpace(it.DLCode))
                        {
                            var dlCode = it.DLCode.Trim();
                            if (!await Db.MstDealers.AsNoTracking().AnyAsync(x => x.DLCode == dlCode && x.FlagActive == "1"))
                                throw new MgBizException(MgErr.Mst_Dealer_NotFound, $"Không tìm thấy đại lý '{dlCode}' đang hoạt động.");
                            existing.DLCode = dlCode;
                        }
                        if (!string.IsNullOrWhiteSpace(it.ContactName)) existing.ContactName = it.ContactName.Trim();
                        if (!string.IsNullOrWhiteSpace(it.ContactPhone)) existing.ContactPhone = it.ContactPhone.Trim();
                        if (!string.IsNullOrWhiteSpace(it.ContactEmail)) existing.ContactEmail = it.ContactEmail.Trim();
                        if (!string.IsNullOrWhiteSpace(it.Website)) existing.Website = it.Website.Trim();
                        if (!string.IsNullOrWhiteSpace(it.CANumber)) existing.CANumber = it.CANumber.Trim();
                        if (!string.IsNullOrWhiteSpace(it.CAOrg)) existing.CAOrg = it.CAOrg.Trim();
                        if (!string.IsNullOrWhiteSpace(it.CAEffDTimeUTCStart)) existing.CAEffDTimeUTCStart = it.CAEffDTimeUTCStart.Trim();
                        if (!string.IsNullOrWhiteSpace(it.CAEffDTimeUTCEnd)) existing.CAEffDTimeUTCEnd = it.CAEffDTimeUTCEnd.Trim();
                        if (!string.IsNullOrWhiteSpace(it.PackageCode)) existing.PackageCode = it.PackageCode.Trim();
                        if (!string.IsNullOrWhiteSpace(it.AccNo)) existing.AccNo = it.AccNo.Trim();
                        if (!string.IsNullOrWhiteSpace(it.AccHolder)) existing.AccHolder = it.AccHolder.Trim();
                        if (!string.IsNullOrWhiteSpace(it.BankName)) existing.BankName = it.BankName.Trim();
                        if (!string.IsNullOrWhiteSpace(it.BizType)) existing.BizType = it.BizType.Trim();
                        if (!string.IsNullOrWhiteSpace(it.BizFieldCode)) existing.BizFieldCode = it.BizFieldCode.Trim();
                        if (!string.IsNullOrWhiteSpace(it.BizSizeCode)) existing.BizSizeCode = it.BizSizeCode.Trim();
                        if (!string.IsNullOrWhiteSpace(it.TCTStatus)) existing.TCTStatus = it.TCTStatus.Trim();
                        if (!string.IsNullOrWhiteSpace(it.FlagActive)) existing.FlagActive = it.FlagActive.Trim();
                        if (!string.IsNullOrWhiteSpace(it.Remark)) existing.Remark = it.Remark.Trim();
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

            return ServiceSuccess(new MgRT_Mst_NNT
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = updated.Count, MyTotal = updated.Count },
                Lst_Mst_NNT = updated.Select(RedactNnt).ToList()
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_NNT(), CtrlName, actionName, tid); }
    }

    private async Task<IActionResult> UpdateRegisterStatusAsync(MgRQ_Mst_NNT? bound, string errCode, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var nnt = rq.Mst_NNT ?? throw new MgBizException(errCode, "Thiếu thông tin Mst_NNT.");
            var mst = nnt.MST?.Trim() ?? "";
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();

            await using var tx = await Db.Database.BeginTransactionAsync();
            MstNNT existing;
            try
            {
                existing = await Db.MstNNTs.FirstOrDefaultAsync(x => x.MST == mst)
                    ?? throw new MgBizException(MgErr.Mst_NNT_NotFound, $"Không tìm thấy doanh nghiệp MST '{mst}'.");

                if (!string.IsNullOrWhiteSpace(nnt.RegisterStatus))
                    existing.RegisterStatus = nnt.RegisterStatus.Trim();
                if (!string.IsNullOrWhiteSpace(nnt.Remark))
                    existing.Remark = nnt.Remark.Trim();
                existing.LogLUDTimeUTC = now;
                existing.LogLUBy = actor;

                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            return ServiceSuccess(new MgRT_Mst_NNT
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_Mst_NNT = new List<MstNNT> { RedactNnt(existing) }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_NNT(), CtrlName, actionName, tid); }
    }

    private async Task<IActionResult> DeleteNntAsync(MgRQ_Mst_NNT? bound, string errCode, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var msts = new List<string>();
            if (!string.IsNullOrWhiteSpace(rq.MST)) msts.Add(rq.MST.Trim());
            if (!string.IsNullOrWhiteSpace(rq.Mst_NNT?.MST)) msts.Add(rq.Mst_NNT.MST.Trim());
            if (rq.Lst_Mst_NNT != null)
                msts.AddRange(rq.Lst_Mst_NNT.Where(x => !string.IsNullOrWhiteSpace(x.MST)).Select(x => x.MST.Trim()));
            msts = msts.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (msts.Count == 0)
                throw new MgBizException(errCode, "Thiếu mã số thuế MST để xóa.");

            await using var tx = await Db.Database.BeginTransactionAsync();
            List<MstNNT> targets;
            try
            {
                targets = await Db.MstNNTs.Where(x => msts.Contains(x.MST)).ToListAsync();
                if (targets.Count == 0)
                    throw new MgBizException(MgErr.Mst_NNT_NotFound, "Không tìm thấy doanh nghiệp MST cần xóa.");

                foreach (var t in targets)
                {
                    if (!string.Equals(t.RegisterStatus, "PENDING", StringComparison.OrdinalIgnoreCase))
                        throw new MgBizException(MgErr.Mst_NNT_RegisterStatusNotMatched, $"Không thể xóa MST '{t.MST}' có trạng thái '{t.RegisterStatus}' (chỉ xóa được khi PENDING).");
                }

                Db.MstNNTs.RemoveRange(targets);
                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            return ServiceSuccess(new MgRT_Mst_NNT
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = targets.Count, MyTotal = targets.Count },
                Lst_Mst_NNT = targets.Select(RedactNnt).ToList()
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_NNT(), CtrlName, actionName, tid); }
    }

    private async Task<IActionResult> CreateForNetworkAsync(MgRQ_Mst_NNT? bound, string errCode, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var nnt = rq.Mst_NNT ?? throw new MgBizException(errCode, "Thiếu thông tin Mst_NNT.");
            var mst = nnt.MST?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(mst))
                throw new MgBizException(MgErr.Mst_NNT_InvalidMST_Create, "Thiếu mã số thuế MST.");
            var fullName = nnt.NNTFullName?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(fullName))
                throw new MgBizException(MgErr.Mst_NNT_InvalidName_Create, "Thiếu tên doanh nghiệp NNTFullName.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var effectiveNet = string.IsNullOrWhiteSpace(nnt.NetworkID) ? (string.IsNullOrWhiteSpace(rq.NetworkID) ? netId : rq.NetworkID.Trim()) : nnt.NetworkID.Trim();
            var effectiveOrg = string.IsNullOrWhiteSpace(nnt.OrgID) ? (string.IsNullOrWhiteSpace(rq.OrgID) ? mst : rq.OrgID.Trim()) : nnt.OrgID.Trim();

            await using var tx = await Db.Database.BeginTransactionAsync();
            MstNNT entity;
            try
            {
                if (await Db.MstNNTs.AnyAsync(x => x.MST == mst))
                    throw new MgBizException(MgErr.Mst_NNT_Exist, $"Doanh nghiệp MST '{mst}' đã tồn tại.");

                entity = new MstNNT
                {
                    MST = mst,
                    OrgID = effectiveOrg,
                    NetworkID = effectiveNet,
                    NNTFullName = fullName,
                    MSTBUCode = mst,
                    MSTBUPattern = $"{mst}%",
                    MSTLevel = "1",
                    ContactName = nnt.ContactName?.Trim() ?? "",
                    ContactPhone = nnt.ContactPhone?.Trim() ?? "",
                    ContactEmail = nnt.ContactEmail?.Trim() ?? "",
                    BizType = nnt.BizType?.Trim() ?? "",
                    BizFieldCode = nnt.BizFieldCode?.Trim() ?? "",
                    BizSizeCode = nnt.BizSizeCode?.Trim() ?? "",
                    RegisterStatus = "APPROVED",
                    TCTStatus = "ACTIVE",
                    FlagActive = "1",
                    Remark = nnt.Remark?.Trim() ?? "",
                    CreateDTimeUTC = now,
                    CreateBy = actor,
                    LogLUDTimeUTC = now,
                    LogLUBy = actor
                };
                Db.MstNNTs.Add(entity);

                if (!await Db.MstSvOrgInNetworks.AnyAsync(x => x.OrgID == effectiveOrg && x.NetworkID == effectiveNet))
                {
                    Db.MstSvOrgInNetworks.Add(new MstSvOrgInNetwork
                    {
                        OrgID = effectiveOrg,
                        NetworkID = effectiveNet,
                        MST = mst,
                        OrgIDSln = effectiveOrg,
                        OrgParent = nnt.MSTParent?.Trim() ?? ""
                    });
                }

                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            return ServiceSuccess(new MgRT_Mst_NNT
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_Mst_NNT = new List<MstNNT> { RedactNnt(entity) }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_NNT(), CtrlName, actionName, tid); }
    }

    private static MstNNT RedactNnt(MstNNT x) => new()
    {
        Id = x.Id,
        TempCode = x.TempCode,
        MST = x.MST,
        OrgID = x.OrgID,
        NNTFullName = x.NNTFullName,
        NetworkID = x.NetworkID,
        MSTParent = x.MSTParent,
        MSTBUCode = x.MSTBUCode,
        MSTBUPattern = x.MSTBUPattern,
        MSTLevel = x.MSTLevel,
        ProvinceCode = x.ProvinceCode,
        DistrictCode = x.DistrictCode,
        DLCode = x.DLCode,
        NNTAddress = x.NNTAddress,
        NNTMobile = x.NNTMobile,
        NNTPhone = x.NNTPhone,
        NNTFax = x.NNTFax,
        PresentBy = x.PresentBy,
        BusinessRegNo = x.BusinessRegNo,
        NNTPosition = x.NNTPosition,
        PresentIDNo = x.PresentIDNo,
        PresentIDType = x.PresentIDType,
        GovTaxID = x.GovTaxID,
        ContactName = x.ContactName,
        ContactPhone = x.ContactPhone,
        ContactEmail = x.ContactEmail,
        Website = x.Website,
        CANumber = x.CANumber,
        CAOrg = x.CAOrg,
        CAEffDTimeUTCStart = x.CAEffDTimeUTCStart,
        CAEffDTimeUTCEnd = x.CAEffDTimeUTCEnd,
        PackageCode = x.PackageCode,
        CreatedDate = x.CreatedDate,
        CreateDTime = x.CreateDTime,
        AccNo = x.AccNo,
        AccHolder = x.AccHolder,
        BankName = x.BankName,
        BizType = x.BizType,
        BizFieldCode = x.BizFieldCode,
        BizSizeCode = x.BizSizeCode,
        RegisterStatus = x.RegisterStatus,
        TCTStatus = x.TCTStatus,
        FlagActive = x.FlagActive,
        Remark = x.Remark,
        LogoFilePathFull = x.LogoFilePathFull,
        mgt_GovTaxID = x.mgt_GovTaxID,
        mgt_GovTaxName = x.mgt_GovTaxName,
        DepartmentCode = x.DepartmentCode,
        DepartmentName = x.DepartmentName,
        UserName = x.UserName,
        mp_ProvinceCode = x.mp_ProvinceCode,
        mp_ProvinceName = x.mp_ProvinceName,
        md_DistrictCode = x.md_DistrictCode,
        md_DistrictName = x.md_DistrictName,
        QtyLicense = x.QtyLicense,
        CTSPath = x.CTSPath,
        CTSPwd = "",
        ipmio_OrderId = x.ipmio_OrderId,
        ipmio_TotalCost = x.ipmio_TotalCost,
        ipmio_Status = x.ipmio_Status,
        ipmio_DiscountCode = x.ipmio_DiscountCode,
        ipmio_DiscountAmount = x.ipmio_DiscountAmount,
        ipmio_DiscountType = x.ipmio_DiscountType,
        ipmio_Commission = x.ipmio_Commission,
        mio_NetworkID = x.mio_NetworkID,
        mio_OrgID = x.mio_OrgID,
        msio_MST = x.msio_MST,
        msio_OrderId = x.msio_OrderId,
        CreateDTimeUTC = x.CreateDTimeUTC,
        CreateBy = x.CreateBy,
        LogLUDTimeUTC = x.LogLUDTimeUTC,
        LogLUBy = x.LogLUBy,
        NNTType = x.NNTType,
        UserPassword = "",
        UserPasswordRepeat = ""
    };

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
