using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 100% LQDMSController.cs (74 POST actions) — Danh mục địa bàn, Sản phẩm/BOM/Giá, Khách hàng, Đối tác,
/// Đơn hàng SR/PD, Khuyến mại, Chính sách hoa hồng, Chi trả hoa hồng/công nợ, Thanh toán &amp; Khách hàng tiềm năng.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/LQDMSController.cs
/// </summary>
public class LQDMSController : MgApiControllerBase
{
    private const string CtrlName = "LQDMS";

    public LQDMSController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    private static SysUserAccount RedactUser(SysUserAccount u) => new()
    {
        Id = u.Id, OrgId = u.OrgId, UserCode = u.UserCode, NetworkID = u.NetworkID, UserName = u.UserName,
        UserPassword = "", PhoneNo = u.PhoneNo, EMail = u.EMail, MST = u.MST, OrganCode = u.OrganCode,
        DepartmentCode = u.DepartmentCode, Position = u.Position, VerificationCode = "", Avatar = u.Avatar,
        UUID = u.UUID, FlagDLAdmin = u.FlagDLAdmin, FlagSysAdmin = u.FlagSysAdmin, FlagNNTAdmin = u.FlagNNTAdmin,
        FlagSaleAdmin = u.FlagSaleAdmin, OrgID = u.OrgID, CustomerCodeSys = u.CustomerCodeSys, CustomerCode = u.CustomerCode,
        CustomerName = u.CustomerName, FlagActive = u.FlagActive, LogLUDTimeUTC = u.LogLUDTimeUTC, LogLUBy = u.LogLUBy,
        ACId = u.ACId, ACAvatar = u.ACAvatar, ACEmail = u.ACEmail, ACLanguage = u.ACLanguage, ACName = u.ACName,
        ACPhone = u.ACPhone, ACTimeZone = u.ACTimeZone
    };

    private async Task<(IActionResult? Denied, string AuthUser)> GuardAuthAsync(MgWARQBase rq)
    {
        var (token, _, orgId, _) = ExtractHeaders();
        var (ok, authUser) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return (AuthorizeFailedJson(), "");
        CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
        return (null, authUser);
    }

    private Task<IActionResult> ExecEntryAsync(string actionName, MgWARQBase rq, Func<string, Task<object>> run)
        => ExecEntryAsync(actionName, rq, (tid, _) => run(tid));

    private async Task<IActionResult> ExecEntryAsync(string actionName, MgWARQBase rq, Func<string, string, Task<object>> run)
    {
        var tid = GetNextTId();
        try
        {
            var (denied, authUser) = await GuardAuthAsync(rq);
            if (denied != null) return denied;
            var data = await run(tid, authUser);
            return PascalJson(BuildOkEntry(data));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    // ========================================================================
    // Razor Admin UI (/LQDMS)
    // ========================================================================
    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? status)
    {
        var qSr = Db.OrdOrderSRs.AsNoTracking().AsQueryable();
        var qPot = Db.MstCustomerPotentials.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qSr = qSr.Where(x => EF.Functions.Like(x.OrderSRNoSys, kw) || EF.Functions.Like(x.CustomerName, kw));
            qPot = qPot.Where(x => EF.Functions.Like(x.DealCode, kw) || EF.Functions.Like(x.mc_CustomerName, kw));
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim();
            qSr = qSr.Where(x => x.OrderStatus == st);
            qPot = qPot.Where(x => x.DealStatus == st);
        }

        ViewBag.Q = q ?? "";
        ViewBag.Status = status ?? "";
        ViewBag.OrderSRs = await qSr.OrderByDescending(x => x.Id).Take(50).ToListAsync();
        ViewBag.Potentials = await qPot.OrderByDescending(x => x.Id).Take(50).ToListAsync();
        ViewBag.Partners = await Db.MstPartners.AsNoTracking().OrderBy(x => x.CustomerCode).Take(30).ToListAsync();
        ViewBag.Policies = await Db.MstCommissionPolicies.AsNoTracking().OrderBy(x => x.CmsPolicyCodeSys).Take(30).ToListAsync();
        ViewBag.DebtPartner = await Db.RptDebtSumOfPartners.AsNoTracking().Take(30).ToListAsync();
        return View();
    }

    // ========================================================================
    // 1–4. Mst_Product (RecommendAndNew Search/Get, Search, Get)
    // ========================================================================
    private async Task<object> QueryProductsAsync(MgRQ_LQDMS_Product rq, string tid, bool singleByCode)
    {
        var q = Db.MstProducts.AsNoTracking().Where(x => x.FlagActive == "1");
        if (!string.IsNullOrWhiteSpace(rq.productCodeBase)) q = q.Where(x => x.ProductCodeBase == rq.productCodeBase.Trim());
        if (!string.IsNullOrWhiteSpace(rq.productCode))
        {
            var codes = SplitStatusList(rq.productCode).Select(c => c).ToList();
            if (codes.Count == 1) q = q.Where(x => x.ProductCode == rq.productCode.Trim());
            else if (codes.Count > 1) q = q.Where(x => codes.Contains(x.ProductCode));
        }
        if (!string.IsNullOrWhiteSpace(rq.productCodeUser)) q = q.Where(x => x.ProductCodeUser == rq.productCodeUser.Trim());
        if (!string.IsNullOrWhiteSpace(rq.productType)) q = q.Where(x => x.ProductType == rq.productType.Trim());
        if (!string.IsNullOrWhiteSpace(rq.productGrpCode)) q = q.Where(x => x.ProductGrpCode == rq.productGrpCode.Trim());
        if (!string.IsNullOrWhiteSpace(rq.productKeyword))
        {
            var kw = $"%{rq.productKeyword.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.ProductCodeUser, kw) || EF.Functions.Like(x.ProductName, kw));
        }
        var (start, count) = ParsePaging(rq);
        if (singleByCode) count = 1;
        var total = await q.CountAsync();
        var list = await q.OrderBy(x => x.ProductCode).Skip(start).Take(count).ToListAsync();
        var pCodes = list.Select(x => x.ProductCode).ToList();
        var boms = pCodes.Count > 0 ? await Db.PrdBOMs.AsNoTracking().Where(x => pCodes.Contains(x.ProductCodeParent) || pCodes.Contains(x.ProductCode)).ToListAsync() : new();
        var attrs = pCodes.Count > 0 ? await Db.PrdAttributes.AsNoTracking().Where(x => pCodes.Contains(x.ProductCode)).ToListAsync() : new();
        var imgs = pCodes.Count > 0 ? await Db.MstProductImages.AsNoTracking().Where(x => pCodes.Contains(x.ProductCode)).ToListAsync() : new();
        var files = pCodes.Count > 0 ? await Db.MstProductFiles.AsNoTracking().Where(x => pCodes.Contains(x.ProductCode)).ToListAsync() : new();
        return new
        {
            c_K_DT_Sys = BuildSysInfo(tid),
            MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
            Lst_Mst_Product = list,
            Lst_Prd_BOM = boms,
            Lst_Prd_Attribute = attrs,
            Lst_Mst_ProductImages = imgs,
            Lst_Mst_ProductFiles = files
        };
    }

    [HttpPost] public async Task<IActionResult> WA_Mst_Product_RecommendAndNew_Search(MgRQ_LQDMS_Product? objRQ_Mst_Product)
    { var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Product); return await ExecEntryAsync(nameof(WA_Mst_Product_RecommendAndNew_Search), rq, tid => QueryProductsAsync(rq, tid, false)); }

    [HttpPost] public async Task<IActionResult> WA_Mst_Product_RecommendAndNew_Get(MgRQ_LQDMS_Product? objRQ_Mst_Product)
    { var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Product); return await ExecEntryAsync(nameof(WA_Mst_Product_RecommendAndNew_Get), rq, tid => QueryProductsAsync(rq, tid, true)); }

    [HttpPost] public async Task<IActionResult> WA_Mst_Product_Search(MgRQ_LQDMS_Product? objRQ_Mst_Product)
    { var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Product); return await ExecEntryAsync(nameof(WA_Mst_Product_Search), rq, tid => QueryProductsAsync(rq, tid, false)); }

    [HttpPost] public async Task<IActionResult> WA_Mst_Product_Get(MgRQ_LQDMS_Product? objRQ_Mst_Product)
    { var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Product); return await ExecEntryAsync(nameof(WA_Mst_Product_Get), rq, tid => QueryProductsAsync(rq, tid, false)); }

    // ========================================================================
    // 5–13. Mst_Customer (Get, Search, Create/Update/Delete, LQDMS_*, SaveForCustomer)
    // ========================================================================
    private async Task<object> QueryCustomersAsync(MgRQ_LQDMS_Customer rq, string tid)
    {
        var q = Db.MstCustomers.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(rq.Mst_Customer?.CustomerCodeSys)) q = q.Where(x => x.CustomerCodeSys == rq.Mst_Customer.CustomerCodeSys.Trim());
        if (!string.IsNullOrWhiteSpace(rq.Mst_Customer?.CustomerCode)) q = q.Where(x => x.CustomerCode == rq.Mst_Customer.CustomerCode.Trim());
        if (!string.IsNullOrWhiteSpace(rq.customerKeyword))
        {
            var kw = $"%{rq.customerKeyword.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.CustomerCode, kw) || EF.Functions.Like(x.CustomerName, kw) || EF.Functions.Like(x.CustomerPhoneNo, kw) || EF.Functions.Like(x.MST, kw));
        }
        if (!string.IsNullOrWhiteSpace(rq.customerType))
        {
            var ct = rq.customerType.Trim();
            if (ct.Equals("ENDUSER", StringComparison.OrdinalIgnoreCase)) q = q.Where(x => x.FlagEndUser == "1");
            else if (ct.Equals("FLAGSUPPLIER", StringComparison.OrdinalIgnoreCase)) q = q.Where(x => x.FlagSupplier == "1");
            else q = q.Where(x => x.CustomerType == ct);
        }
        var (start, count) = ParsePaging(rq);
        var total = await q.CountAsync();
        var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
        return new { c_K_DT_Sys = BuildSysInfo(tid), MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total }, Lst_Mst_Customer = list };
    }

    private async Task<MgRQ_LQDMS_Customer> ReadCustReqAsync(MgRQ_LQDMS_Customer? bound, string? strRQ_Mst_Customer, string? wAUserCode)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        if (!string.IsNullOrWhiteSpace(strRQ_Mst_Customer)) rq = DeserializePreservingOuter(strRQ_Mst_Customer, rq);
        if (!string.IsNullOrWhiteSpace(wAUserCode)) rq.WAUserCode = wAUserCode.Trim();
        return rq;
    }

    private enum CustomerSaveMode { Create, Update, Upsert }

    private async Task<object> UpsertCustomerAsync(MgRQ_LQDMS_Customer rq, string tid, CustomerSaveMode mode)
    {
        var (_, netId, orgId, _) = ExtractHeaders();
        var item = rq.Mst_Customer ?? rq.Lst_Mst_Customer?.FirstOrDefault()
            ?? throw new MgBizException(mode == CustomerSaveMode.Create ? MgErr.LQDMS_Mst_Customer_Create : MgErr.LQDMS_Mst_Customer_Update, "Thiếu thông tin Mst_Customer.");
        var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
        var now = NowUtcStr();
        var sysCode = string.IsNullOrWhiteSpace(item.CustomerCodeSys) ? await NextSeqAsync("CUSTOMERCODESYS", "CUST") : item.CustomerCodeSys.Trim();

        var existing = await Db.MstCustomers.FirstOrDefaultAsync(x => x.CustomerCodeSys == sysCode);
        if (mode == CustomerSaveMode.Create && existing != null)
            throw new MgBizException(MgErr.LQDMS_Mst_Customer_Create, $"Khách hàng '{sysCode}' đã tồn tại.");
        if (mode == CustomerSaveMode.Update && existing == null)
            throw new MgBizException(MgErr.LQDMS_Mst_Customer_Update, $"Không tìm thấy khách hàng '{sysCode}' để cập nhật.");

        if (existing == null)
        {
            item.Id = 0;
            item.CustomerCodeSys = sysCode;
            if (string.IsNullOrWhiteSpace(item.CustomerCode)) item.CustomerCode = sysCode;
            if (string.IsNullOrWhiteSpace(item.NetworkID)) item.NetworkID = netId;
            if (string.IsNullOrWhiteSpace(item.OrgID)) item.OrgID = orgId;
            if (string.IsNullOrWhiteSpace(item.FlagActive)) item.FlagActive = "1";
            item.CreateDTimeUTC = now; item.CreateBy = actor;
            item.LUDTimeUTC = now; item.LUBy = actor;
            item.LogLUDTimeUTC = now; item.LogLUBy = actor;
            Db.MstCustomers.Add(item);
            existing = item;
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(item.CustomerCode)) existing.CustomerCode = item.CustomerCode.Trim();
            if (!string.IsNullOrWhiteSpace(item.CustomerName)) existing.CustomerName = item.CustomerName.Trim();
            if (!string.IsNullOrWhiteSpace(item.CustomerPhoneNo)) existing.CustomerPhoneNo = item.CustomerPhoneNo.Trim();
            if (!string.IsNullOrWhiteSpace(item.CustomerMobilePhone)) existing.CustomerMobilePhone = item.CustomerMobilePhone.Trim();
            if (!string.IsNullOrWhiteSpace(item.CustomerAddress)) existing.CustomerAddress = item.CustomerAddress.Trim();
            if (!string.IsNullOrWhiteSpace(item.CustomerEmail)) existing.CustomerEmail = item.CustomerEmail.Trim();
            if (!string.IsNullOrWhiteSpace(item.MST)) existing.MST = item.MST.Trim();
            if (!string.IsNullOrWhiteSpace(item.AreaCode)) existing.AreaCode = item.AreaCode.Trim();
            if (!string.IsNullOrWhiteSpace(item.ProvinceCode)) existing.ProvinceCode = item.ProvinceCode.Trim();
            if (!string.IsNullOrWhiteSpace(item.DistrictCode)) existing.DistrictCode = item.DistrictCode.Trim();
            if (!string.IsNullOrWhiteSpace(item.WardCode)) existing.WardCode = item.WardCode.Trim();
            if (!string.IsNullOrWhiteSpace(item.FlagActive)) existing.FlagActive = item.FlagActive.Trim();
            existing.LUDTimeUTC = now; existing.LUBy = actor;
            existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
        }
        await Db.SaveChangesAsync();
        return new { c_K_DT_Sys = BuildSysInfo(tid, sysCode), Lst_Mst_Customer = new List<MstCustomer> { existing } };
    }

    private async Task<object> DeleteCustomerAsync(MgRQ_LQDMS_Customer rq, string tid)
    {
        var targets = new List<string>();
        if (!string.IsNullOrWhiteSpace(rq.Mst_Customer?.CustomerCodeSys)) targets.Add(rq.Mst_Customer.CustomerCodeSys.Trim());
        if (rq.Lst_Mst_Customer != null) targets.AddRange(rq.Lst_Mst_Customer.Where(x => !string.IsNullOrWhiteSpace(x.CustomerCodeSys)).Select(x => x.CustomerCodeSys.Trim()));
        if (targets.Count == 0) throw new MgBizException(MgErr.LQDMS_Mst_Customer_Delete, "Thiếu CustomerCodeSys để xóa.");

        var rows = await Db.MstCustomers.Where(x => targets.Contains(x.CustomerCodeSys)).ToListAsync();
        if (rows.Count == 0) throw new MgBizException(MgErr.LQDMS_Mst_Customer_Delete, "Không tìm thấy khách hàng cần xóa.");
        Db.MstCustomers.RemoveRange(rows);
        await Db.SaveChangesAsync();
        return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_Customer = rows };
    }

    [HttpPost] public async Task<IActionResult> WA_Mst_Customer_Get(MgRQ_LQDMS_Customer? objRQ_Mst_Customer)
    { var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Customer); return await ExecEntryAsync(nameof(WA_Mst_Customer_Get), rq, tid => QueryCustomersAsync(rq, tid)); }

    [HttpPost] public async Task<IActionResult> WA_Mst_Customer_Search(MgRQ_LQDMS_Customer? objRQ_Mst_Customer)
    { var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Customer); return await ExecEntryAsync(nameof(WA_Mst_Customer_Search), rq, tid => QueryCustomersAsync(rq, tid)); }

    [HttpPost] public async Task<IActionResult> WA_Mst_Customer_Update(MgRQ_LQDMS_Customer? objRQ_Mst_Customer, string? strRQ_Mst_Customer, string? WAUserCode)
    { var rq = await ReadCustReqAsync(objRQ_Mst_Customer, strRQ_Mst_Customer, WAUserCode); return await ExecEntryAsync(nameof(WA_Mst_Customer_Update), rq, tid => UpsertCustomerAsync(rq, tid, CustomerSaveMode.Update)); }

    [HttpPost] public async Task<IActionResult> WA_Mst_Customer_LQDMS_Update(MgRQ_LQDMS_Customer? objRQ_Mst_Customer, string? strRQ_Mst_Customer, string? WAUserCode)
    { var rq = await ReadCustReqAsync(objRQ_Mst_Customer, strRQ_Mst_Customer, WAUserCode); return await ExecEntryAsync(nameof(WA_Mst_Customer_LQDMS_Update), rq, tid => UpsertCustomerAsync(rq, tid, CustomerSaveMode.Update)); }

    [HttpPost] public async Task<IActionResult> WA_Mst_Customer_Delete(MgRQ_LQDMS_Customer? objRQ_Mst_Customer, string? strRQ_Mst_Customer, string? WAUserCode)
    { var rq = await ReadCustReqAsync(objRQ_Mst_Customer, strRQ_Mst_Customer, WAUserCode); return await ExecEntryAsync(nameof(WA_Mst_Customer_Delete), rq, tid => DeleteCustomerAsync(rq, tid)); }

    [HttpPost] public async Task<IActionResult> WA_Mst_Customer_LQDMS_Delete(MgRQ_LQDMS_Customer? objRQ_Mst_Customer, string? strRQ_Mst_Customer, string? WAUserCode)
    { var rq = await ReadCustReqAsync(objRQ_Mst_Customer, strRQ_Mst_Customer, WAUserCode); return await ExecEntryAsync(nameof(WA_Mst_Customer_LQDMS_Delete), rq, tid => DeleteCustomerAsync(rq, tid)); }

    [HttpPost] public async Task<IActionResult> WA_Mst_Customer_Create(MgRQ_LQDMS_Customer? objRQ_Mst_Customer, string? strRQ_Mst_Customer, string? WAUserCode)
    { var rq = await ReadCustReqAsync(objRQ_Mst_Customer, strRQ_Mst_Customer, WAUserCode); return await ExecEntryAsync(nameof(WA_Mst_Customer_Create), rq, tid => UpsertCustomerAsync(rq, tid, CustomerSaveMode.Create)); }

    [HttpPost] public async Task<IActionResult> WA_Mst_Customer_LQDMS_Create(MgRQ_LQDMS_Customer? objRQ_Mst_Customer, string? strRQ_Mst_Customer, string? WAUserCode)
    { var rq = await ReadCustReqAsync(objRQ_Mst_Customer, strRQ_Mst_Customer, WAUserCode); return await ExecEntryAsync(nameof(WA_Mst_Customer_LQDMS_Create), rq, tid => UpsertCustomerAsync(rq, tid, CustomerSaveMode.Create)); }

    [HttpPost] public async Task<IActionResult> WA_Mst_Customer_SaveForCustomer(MgRQ_LQDMS_Customer? objRQ_Mst_Customer, string? strRQ_Mst_Customer, string? WAUserCode)
    { var rq = await ReadCustReqAsync(objRQ_Mst_Customer, strRQ_Mst_Customer, WAUserCode); return await ExecEntryAsync(nameof(WA_Mst_Customer_SaveForCustomer), rq, tid => UpsertCustomerAsync(rq, tid, CustomerSaveMode.Upsert)); }

    // ========================================================================
    // 14–24, 60–62, 74. Danh mục người dùng, địa bàn, loại/nhóm/nguồn KH, thuế, lĩnh vực, Seq
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Sys_User_Get(MgRQ_LQDMS_Common? objRQ_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_User);
        return await ExecEntryAsync(nameof(WA_Sys_User_Get), rq, async tid =>
        {
            var q = Db.SysUserAccounts.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.userCode)) q = q.Where(x => x.UserCode == rq.userCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.keyword))
            {
                var kw = $"%{rq.keyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.UserCode, kw) || EF.Functions.Like(x.UserName, kw));
            }
            var list = (await q.OrderBy(x => x.UserCode).ToListAsync()).Select(RedactUser).ToList();
            return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Sys_User = list };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_Sys_User_GetForCurrentUser(MgRQ_LQDMS_Common? objRQ_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_User);
        return await ExecEntryAsync(nameof(WA_Sys_User_GetForCurrentUser), rq, async (tid, authUser) =>
        {
            var explicitCode = !string.IsNullOrWhiteSpace(rq.userCode) ? rq.userCode.Trim()
                             : !string.IsNullOrWhiteSpace(rq.WAUserCode) ? rq.WAUserCode.Trim()
                             : null;
            var targetUser = explicitCode ?? authUser;
            if (string.IsNullOrWhiteSpace(targetUser))
                return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Sys_User = Array.Empty<SysUserAccount>() };

            var list = (await Db.SysUserAccounts.AsNoTracking()
                .Where(x => x.UserCode == targetUser || x.EMail == targetUser)
                .ToListAsync()).Select(RedactUser).ToList();
            return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Sys_User = list };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_Sys_User_Saleman_Get(MgRQ_LQDMS_Common? objRQ_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_User);
        return await ExecEntryAsync(nameof(WA_Sys_User_Saleman_Get), rq, async tid =>
        {
            var q = Db.SysUserAccounts.AsNoTracking().Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.keyword))
            {
                var kw = $"%{rq.keyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.UserCode, kw) || EF.Functions.Like(x.UserName, kw));
            }
            var list = (await q.OrderBy(x => x.UserCode).ToListAsync()).Select(RedactUser).ToList();
            return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Sys_User = list };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Area_Get(MgRQ_LQDMS_Common? objLQDMS_RQ_Mst_Area)
    {
        var rq = await ReadRequestOrBoundAsync(objLQDMS_RQ_Mst_Area);
        return await ExecEntryAsync(nameof(WA_Mst_Area_Get), rq, async tid =>
        {
            var q = Db.MstAreas.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.areaCode)) q = q.Where(x => x.AreaCode == rq.areaCode.Trim());
            var list = await q.OrderBy(x => x.AreaCode).ToListAsync();
            return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_Area = list };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Province_Get(MgRQ_LQDMS_Common? objRQ_Mst_Province)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Province);
        return await ExecEntryAsync(nameof(WA_Mst_Province_Get), rq, async tid =>
        {
            var q = Db.MstProvinces.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.provinceCode)) q = q.Where(x => x.ProvinceCode == rq.provinceCode.Trim());
            var list = await q.OrderBy(x => x.ProvinceCode).ToListAsync();
            return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_Province = list };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_District_Get(MgRQ_LQDMS_Common? objRQ_Mst_District)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_District);
        return await ExecEntryAsync(nameof(WA_Mst_District_Get), rq, async tid =>
        {
            var q = Db.MstDistricts.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.provinceCode)) q = q.Where(x => x.ProvinceCode == rq.provinceCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.districtCode)) q = q.Where(x => x.DistrictCode == rq.districtCode.Trim());
            var list = await q.OrderBy(x => x.DistrictCode).ToListAsync();
            return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_District = list };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Ward_Get(MgRQ_LQDMS_Common? objRQ_Mst_Ward)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Ward);
        return await ExecEntryAsync(nameof(WA_Mst_Ward_Get), rq, async tid =>
        {
            var q = Db.MstWards.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.districtCode)) q = q.Where(x => x.DistrictCode == rq.districtCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.wardCode)) q = q.Where(x => x.WardCode == rq.wardCode.Trim());
            var list = await q.OrderBy(x => x.WardCode).ToListAsync();
            return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_Ward = list };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_CustomerType_Get(MgRQ_LQDMS_Common? objRQ_Mst_CustomerType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_CustomerType);
        return await ExecEntryAsync(nameof(WA_Mst_CustomerType_Get), rq, async tid =>
        {
            var q = Db.MstCustomerTypes.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.customerType)) q = q.Where(x => x.CustomerType == rq.customerType.Trim());
            return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_CustomerType = await q.OrderBy(x => x.CustomerType).ToListAsync() };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_CustomerGroup_Get(MgRQ_LQDMS_Common? objRQ_Mst_CustomerGroup)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_CustomerGroup);
        return await ExecEntryAsync(nameof(WA_Mst_CustomerGroup_Get), rq, async tid =>
        {
            var q = Db.MstCustomerGroups.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.customerGrpCode)) q = q.Where(x => x.CustomerGrpCode == rq.customerGrpCode.Trim());
            return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_CustomerGroup = await q.OrderBy(x => x.CustomerGrpCode).ToListAsync() };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_CustomerSource_Get(MgRQ_LQDMS_Common? objRQ_Mst_CustomerSource)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_CustomerSource);
        return await ExecEntryAsync(nameof(WA_Mst_CustomerSource_Get), rq, async tid =>
        {
            var q = Db.MstCustomerSources.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.customerSourceCode)) q = q.Where(x => x.CustomerSourceCode == rq.customerSourceCode.Trim());
            return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_CustomerSource = await q.OrderBy(x => x.CustomerSourceCode).ToListAsync() };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_GovIDType_Get(MgRQ_LQDMS_Common? objRQ_Mst_GovIDType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_GovIDType);
        return await ExecEntryAsync(nameof(WA_Mst_GovIDType_Get), rq, async tid =>
        {
            var q = Db.MstGovIDTypes.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.govIDType)) q = q.Where(x => x.GovIDType == rq.govIDType.Trim());
            return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_GovIDType = await q.OrderBy(x => x.GovIDType).ToListAsync() };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_GovTaxID_Get(MgRQ_LQDMS_Common? objRQ_Mst_GovTaxID)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_GovTaxID);
        return await ExecEntryAsync(nameof(WA_Mst_GovTaxID_Get), rq, async tid =>
        {
            var q = Db.MstGovTaxIDs.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.govTaxID)) q = q.Where(x => x.GovTaxID == rq.govTaxID.Trim());
            return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_GovTaxID = await q.OrderBy(x => x.GovTaxID).ToListAsync() };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_iNOS_Mst_BizField_Get(MgRQ_LQDMS_Common? objRQ_iNOS_Mst_BizField)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_iNOS_Mst_BizField);
        return await ExecEntryAsync(nameof(WA_iNOS_Mst_BizField_Get), rq, async tid =>
        {
            var q = Db.InosMstBizFields.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.bizFieldCode)) q = q.Where(x => x.BizFieldCode == rq.bizFieldCode.Trim());
            return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_iNOS_Mst_BizField = await q.OrderBy(x => x.BizFieldCode).ToListAsync() };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_Seq_Common_Get(MgRQ_Seq_Common? objRQ_Seq_Common)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Seq_Common);
        return await ExecEntryAsync(nameof(WA_Seq_Common_Get), rq, async tid =>
        {
            var seqType = string.IsNullOrWhiteSpace(rq.SequenceType) ? "LQDMSSEQ" : rq.SequenceType.Trim();
            var code = await NextSeqAsync(seqType, seqType.ToUpperInvariant(), rq.Param_Prefix, rq.Param_Postfix);
            return new { c_K_DT_Sys = BuildSysInfo(tid, code), Seq_Common = new { SequenceType = seqType, SequenceCode = code } };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_Seq_Common_Customer_Get(MgRQ_Seq_Common? objRQ_Seq_Common)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Seq_Common);
        return await ExecEntryAsync(nameof(WA_Seq_Common_Customer_Get), rq, async tid =>
        {
            var code = await NextSeqAsync("CUSTOMERCODESYS", "CUST", rq.Param_Prefix, rq.Param_Postfix);
            return new { c_K_DT_Sys = BuildSysInfo(tid, code), Seq_Common = new { SequenceType = "CUSTOMERCODESYS", SequenceCode = code } };
        });
    }

    // ========================================================================
    // 25–31, 59. Ord_OrderSR (Search, Get, Save, Delete, Approve, Cancel, ApprPmt, Generate)
    // ========================================================================
    private async Task<MgRQ_LQDMS_Common> ReadOrderSrReqAsync(MgRQ_LQDMS_Common? bound, string? strRQ_Ord_OrderSR)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        if (!string.IsNullOrWhiteSpace(strRQ_Ord_OrderSR)) rq = DeserializePreservingOuter(strRQ_Ord_OrderSR, rq);
        return rq;
    }

    private async Task<object> QueryOrderSrAsync(MgRQ_LQDMS_Common rq, string tid)
    {
        var q = Db.OrdOrderSRs.AsNoTracking().AsQueryable();
        var noSys = rq.orderNoSys?.Trim() ?? rq.Ord_OrderSR?.OrderSRNoSys?.Trim();
        if (!string.IsNullOrWhiteSpace(noSys)) q = q.Where(x => x.OrderSRNoSys == noSys);
        if (!string.IsNullOrWhiteSpace(rq.orderNo)) q = q.Where(x => EF.Functions.Like(x.OrderNo, $"%{rq.orderNo.Trim()}%"));
        if (!string.IsNullOrWhiteSpace(rq.orderStatus))
        {
            var sts = SplitStatusList(rq.orderStatus);
            if (sts.Count > 0) q = q.Where(x => sts.Contains(x.OrderStatus));
        }
        if (!string.IsNullOrWhiteSpace(rq.customerName)) q = q.Where(x => EF.Functions.Like(x.CustomerName, $"%{rq.customerName.Trim()}%"));
        if (!string.IsNullOrWhiteSpace(rq.keyword))
        {
            var kw = $"%{rq.keyword.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.OrderSRNoSys, kw) || EF.Functions.Like(x.CustomerName, kw));
        }
        var (start, count) = ParsePaging(rq);
        var total = await q.CountAsync();
        var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
        var keys = list.Select(x => x.OrderSRNoSys).ToList();
        var dtls = keys.Count > 0 ? await Db.OrdOrderSRDtls.AsNoTracking().Where(x => keys.Contains(x.OrderSRNoSys)).ToListAsync() : new();
        return new { c_K_DT_Sys = BuildSysInfo(tid), MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total }, Lst_Ord_OrderSR = list, Lst_Ord_OrderSRDtl = dtls };
    }

    [HttpPost] public async Task<IActionResult> WA_Ord_OrderSR_Search(MgRQ_LQDMS_Common? objRQ_Ord_OrderSR)
    { var rq = await ReadRequestOrBoundAsync(objRQ_Ord_OrderSR); return await ExecEntryAsync(nameof(WA_Ord_OrderSR_Search), rq, tid => QueryOrderSrAsync(rq, tid)); }

    [HttpPost] public async Task<IActionResult> WA_Ord_OrderSR_Get(MgRQ_LQDMS_Common? objRQ_Ord_OrderSR)
    { var rq = await ReadRequestOrBoundAsync(objRQ_Ord_OrderSR); return await ExecEntryAsync(nameof(WA_Ord_OrderSR_Get), rq, tid => QueryOrderSrAsync(rq, tid)); }

    [HttpPost]
    public async Task<IActionResult> WA_Ord_OrderSR_Save(MgRQ_LQDMS_Common? objRQ_Ord_OrderSR, string? strRQ_Ord_OrderSR, string? strRQ_Mst_Customer)
    {
        var rq = await ReadOrderSrReqAsync(objRQ_Ord_OrderSR, strRQ_Ord_OrderSR);
        return await ExecEntryAsync(nameof(WA_Ord_OrderSR_Save), rq, async tid =>
        {
            var (_, netId, orgId, _) = ExtractHeaders();
            var hdr = rq.Ord_OrderSR ?? rq.Lst_Ord_OrderSR?.FirstOrDefault()
                ?? throw new MgBizException(MgErr.LQDMS_Ord_OrderSR_Save, "Thiếu thông tin Ord_OrderSR.");
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var noSys = string.IsNullOrWhiteSpace(hdr.OrderSRNoSys) ? await NextSeqAsync("ORDERSR", "SR") : hdr.OrderSRNoSys.Trim();

            var existing = await Db.OrdOrderSRs.FirstOrDefaultAsync(x => x.OrderSRNoSys == noSys);
            if (existing == null)
            {
                hdr.Id = 0;
                hdr.OrderSRNoSys = noSys;
                if (string.IsNullOrWhiteSpace(hdr.OrderNo)) hdr.OrderNo = noSys;
                if (string.IsNullOrWhiteSpace(hdr.NetworkID)) hdr.NetworkID = netId;
                if (string.IsNullOrWhiteSpace(hdr.OrgID)) hdr.OrgID = orgId;
                if (string.IsNullOrWhiteSpace(hdr.OrderStatus)) hdr.OrderStatus = "PENDING";
                hdr.CreateDTimeUTC = now; hdr.CreateBy = actor;
                hdr.LUDTimeUTC = now; hdr.LUBy = actor;
                hdr.LogLUDTimeUTC = now; hdr.LogLUBy = actor;
                Db.OrdOrderSRs.Add(hdr);
                existing = hdr;
            }
            else
            {
                if (existing.OrderStatus is "APPROVE" or "CANCEL")
                    throw new MgBizException(MgErr.LQDMS_Ord_OrderSR_Save, $"Đơn SR '{noSys}' đang ở trạng thái '{existing.OrderStatus}', không thể sửa.");
                if (!string.IsNullOrWhiteSpace(hdr.CustomerCodeSys)) existing.CustomerCodeSys = hdr.CustomerCodeSys;
                if (!string.IsNullOrWhiteSpace(hdr.CustomerName)) existing.CustomerName = hdr.CustomerName;
                if (hdr.TotalValReceivables > 0) existing.TotalValReceivables = hdr.TotalValReceivables;
                if (hdr.TotalValOrderAppr > 0) existing.TotalValOrderAppr = hdr.TotalValOrderAppr;
                if (!string.IsNullOrWhiteSpace(hdr.Remark)) existing.Remark = hdr.Remark;
                existing.LUDTimeUTC = now; existing.LUBy = actor;
                existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
            }

            if (rq.Lst_Ord_OrderSRDtl != null)
            {
                var old = await Db.OrdOrderSRDtls.Where(x => x.OrderSRNoSys == noSys).ToListAsync();
                if (old.Count > 0) Db.OrdOrderSRDtls.RemoveRange(old);
                foreach (var d in rq.Lst_Ord_OrderSRDtl)
                {
                    d.Id = 0; d.OrderSRNoSys = noSys;
                    if (string.IsNullOrWhiteSpace(d.OrgID)) d.OrgID = existing.OrgID;
                    d.LogLUDTimeUTC = now; d.LogLUBy = actor;
                    Db.OrdOrderSRDtls.Add(d);
                }
            }
            await Db.SaveChangesAsync();
            var dtls = await Db.OrdOrderSRDtls.AsNoTracking().Where(x => x.OrderSRNoSys == noSys).ToListAsync();
            return new { c_K_DT_Sys = BuildSysInfo(tid, noSys), Lst_Ord_OrderSR = new List<OrdOrderSR> { existing }, Lst_Ord_OrderSRDtl = dtls };
        });
    }

    private async Task<IActionResult> TransitionOrderSrAsync(MgRQ_LQDMS_Common? bound, string? strRQ_Ord_OrderSR, string actionName, string errCode, Action<OrdOrderSR, string, string> apply)
    {
        var rq = await ReadOrderSrReqAsync(bound, strRQ_Ord_OrderSR);
        return await ExecEntryAsync(actionName, rq, async tid =>
        {
            var noSys = rq.Ord_OrderSR?.OrderSRNoSys?.Trim() ?? rq.Lst_Ord_OrderSR?.FirstOrDefault()?.OrderSRNoSys?.Trim() ?? rq.orderNoSys?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(noSys)) throw new MgBizException(errCode, "Thiếu OrderSRNoSys.");
            var row = await Db.OrdOrderSRs.FirstOrDefaultAsync(x => x.OrderSRNoSys == noSys)
                ?? throw new MgBizException(errCode, $"Không tìm thấy đơn hàng '{noSys}'.");
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            apply(row, actor, now);
            row.LUDTimeUTC = now; row.LUBy = actor;
            row.LogLUDTimeUTC = now; row.LogLUBy = actor;
            await Db.SaveChangesAsync();
            return new { c_K_DT_Sys = BuildSysInfo(tid, noSys), Lst_Ord_OrderSR = new List<OrdOrderSR> { row } };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_Ord_OrderSR_Delete(MgRQ_LQDMS_Common? objRQ_Ord_OrderSR, string? strRQ_Ord_OrderSR)
    {
        var rq = await ReadOrderSrReqAsync(objRQ_Ord_OrderSR, strRQ_Ord_OrderSR);
        return await ExecEntryAsync(nameof(WA_Ord_OrderSR_Delete), rq, async tid =>
        {
            var noSys = rq.Ord_OrderSR?.OrderSRNoSys?.Trim() ?? rq.orderNoSys?.Trim() ?? "";
            var row = await Db.OrdOrderSRs.FirstOrDefaultAsync(x => x.OrderSRNoSys == noSys)
                ?? throw new MgBizException(MgErr.LQDMS_Ord_OrderSR_Get, $"Không tìm thấy đơn hàng '{noSys}'.");
            if (row.OrderStatus is "APPROVE" or "PAID" or "GENERATED")
                throw new MgBizException(MgErr.LQDMS_Ord_OrderSR_Save, $"Không thể xóa đơn hàng '{noSys}' ở trạng thái '{row.OrderStatus}'.");
            var dtls = await Db.OrdOrderSRDtls.Where(x => x.OrderSRNoSys == noSys).ToListAsync();
            if (dtls.Count > 0) Db.OrdOrderSRDtls.RemoveRange(dtls);
            Db.OrdOrderSRs.Remove(row);
            await Db.SaveChangesAsync();
            return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Ord_OrderSR = new List<OrdOrderSR> { row } };
        });
    }

    [HttpPost] public Task<IActionResult> WA_Ord_OrderSR_Approve(MgRQ_LQDMS_Common? objRQ_Ord_OrderSR, string? strRQ_Ord_OrderSR)
        => TransitionOrderSrAsync(objRQ_Ord_OrderSR, strRQ_Ord_OrderSR, nameof(WA_Ord_OrderSR_Approve), MgErr.LQDMS_Ord_OrderSR_Approve, (r, a, n) =>
        {
            if (r.OrderStatus == "CANCEL")
                throw new MgBizException(MgErr.LQDMS_Ord_OrderSR_Approve, $"Không thể duyệt đơn hàng '{r.OrderSRNoSys}' đã hủy.");
            r.OrderStatus = "APPROVE"; r.ApprDTimeUTC = n; r.ApprBy = a;
        });

    [HttpPost] public Task<IActionResult> WA_Ord_OrderSR_Cancel(MgRQ_LQDMS_Common? objRQ_Ord_OrderSR, string? strRQ_Ord_OrderSR)
        => TransitionOrderSrAsync(objRQ_Ord_OrderSR, strRQ_Ord_OrderSR, nameof(WA_Ord_OrderSR_Cancel), MgErr.LQDMS_Ord_OrderSR_Cancel, (r, a, n) =>
        {
            if (r.OrderStatus is "PAID" or "GENERATED")
                throw new MgBizException(MgErr.LQDMS_Ord_OrderSR_Cancel, $"Không thể hủy đơn hàng '{r.OrderSRNoSys}' ở trạng thái '{r.OrderStatus}'.");
            r.OrderStatus = "CANCEL"; r.CancelDTimeUTC = n; r.CancelBy = a;
        });

    [HttpPost] public Task<IActionResult> WA_Ord_OrderSR_ApprPmt(MgRQ_LQDMS_Common? objRQ_Ord_OrderSR, string? strRQ_Ord_OrderSR)
        => TransitionOrderSrAsync(objRQ_Ord_OrderSR, strRQ_Ord_OrderSR, nameof(WA_Ord_OrderSR_ApprPmt), MgErr.LQDMS_Ord_OrderSR_ApprPmt, (r, a, n) =>
        {
            if (r.OrderStatus == "CANCEL")
                throw new MgBizException(MgErr.LQDMS_Ord_OrderSR_ApprPmt, $"Không thể xác nhận thanh toán đơn hàng '{r.OrderSRNoSys}' đã hủy.");
            r.OrderStatus = "PAID"; r.ApprDTimeUTC = n; r.ApprBy = a;
        });

    [HttpPost]
    public async Task<IActionResult> WA_Ord_OrderSR_Generate(MgRQ_LQDMS_Common? objRQ_Ord_OrderSR, string? strRQ_Ord_OrderSR, string? mstnnt, string? osinosuser, string? osinosorg, string? inosmstbiztype, string? inosmstbizfield, string? inoslicorder)
    {
        var rq = await ReadOrderSrReqAsync(objRQ_Ord_OrderSR, strRQ_Ord_OrderSR);
        return await ExecEntryAsync(nameof(WA_Ord_OrderSR_Generate), rq, async tid =>
        {
            var (_, netId, orgId, _) = ExtractHeaders();
            var hdr = rq.Ord_OrderSR ?? rq.Lst_Ord_OrderSR?.FirstOrDefault() ?? new OrdOrderSR();
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var noSys = string.IsNullOrWhiteSpace(hdr.OrderSRNoSys) ? await NextSeqAsync("ORDERSR", "SR") : hdr.OrderSRNoSys.Trim();

            var existing = await Db.OrdOrderSRs.FirstOrDefaultAsync(x => x.OrderSRNoSys == noSys);
            if (existing == null)
            {
                hdr.Id = 0; hdr.OrderSRNoSys = noSys;
                if (string.IsNullOrWhiteSpace(hdr.OrderNo)) hdr.OrderNo = noSys;
                if (string.IsNullOrWhiteSpace(hdr.NetworkID)) hdr.NetworkID = netId;
                if (string.IsNullOrWhiteSpace(hdr.OrgID)) hdr.OrgID = orgId;
                hdr.OrderStatus = "GENERATED";
                hdr.CreateDTimeUTC = now; hdr.CreateBy = actor;
                hdr.LUDTimeUTC = now; hdr.LUBy = actor;
                hdr.LogLUDTimeUTC = now; hdr.LogLUBy = actor;
                Db.OrdOrderSRs.Add(hdr);
                existing = hdr;
            }
            else
            {
                existing.OrderStatus = "GENERATED";
                existing.LUDTimeUTC = now; existing.LUBy = actor;
                existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
            }
            await Db.SaveChangesAsync();
            return new { c_K_DT_Sys = BuildSysInfo(tid, noSys), Lst_Ord_OrderSR = new List<OrdOrderSR> { existing } };
        });
    }

    // ========================================================================
    // 32. WA_Ord_Order_CalcPrm
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Ord_Order_CalcPrm(MgRQ_Ord_Order? objRQ_Ord_Order, string? ordOder)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Ord_Order);
        if (!string.IsNullOrWhiteSpace(ordOder)) rq = DeserializePreservingOuter(ordOder, rq);
        return await ExecEntryAsync(nameof(WA_Ord_Order_CalcPrm), rq, async tid =>
        {
            var lines = rq.Lst_Ord_OrderDtl ?? rq.Ord_Order?.Lst_Ord_OrderDtl ?? new List<MgOrd_OrderLineDto>();
            var promos = await Db.PrmPromotions.AsNoTracking().Where(x => x.PRMStatus == "APPROVE").ToListAsync();
            double total = 0, dc = 0, tax = 0;
            foreach (var d in lines)
            {
                if (d.UnitPrice <= 0 && d.UPrice is > 0) d.UnitPrice = d.UPrice.Value;
                var val = d.Qty * d.UnitPrice;
                d.ValAmount = val;
                if (d.DiscountRate > 0) d.ValDiscount = val * d.DiscountRate / 100.0;
                d.ValTax = Math.Max(0, val - d.ValDiscount) * d.VATRate / 100.0;
                total += val; dc += d.ValDiscount; tax += d.ValTax;
            }
            return new { c_K_DT_Sys = BuildSysInfo(tid), TotalValOrd = total, TotalValDiscount = dc, TotalValTax = tax, TotalValPayment = total - dc + tax, Lst_Ord_OrderDtl = lines, Lst_Prm_Promotion = promos };
        });
    }

    // ========================================================================
    // 33–36. Mst_PrdPrice
    // ========================================================================
    private async Task<object> QueryPrdPriceAsync(MgRQ_LQDMS_Common rq, string tid, string? productTypeFilter = null)
    {
        var q = Db.MstPrdPrices.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(rq.prdPriceCode)) q = q.Where(x => x.PrdPriceCode == rq.prdPriceCode.Trim());
        var list = await q.OrderBy(x => x.PrdPriceCode).ToListAsync();
        var codes = list.Select(x => x.PrdPriceCode).ToList();
        var dtls = codes.Count > 0 ? await Db.MstPrdPriceDtls.AsNoTracking().Where(x => codes.Contains(x.PrdPriceCode)).ToListAsync() : new();
        var prdQ = Db.MstProducts.AsNoTracking().Where(x => x.FlagActive == "1");
        if (!string.IsNullOrWhiteSpace(productTypeFilter)) prdQ = prdQ.Where(x => x.ProductType == productTypeFilter);
        var prds = await prdQ.Take(50).ToListAsync();
        return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_PrdPrice = list, Lst_Mst_PrdPriceDtl = dtls, Lst_Mst_Product = prds };
    }

    [HttpPost] public async Task<IActionResult> WA_Mst_PrdPrice_GetByListCondition(MgRQ_LQDMS_Common? objRQ_Mst_PrdPrice, string? strRQ_Mst_PrdPrice)
    { var rq = await ReadOrderSrReqAsync(objRQ_Mst_PrdPrice, strRQ_Mst_PrdPrice); return await ExecEntryAsync(nameof(WA_Mst_PrdPrice_GetByListCondition), rq, tid => QueryPrdPriceAsync(rq, tid)); }

    [HttpPost] public async Task<IActionResult> WA_Mst_PrdPrice_GetProduct(MgRQ_LQDMS_Common? objRQ_Mst_PrdPrice, string? strRQ_Mst_PrdPrice)
    { var rq = await ReadOrderSrReqAsync(objRQ_Mst_PrdPrice, strRQ_Mst_PrdPrice); return await ExecEntryAsync(nameof(WA_Mst_PrdPrice_GetProduct), rq, tid => QueryPrdPriceAsync(rq, tid)); }

    [HttpPost] public async Task<IActionResult> WA_Mst_PrdPrice_GetProductBOM_Search(MgRQ_LQDMS_Common? objRQ_Mst_PrdPrice, string? strMst_PrdPrice)
    { var rq = await ReadOrderSrReqAsync(objRQ_Mst_PrdPrice, strMst_PrdPrice); return await ExecEntryAsync(nameof(WA_Mst_PrdPrice_GetProductBOM_Search), rq, tid => QueryPrdPriceAsync(rq, tid, "COMBO")); }

    [HttpPost] public async Task<IActionResult> WA_Mst_PrdPrice_GetProductService_Search(MgRQ_LQDMS_Common? objRQ_Mst_PrdPrice, string? strMst_PrdPrice)
    { var rq = await ReadOrderSrReqAsync(objRQ_Mst_PrdPrice, strMst_PrdPrice); return await ExecEntryAsync(nameof(WA_Mst_PrdPrice_GetProductService_Search), rq, tid => QueryPrdPriceAsync(rq, tid, "SERVICE")); }

    // ========================================================================
    // 37–40. OrderType, Partner, IssueVoucher, IssueVoucherDtl
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Mst_OrderType_Get(MgRQ_LQDMS_Common? objRQ_Mst_OrderType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_OrderType);
        return await ExecEntryAsync(nameof(WA_Mst_OrderType_Get), rq, async tid =>
        {
            var q = Db.MstOrderTypes.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.orderType)) q = q.Where(x => x.OrderType == rq.orderType.Trim());
            return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_OrderType = await q.OrderBy(x => x.OrderType).ToListAsync() };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Partner_Get(MgRQ_LQDMS_Common? objRQ_Mst_Partner)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Partner);
        return await ExecEntryAsync(nameof(WA_Mst_Partner_Get), rq, async tid =>
        {
            var q = Db.MstPartners.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.customerCode)) q = q.Where(x => EF.Functions.Like(x.CustomerCode, $"%{rq.customerCode.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.customerName)) q = q.Where(x => EF.Functions.Like(x.CustomerName, $"%{rq.customerName.Trim()}%"));
            return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_Partner = await q.OrderBy(x => x.CustomerCode).ToListAsync() };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_IssueVoucher_Get(MgRQ_LQDMS_Common? objRQ_Mst_IssueVoucher)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_IssueVoucher);
        return await ExecEntryAsync(nameof(WA_Mst_IssueVoucher_Get), rq, async tid =>
        {
            var q = Db.MstIssueVouchers.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.issueCodeSys)) q = q.Where(x => x.IssueCodeSys == rq.issueCodeSys.Trim());
            return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_IssueVoucher = await q.OrderByDescending(x => x.Id).ToListAsync() };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_IssueVoucherDtl_Get(MgRQ_LQDMS_Common? objRQ_Mst_IssueVoucherDtl)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_IssueVoucherDtl);
        return await ExecEntryAsync(nameof(WA_Mst_IssueVoucherDtl_Get), rq, async tid =>
        {
            var q = Db.MstIssueVoucherDtls.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.issueCodeSys)) q = q.Where(x => x.IssueCodeSys == rq.issueCodeSys.Trim());
            return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_IssueVoucherDtl = await q.OrderBy(x => x.Id).ToListAsync() };
        });
    }

    // ========================================================================
    // 41–53. CommissionPolicy, OrderPD, CommissionPmt, DebtPmt, Rpt_DebtSum
    // ========================================================================
    private async Task<object> QueryCommissionPoliciesAsync(MgRQ_LQDMS_Common rq, string tid)
    {
        var q = Db.MstCommissionPolicies.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(rq.cmsPolicyCodeSys)) q = q.Where(x => x.CmsPolicyCodeSys == rq.cmsPolicyCodeSys.Trim());
        if (!string.IsNullOrWhiteSpace(rq.keyword)) q = q.Where(x => EF.Functions.Like(x.CmsPolicyName, $"%{rq.keyword.Trim()}%"));
        var list = await q.OrderBy(x => x.CmsPolicyCodeSys).ToListAsync();
        var codes = list.Select(x => x.CmsPolicyCodeSys).ToList();
        var dtls = codes.Count > 0 ? await Db.MstCommissionPolicyDtls.AsNoTracking().Where(x => codes.Contains(x.CmsPolicyCodeSys)).ToListAsync() : new();
        return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_CommissionPolicy = list, Lst_Mst_CommissionPolicyDtl = dtls };
    }

    [HttpPost] public async Task<IActionResult> WA_Mst_CommissionPolicy_Search(MgRQ_LQDMS_Common? objRQ_Mst_CommissionPolicy)
    { var rq = await ReadRequestOrBoundAsync(objRQ_Mst_CommissionPolicy); return await ExecEntryAsync(nameof(WA_Mst_CommissionPolicy_Search), rq, tid => QueryCommissionPoliciesAsync(rq, tid)); }

    [HttpPost] public async Task<IActionResult> WA_Mst_CommissionPolicy_Get(MgRQ_LQDMS_Common? objRQ_Mst_CommissionPolicy)
    { var rq = await ReadRequestOrBoundAsync(objRQ_Mst_CommissionPolicy); return await ExecEntryAsync(nameof(WA_Mst_CommissionPolicy_Get), rq, tid => QueryCommissionPoliciesAsync(rq, tid)); }

    [HttpPost] public async Task<IActionResult> WA_Mst_CommissionPolicy_GetForOrder(MgRQ_LQDMS_Common? objRQ_Mst_CommissionPolicy)
    { var rq = await ReadRequestOrBoundAsync(objRQ_Mst_CommissionPolicy); return await ExecEntryAsync(nameof(WA_Mst_CommissionPolicy_GetForOrder), rq, tid => QueryCommissionPoliciesAsync(rq, tid)); }

    private async Task<object> QueryOrderPdAsync(MgRQ_LQDMS_Common rq, string tid)
    {
        var q = Db.OrdOrderPDs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(rq.orderPDNoSys)) q = q.Where(x => x.OrderPDNoSys == rq.orderPDNoSys.Trim());
        var list = await q.OrderByDescending(x => x.Id).ToListAsync();
        var keys = list.Select(x => x.OrderPDNoSys).ToList();
        var dtls = keys.Count > 0 ? await Db.OrdOrderPDDtls.AsNoTracking().Where(x => keys.Contains(x.OrderPDNoSys)).ToListAsync() : new();
        return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Ord_OrderPD = list, Lst_Ord_OrderPDDtl = dtls };
    }

    [HttpPost] public async Task<IActionResult> WA_Ord_OrderPD_Search(MgRQ_LQDMS_Common? objRQ_Ord_OrderPD)
    { var rq = await ReadRequestOrBoundAsync(objRQ_Ord_OrderPD); return await ExecEntryAsync(nameof(WA_Ord_OrderPD_Search), rq, tid => QueryOrderPdAsync(rq, tid)); }

    [HttpPost] public async Task<IActionResult> WA_Ord_OrderPD_Get(MgRQ_LQDMS_Common? objRQ_Ord_OrderPD)
    { var rq = await ReadRequestOrBoundAsync(objRQ_Ord_OrderPD); return await ExecEntryAsync(nameof(WA_Ord_OrderPD_Get), rq, tid => QueryOrderPdAsync(rq, tid)); }

    private async Task<object> QueryCommissionPmtAsync(MgRQ_LQDMS_Common rq, string tid)
    {
        var q = Db.CmsCommissionPmts.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(rq.cmsPmtNoSys)) q = q.Where(x => x.CmsPmtNoSys == rq.cmsPmtNoSys.Trim());
        var list = await q.OrderByDescending(x => x.Id).ToListAsync();
        var keys = list.Select(x => x.CmsPmtNoSys).ToList();
        var dtls = keys.Count > 0 ? await Db.CmsCommissionPmtDtls.AsNoTracking().Where(x => keys.Contains(x.CmsPmtNoSys)).ToListAsync() : new();
        return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Cms_CommissionPmt = list, Lst_Cms_CommissionPmtDtl = dtls };
    }

    [HttpPost] public async Task<IActionResult> WA_Cms_CommissionPmt_Search(MgRQ_LQDMS_Common? objRQ_Cms_CommissionPmt)
    { var rq = await ReadRequestOrBoundAsync(objRQ_Cms_CommissionPmt); return await ExecEntryAsync(nameof(WA_Cms_CommissionPmt_Search), rq, tid => QueryCommissionPmtAsync(rq, tid)); }

    [HttpPost] public async Task<IActionResult> WA_Cms_CommissionPmt_Get(MgRQ_LQDMS_Common? objRQ_Cms_CommissionPmt)
    { var rq = await ReadRequestOrBoundAsync(objRQ_Cms_CommissionPmt); return await ExecEntryAsync(nameof(WA_Cms_CommissionPmt_Get), rq, tid => QueryCommissionPmtAsync(rq, tid)); }

    private async Task<object> QueryDebtPmtAsync(MgRQ_LQDMS_Common rq, string tid)
    {
        var q = Db.CmsDebtPmts.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(rq.debtPmtNoSys)) q = q.Where(x => x.DebtPmtNoSys == rq.debtPmtNoSys.Trim());
        var list = await q.OrderByDescending(x => x.Id).ToListAsync();
        var keys = list.Select(x => x.DebtPmtNoSys).ToList();
        var dtls = keys.Count > 0 ? await Db.CmsDebtPmtDtls.AsNoTracking().Where(x => keys.Contains(x.DebtPmtNoSys)).ToListAsync() : new();
        return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Cms_DebtPmt = list, Lst_Cms_DebtPmtDtl = dtls };
    }

    [HttpPost] public async Task<IActionResult> WA_Cms_DebtPmt_Search(MgRQ_LQDMS_Common? objRQ_Cms_DebtPmt)
    { var rq = await ReadRequestOrBoundAsync(objRQ_Cms_DebtPmt); return await ExecEntryAsync(nameof(WA_Cms_DebtPmt_Search), rq, tid => QueryDebtPmtAsync(rq, tid)); }

    [HttpPost] public async Task<IActionResult> WA_Cms_DebtPmt_Get(MgRQ_LQDMS_Common? objRQ_Cms_DebtPmt)
    { var rq = await ReadRequestOrBoundAsync(objRQ_Cms_DebtPmt); return await ExecEntryAsync(nameof(WA_Cms_DebtPmt_Get), rq, tid => QueryDebtPmtAsync(rq, tid)); }

    [HttpPost]
    public async Task<IActionResult> WA_Rpt_DebtSum_OfPartner(MgRQ_LQDMS_Common? objRQ_Rpt_DebtSum_OfPartner)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Rpt_DebtSum_OfPartner);
        return await ExecEntryAsync(nameof(WA_Rpt_DebtSum_OfPartner), rq, async tid =>
        {
            var q = Db.RptDebtSumOfPartners.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.customerCode)) q = q.Where(x => EF.Functions.Like(x.CustomerCode, $"%{rq.customerCode.Trim()}%"));
            return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Rpt_DebtSum_OfPartner = await q.OrderBy(x => x.CustomerCode).ToListAsync() };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_Rpt_DebtSum_OfPartner_Detail(MgRQ_LQDMS_Common? objRQ_Rpt_DebtSum_OfPartner)
        => await WA_Rpt_DebtSum_OfPartner(objRQ_Rpt_DebtSum_OfPartner);

    [HttpPost]
    public async Task<IActionResult> WA_Rpt_DebtSum_OfLQ(MgRQ_LQDMS_Common? objRQ_Rpt_DebtSum_OfLQ)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Rpt_DebtSum_OfLQ);
        return await ExecEntryAsync(nameof(WA_Rpt_DebtSum_OfLQ), rq, async tid =>
        {
            var q = Db.RptDebtSumOfLQs.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.customerCode)) q = q.Where(x => EF.Functions.Like(x.CustomerCode, $"%{rq.customerCode.Trim()}%"));
            return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Rpt_DebtSum_OfLQ = await q.OrderBy(x => x.CustomerCode).ToListAsync() };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_Rpt_DebtSum_OfLQ_Detail(MgRQ_LQDMS_Common? objRQ_Rpt_DebtSum_OfLQ)
        => await WA_Rpt_DebtSum_OfLQ(objRQ_Rpt_DebtSum_OfLQ);

    // ========================================================================
    // 54–58. Pmt_PaymentOrder
    // ========================================================================
    private async Task<object> QueryPaymentOrderAsync(MgRQ_LQDMS_Common rq, string tid)
    {
        var q = Db.PmtPaymentOrders.AsNoTracking().AsQueryable();
        var noSys = rq.pmtOrdNoSys?.Trim() ?? rq.Pmt_PaymentOrder?.PmtOrdNoSys?.Trim();
        if (!string.IsNullOrWhiteSpace(noSys)) q = q.Where(x => x.PmtOrdNoSys == noSys);
        var list = await q.OrderByDescending(x => x.Id).ToListAsync();
        var keys = list.Select(x => x.PmtOrdNoSys).ToList();
        var dtls = keys.Count > 0 ? await Db.PmtPaymentOrderVouchers.AsNoTracking().Where(x => keys.Contains(x.PmtOrdNoSys)).ToListAsync() : new();
        return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Pmt_PaymentOrder = list, Lst_Pmt_PaymentOrderVoucher = dtls };
    }

    [HttpPost] public async Task<IActionResult> WA_Pmt_PaymentOrder_Search(MgRQ_LQDMS_Common? objRQ_Pmt_PaymentOrder)
    { var rq = await ReadRequestOrBoundAsync(objRQ_Pmt_PaymentOrder); return await ExecEntryAsync(nameof(WA_Pmt_PaymentOrder_Search), rq, tid => QueryPaymentOrderAsync(rq, tid)); }

    [HttpPost] public async Task<IActionResult> WA_Pmt_PaymentOrder_Get(MgRQ_LQDMS_Common? objRQ_Pmt_PaymentOrder)
    { var rq = await ReadRequestOrBoundAsync(objRQ_Pmt_PaymentOrder); return await ExecEntryAsync(nameof(WA_Pmt_PaymentOrder_Get), rq, tid => QueryPaymentOrderAsync(rq, tid)); }

    [HttpPost]
    public async Task<IActionResult> WA_Pmt_PaymentOrder_Save(MgRQ_LQDMS_Common? objRQ_Pmt_PaymentOrder, string? strRQ_Pmt_PaymentOrder)
    {
        var rq = await ReadOrderSrReqAsync(objRQ_Pmt_PaymentOrder, strRQ_Pmt_PaymentOrder);
        return await ExecEntryAsync(nameof(WA_Pmt_PaymentOrder_Save), rq, async tid =>
        {
            var (_, netId, orgId, _) = ExtractHeaders();
            var hdr = rq.Pmt_PaymentOrder ?? rq.Lst_Pmt_PaymentOrder?.FirstOrDefault()
                ?? throw new MgBizException(MgErr.DMS_Pmt_PaymentOrder_Save, "Thiếu thông tin Pmt_PaymentOrder.");
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var noSys = string.IsNullOrWhiteSpace(hdr.PmtOrdNoSys) ? await NextSeqAsync("PMTORD", "PMT") : hdr.PmtOrdNoSys.Trim();
            var existing = await Db.PmtPaymentOrders.FirstOrDefaultAsync(x => x.PmtOrdNoSys == noSys);
            if (existing == null)
            {
                hdr.Id = 0; hdr.PmtOrdNoSys = noSys;
                if (string.IsNullOrWhiteSpace(hdr.NetworkID)) hdr.NetworkID = netId;
                if (string.IsNullOrWhiteSpace(hdr.OrgID)) hdr.OrgID = orgId;
                if (string.IsNullOrWhiteSpace(hdr.PmtStatus)) hdr.PmtStatus = "PENDING";
                hdr.CreateDTimeUTC = now; hdr.CreateBy = actor;
                hdr.LogLUDTimeUTC = now; hdr.LogLUBy = actor;
                Db.PmtPaymentOrders.Add(hdr);
                existing = hdr;
            }
            else
            {
                if (hdr.PmtVal > 0) existing.PmtVal = hdr.PmtVal;
                if (!string.IsNullOrWhiteSpace(hdr.Remark)) existing.Remark = hdr.Remark;
                existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
            }
            await Db.SaveChangesAsync();
            return new { c_K_DT_Sys = BuildSysInfo(tid, noSys), Lst_Pmt_PaymentOrder = new List<PmtPaymentOrder> { existing } };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_Pmt_PaymentOrder_Approve(MgRQ_LQDMS_Common? objRQ_Pmt_PaymentOrder, string? strRQ_Pmt_PaymentOrder)
    {
        var rq = await ReadOrderSrReqAsync(objRQ_Pmt_PaymentOrder, strRQ_Pmt_PaymentOrder);
        return await ExecEntryAsync(nameof(WA_Pmt_PaymentOrder_Approve), rq, async tid =>
        {
            var noSys = rq.Pmt_PaymentOrder?.PmtOrdNoSys?.Trim() ?? rq.pmtOrdNoSys?.Trim() ?? "";
            var row = await Db.PmtPaymentOrders.FirstOrDefaultAsync(x => x.PmtOrdNoSys == noSys)
                ?? throw new MgBizException(MgErr.DMS_Pmt_PaymentOrder_Process, $"Không tìm thấy phiếu thu '{noSys}'.");
            if (row.PmtStatus == "CANCEL")
                throw new MgBizException(MgErr.DMS_Pmt_PaymentOrder_Process, $"Không thể duyệt phiếu thu '{noSys}' đã hủy.");
            row.PmtStatus = "APPROVE";
            row.ApprDTimeUTC = NowUtcStr();
            row.ApprBy = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            await Db.SaveChangesAsync();
            return new { c_K_DT_Sys = BuildSysInfo(tid, noSys), Lst_Pmt_PaymentOrder = new List<PmtPaymentOrder> { row } };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_Pmt_PaymentOrder_Cancel(MgRQ_LQDMS_Common? objRQ_Pmt_PaymentOrder, string? strRQ_Pmt_PaymentOrder)
    {
        var rq = await ReadOrderSrReqAsync(objRQ_Pmt_PaymentOrder, strRQ_Pmt_PaymentOrder);
        return await ExecEntryAsync(nameof(WA_Pmt_PaymentOrder_Cancel), rq, async tid =>
        {
            var noSys = rq.Pmt_PaymentOrder?.PmtOrdNoSys?.Trim() ?? rq.pmtOrdNoSys?.Trim() ?? "";
            var row = await Db.PmtPaymentOrders.FirstOrDefaultAsync(x => x.PmtOrdNoSys == noSys)
                ?? throw new MgBizException(MgErr.DMS_Pmt_PaymentOrder_Process, $"Không tìm thấy phiếu thu '{noSys}'.");
            if (row.PmtStatus == "APPROVE")
                throw new MgBizException(MgErr.DMS_Pmt_PaymentOrder_Process, $"Không thể hủy phiếu thu '{noSys}' đã duyệt.");
            row.PmtStatus = "CANCEL";
            row.CancelDTimeUTC = NowUtcStr();
            row.CancelBy = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            await Db.SaveChangesAsync();
            return new { c_K_DT_Sys = BuildSysInfo(tid, noSys), Lst_Pmt_PaymentOrder = new List<PmtPaymentOrder> { row } };
        });
    }

    // ========================================================================
    // 63–69. Mst_Customer_Potential (Search, Get, Save, Delete, Confirmed, Rejected, Closed)
    // ========================================================================
    private async Task<object> QueryPotentialAsync(MgRQ_LQDMS_Common rq, string tid)
    {
        var q = Db.MstCustomerPotentials.AsNoTracking().AsQueryable();
        var deal = rq.dealCode?.Trim() ?? rq.Mst_Customer_Potential?.DealCode?.Trim();
        if (!string.IsNullOrWhiteSpace(deal)) q = q.Where(x => x.DealCode == deal);
        if (!string.IsNullOrWhiteSpace(rq.dealStatus)) q = q.Where(x => x.DealStatus == rq.dealStatus.Trim());
        if (!string.IsNullOrWhiteSpace(rq.keyword))
        {
            var kw = $"%{rq.keyword.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.DealCode, kw) || EF.Functions.Like(x.mc_CustomerName, kw) || EF.Functions.Like(x.Remark, kw));
        }
        var (start, count) = ParsePaging(rq);
        var total = await q.CountAsync();
        var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
        var codes = list.Select(x => x.DealCode).ToList();
        var dtls = codes.Count > 0 ? await Db.MstCustomerPotentialDtls.AsNoTracking().Where(x => codes.Contains(x.DealCode)).OrderBy(x => x.Idx).ToListAsync() : new();
        return new { c_K_DT_Sys = BuildSysInfo(tid), MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total }, Lst_Mst_Customer_Potential = list, Lst_Mst_Customer_PotentialDtl = dtls };
    }

    [HttpPost] public async Task<IActionResult> WA_Mst_Customer_Potential_Search(MgRQ_LQDMS_Common? objRQ_Mst_Customer_Potential)
    { var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Customer_Potential); return await ExecEntryAsync(nameof(WA_Mst_Customer_Potential_Search), rq, tid => QueryPotentialAsync(rq, tid)); }

    [HttpPost] public async Task<IActionResult> WA_Mst_Customer_Potential_Get(MgRQ_LQDMS_Common? objRQ_Mst_Customer_Potential)
    { var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Customer_Potential); return await ExecEntryAsync(nameof(WA_Mst_Customer_Potential_Get), rq, tid => QueryPotentialAsync(rq, tid)); }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Customer_Potential_Save(MgRQ_LQDMS_Common? objRQ_Mst_Customer_Potential, string? strRQ_Mst_Customer_Potential, string? strRQ_Mst_Customer)
    {
        var rq = await ReadOrderSrReqAsync(objRQ_Mst_Customer_Potential, strRQ_Mst_Customer_Potential);
        return await ExecEntryAsync(nameof(WA_Mst_Customer_Potential_Save), rq, async tid =>
        {
            var (_, _, orgId, _) = ExtractHeaders();
            var hdr = rq.Mst_Customer_Potential ?? rq.Lst_Mst_Customer_Potential?.FirstOrDefault()
                ?? throw new MgBizException(MgErr.LQDMS_Mst_Customer_Potential_Save, "Thiếu thông tin Mst_Customer_Potential.");
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var dealCode = string.IsNullOrWhiteSpace(hdr.DealCode) ? await NextSeqAsync("DEALCODE", "DEAL") : hdr.DealCode.Trim();

            var existing = await Db.MstCustomerPotentials.FirstOrDefaultAsync(x => x.DealCode == dealCode);
            if (existing == null)
            {
                hdr.Id = 0; hdr.DealCode = dealCode;
                if (string.IsNullOrWhiteSpace(hdr.OrgID)) hdr.OrgID = orgId;
                if (string.IsNullOrWhiteSpace(hdr.DealStatus)) hdr.DealStatus = "PENDING";
                hdr.CreateDTimeUTC = now; hdr.CreateBy = actor;
                hdr.LogLUDTimeUTC = now; hdr.LogLUBy = actor;
                Db.MstCustomerPotentials.Add(hdr);
                existing = hdr;
            }
            else
            {
                if (hdr.ValContractExpect > 0) existing.ValContractExpect = hdr.ValContractExpect;
                if (!string.IsNullOrWhiteSpace(hdr.Remark)) existing.Remark = hdr.Remark.Trim();
                if (!string.IsNullOrWhiteSpace(hdr.mc_CustomerName)) existing.mc_CustomerName = hdr.mc_CustomerName.Trim();
                if (!string.IsNullOrWhiteSpace(hdr.UserCodeOwner)) existing.UserCodeOwner = hdr.UserCodeOwner.Trim();
                existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
            }

            if (rq.Lst_Mst_Customer_PotentialDtl != null)
            {
                var old = await Db.MstCustomerPotentialDtls.Where(x => x.DealCode == dealCode).ToListAsync();
                if (old.Count > 0) Db.MstCustomerPotentialDtls.RemoveRange(old);
                var idx = 1;
                foreach (var d in rq.Lst_Mst_Customer_PotentialDtl)
                {
                    d.Id = 0; d.DealCode = dealCode;
                    if (d.Idx <= 0) d.Idx = idx;
                    idx++;
                    if (string.IsNullOrWhiteSpace(d.OrgID)) d.OrgID = existing.OrgID;
                    d.LogLUDTimeUTC = now; d.LogLUBy = actor;
                    Db.MstCustomerPotentialDtls.Add(d);
                }
            }
            await Db.SaveChangesAsync();
            var dtls = await Db.MstCustomerPotentialDtls.AsNoTracking().Where(x => x.DealCode == dealCode).OrderBy(x => x.Idx).ToListAsync();
            return new { c_K_DT_Sys = BuildSysInfo(tid, dealCode), Lst_Mst_Customer_Potential = new List<MstCustomerPotential> { existing }, Lst_Mst_Customer_PotentialDtl = dtls };
        });
    }

    private async Task<IActionResult> TransitionPotentialAsync(MgRQ_LQDMS_Common? bound, string? strRQ, string actionName, string errCode, Action<MstCustomerPotential, string, string> apply)
    {
        var rq = await ReadOrderSrReqAsync(bound, strRQ);
        return await ExecEntryAsync(actionName, rq, async tid =>
        {
            var code = rq.Mst_Customer_Potential?.DealCode?.Trim() ?? rq.dealCode?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(code)) throw new MgBizException(errCode, "Thiếu DealCode.");
            var row = await Db.MstCustomerPotentials.FirstOrDefaultAsync(x => x.DealCode == code)
                ?? throw new MgBizException(errCode, $"Không tìm thấy cơ hội '{code}'.");
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "SYSTEM" : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            apply(row, actor, now);
            row.LogLUDTimeUTC = now; row.LogLUBy = actor;
            await Db.SaveChangesAsync();
            return new { c_K_DT_Sys = BuildSysInfo(tid, code), Lst_Mst_Customer_Potential = new List<MstCustomerPotential> { row } };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_Customer_Potential_Delete(MgRQ_LQDMS_Common? objRQ_Mst_Customer_Potential, string? strRQ_Mst_Customer_Potential)
    {
        var rq = await ReadOrderSrReqAsync(objRQ_Mst_Customer_Potential, strRQ_Mst_Customer_Potential);
        return await ExecEntryAsync(nameof(WA_Mst_Customer_Potential_Delete), rq, async tid =>
        {
            var code = rq.Mst_Customer_Potential?.DealCode?.Trim() ?? rq.dealCode?.Trim() ?? "";
            var row = await Db.MstCustomerPotentials.FirstOrDefaultAsync(x => x.DealCode == code)
                ?? throw new MgBizException(MgErr.LQDMS_Mst_Customer_Potential_Get, $"Không tìm thấy cơ hội '{code}'.");
            if (row.DealStatus is "CONFIRMED" or "CLOSED")
                throw new MgBizException(MgErr.LQDMS_Mst_Customer_Potential_Save, $"Không thể xóa cơ hội '{code}' ở trạng thái '{row.DealStatus}'.");
            var dtls = await Db.MstCustomerPotentialDtls.Where(x => x.DealCode == code).ToListAsync();
            if (dtls.Count > 0) Db.MstCustomerPotentialDtls.RemoveRange(dtls);
            Db.MstCustomerPotentials.Remove(row);
            await Db.SaveChangesAsync();
            return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_Customer_Potential = new List<MstCustomerPotential> { row } };
        });
    }

    [HttpPost] public Task<IActionResult> WA_Mst_Customer_Potential_Confirmed(MgRQ_LQDMS_Common? objRQ_Mst_Customer_Potential, string? strRQ_Mst_Customer_Potential)
        => TransitionPotentialAsync(objRQ_Mst_Customer_Potential, strRQ_Mst_Customer_Potential, nameof(WA_Mst_Customer_Potential_Confirmed), MgErr.LQDMS_Mst_Customer_Potential_Confirmed, (r, a, n) =>
        {
            if (r.DealStatus is "CLOSED" or "REJECTED")
                throw new MgBizException(MgErr.LQDMS_Mst_Customer_Potential_Confirmed, $"Không thể xác nhận cơ hội '{r.DealCode}' đang ở trạng thái '{r.DealStatus}'.");
            r.DealStatus = "CONFIRMED"; r.ConfirmedDtimeUTC = n; r.ConfirmedBy = a;
        });

    [HttpPost] public Task<IActionResult> WA_Mst_Customer_Potential_Rejected(MgRQ_LQDMS_Common? objRQ_Mst_Customer_Potential, string? strRQ_Mst_Customer_Potential)
        => TransitionPotentialAsync(objRQ_Mst_Customer_Potential, strRQ_Mst_Customer_Potential, nameof(WA_Mst_Customer_Potential_Rejected), MgErr.LQDMS_Mst_Customer_Potential_Rejected, (r, a, n) =>
        {
            if (r.DealStatus is "CLOSED" or "REJECTED")
                throw new MgBizException(MgErr.LQDMS_Mst_Customer_Potential_Rejected, $"Không thể từ chối cơ hội '{r.DealCode}' đang ở trạng thái '{r.DealStatus}'.");
            r.DealStatus = "REJECTED"; r.RejectedDTimeUTC = n; r.RejectedBy = a;
        });

    [HttpPost] public Task<IActionResult> WA_Mst_Customer_Potential_Closed(MgRQ_LQDMS_Common? objRQ_Mst_Customer_Potential, string? strRQ_Mst_Customer_Potential)
        => TransitionPotentialAsync(objRQ_Mst_Customer_Potential, strRQ_Mst_Customer_Potential, nameof(WA_Mst_Customer_Potential_Closed), MgErr.LQDMS_Mst_Customer_Potential_Closed, (r, a, n) =>
        {
            if (r.DealStatus is "CLOSED" or "REJECTED")
                throw new MgBizException(MgErr.LQDMS_Mst_Customer_Potential_Closed, $"Không thể đóng cơ hội '{r.DealCode}' đang ở trạng thái '{r.DealStatus}'.");
            r.DealStatus = "CLOSED"; r.ClosedDTimeUTC = n; r.ClosedBy = a;
        });

    // ========================================================================
    // 70–73. Prm_Promotion & PromotionMainType / PromotionPrmType
    // ========================================================================
    private async Task<object> QueryPromotionsAsync(MgRQ_Prm_Promotion rq, string tid)
    {
        var q = Db.PrmPromotions.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(rq.PRMCodeSys)) q = q.Where(x => x.PRMCodeSys == rq.PRMCodeSys.Trim());
        if (!string.IsNullOrWhiteSpace(rq.PRMMainType)) q = q.Where(x => x.PRMMainType == rq.PRMMainType.Trim());
        if (!string.IsNullOrWhiteSpace(rq.prmKeyword)) q = q.Where(x => EF.Functions.Like(x.PRMName, $"%{rq.prmKeyword.Trim()}%"));
        var list = await q.OrderByDescending(x => x.Id).ToListAsync();
        return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Prm_Promotion = list };
    }

    [HttpPost] public async Task<IActionResult> WA_Prm_Promotion_Search(MgRQ_Prm_Promotion? objRQ_Prm_Promotion)
    { var rq = await ReadRequestOrBoundAsync(objRQ_Prm_Promotion); return await ExecEntryAsync(nameof(WA_Prm_Promotion_Search), rq, tid => QueryPromotionsAsync(rq, tid)); }

    [HttpPost] public async Task<IActionResult> WA_Prm_Promotion_Get(MgRQ_Prm_Promotion? objRQ_Prm_Promotion)
    { var rq = await ReadRequestOrBoundAsync(objRQ_Prm_Promotion); return await ExecEntryAsync(nameof(WA_Prm_Promotion_Get), rq, tid => QueryPromotionsAsync(rq, tid)); }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_PromotionMainType_Get(MgRQ_LQDMS_Common? objRQ_Mst_PromotionMainType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_PromotionMainType);
        return await ExecEntryAsync(nameof(WA_Mst_PromotionMainType_Get), rq, async tid =>
        {
            var q = Db.MstPromotionMainTypes.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.prmMainType)) q = q.Where(x => x.PRMMainType == rq.prmMainType.Trim());
            return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_PromotionMainType = await q.OrderBy(x => x.PRMMainType).ToListAsync() };
        });
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_PromotionPrmType_Get(MgRQ_LQDMS_Common? objRQ_Mst_PromotionPrmType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_PromotionPrmType);
        return await ExecEntryAsync(nameof(WA_Mst_PromotionPrmType_Get), rq, async tid =>
        {
            var q = Db.MstPromotionPrmTypes.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.prmPrmType)) q = q.Where(x => x.PRMPrmType == rq.prmPrmType.Trim());
            return new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_PromotionPrmType = await q.OrderBy(x => x.PRMPrmType).ToListAsync() };
        });
    }
}
