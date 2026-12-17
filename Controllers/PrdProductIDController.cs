using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 PrdProductIDController &amp; OS_PrdCenter_PrdProductIDController — Quản lý Định danh Sản phẩm / Serial (Prd_ProductID).
/// </summary>
[Authorize(Policy = "ApiMutation")]
public class PrdProductIDController : MgApiControllerBase
{
    private const string CtrlName = "PrdProductID";
    public PrdProductIDController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpPost]
    [HttpPost("/OS_PrdCenter_PrdProductID/WA_OS_PrdCenter_Prd_ProductID_Get")]
    [HttpGet("/api/v1/mobile-catalog/product-ids")]
    public async Task<IActionResult> WA_Prd_ProductID_Get(MgRQ_Prd_ProductID? objRQ_Prd_ProductID = null)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Prd_ProductID);
        var tid = GetNextTId();
        try
        {
            if (HttpContext?.Request?.Method == "POST")
                CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);

            var q = Db.PrdProductIDs.AsNoTracking().AsQueryable();
            var pid = !string.IsNullOrWhiteSpace(rq.productID) ? rq.productID.Trim() : rq.Prd_ProductID?.ProductID?.Trim();
            if (!string.IsNullOrWhiteSpace(pid)) q = q.Where(x => x.ProductID == pid);
            var spec = !string.IsNullOrWhiteSpace(rq.specCode) ? rq.specCode.Trim() : rq.Prd_ProductID?.SpecCode?.Trim();
            if (!string.IsNullOrWhiteSpace(spec)) q = q.Where(x => x.SpecCode == spec);
            if (!string.IsNullOrWhiteSpace(rq.lotNo)) q = q.Where(x => x.LOTNo == rq.lotNo.Trim());
            if (!string.IsNullOrWhiteSpace(rq.productIDStatus)) q = q.Where(x => x.ProductIDStatus == rq.productIDStatus.Trim());

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).AsNoTracking().ToListAsync();

            return ServiceSuccess(new MgRT_Prd_ProductID
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Prd_ProductID = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Prd_ProductID(), CtrlName, nameof(WA_Prd_ProductID_Get), tid); }
    }

    [HttpPost]
    [HttpPost("/OS_PrdCenter_PrdProductID/WA_OS_PrdCenter_Prd_ProductID_Create")]
    [HttpPost("/api/v1/mobile-catalog/product-ids")]
    public async Task<IActionResult> WA_Prd_ProductID_Create([FromBody] MgRQ_Prd_ProductID? objRQ_Prd_ProductID)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Prd_ProductID);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var items = new List<PrdProductID>();
            if (rq.Prd_ProductID != null) items.Add(rq.Prd_ProductID);
            if (rq.Lst_Prd_ProductID != null) items.AddRange(rq.Lst_Prd_ProductID);
            if (items.Count == 0) throw new MgBizException(MgErrW13.Prd_ProductID_Create, "Thiếu dữ liệu Prd_ProductID.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var created = new List<PrdProductID>();

            foreach (var it in items)
            {
                var pid = it.ProductID?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(pid) || string.IsNullOrWhiteSpace(it.SpecCode))
                    throw new MgBizException(MgErrW13.Prd_ProductID_Create, "ProductID và SpecCode là bắt buộc.");
                if (await Db.PrdProductIDs.AnyAsync(x => x.ProductID == pid))
                    throw new MgBizException(MgErrW13.Prd_ProductID_Exist, $"Serial/ProductID '{pid}' đã tồn tại.");

                it.Id = 0;
                it.ProductID = pid;
                it.SpecCode = it.SpecCode.Trim();
                it.OrgID = string.IsNullOrWhiteSpace(it.OrgID) ? orgId : it.OrgID.Trim();
                if (string.IsNullOrWhiteSpace(it.NetworkProductIDCode)) it.NetworkProductIDCode = pid;
                it.ProductIDStatus = string.IsNullOrWhiteSpace(it.ProductIDStatus) ? "ACTIVE" : it.ProductIDStatus.Trim();
                it.FlagExist = "1";
                it.LogLUDTimeUTC = now;
                it.LogLUBy = actor;
                Db.PrdProductIDs.Add(it);
                created.Add(it);
            }
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Prd_ProductID
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = created.Count, MyTotal = created.Count },
                Lst_Prd_ProductID = created
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Prd_ProductID(), CtrlName, nameof(WA_Prd_ProductID_Create), tid); }
    }

    [HttpPost]
    [HttpPost("/OS_PrdCenter_PrdProductID/WA_OS_PrdCenter_Prd_ProductID_Update")]
    [HttpPut("/api/v1/mobile-catalog/product-ids")]
    public async Task<IActionResult> WA_Prd_ProductID_Update([FromBody] MgRQ_Prd_ProductID? objRQ_Prd_ProductID)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Prd_ProductID);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var it = rq.Prd_ProductID ?? throw new MgBizException(MgErrW13.Prd_ProductID_Update, "Thiếu Prd_ProductID.");
            var pid = it.ProductID?.Trim() ?? "";
            var existing = await Db.PrdProductIDs.FirstOrDefaultAsync(x => x.ProductID == pid)
                ?? throw new MgBizException(MgErrW13.Prd_ProductID_NotFound, $"Không tìm thấy ProductID '{pid}'.");

            var cols = Wave12Helper.ParseColsSet(rq.Ft_Cols_Upd);
            var hasCols = cols.Count > 0;
            if ((!hasCols || Wave12Helper.HasCol(cols, "Prd_ProductID.Buyer")) && !string.IsNullOrWhiteSpace(it.Buyer)) existing.Buyer = it.Buyer.Trim();
            if ((!hasCols || Wave12Helper.HasCol(cols, "Prd_ProductID.LOTNo")) && !string.IsNullOrWhiteSpace(it.LOTNo)) existing.LOTNo = it.LOTNo.Trim();
            if ((!hasCols || Wave12Helper.HasCol(cols, "Prd_ProductID.ProductIDStatus")) && !string.IsNullOrWhiteSpace(it.ProductIDStatus)) existing.ProductIDStatus = it.ProductIDStatus.Trim();
            if ((!hasCols || Wave12Helper.HasCol(cols, "Prd_ProductID.WarrantyStartDate")) && !string.IsNullOrWhiteSpace(it.WarrantyStartDate)) existing.WarrantyStartDate = it.WarrantyStartDate.Trim();
            if ((!hasCols || Wave12Helper.HasCol(cols, "Prd_ProductID.WarrantyExpiredDate")) && !string.IsNullOrWhiteSpace(it.WarrantyExpiredDate)) existing.WarrantyExpiredDate = it.WarrantyExpiredDate.Trim();

            existing.LogLUDTimeUTC = NowUtcStr();
            existing.LogLUBy = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Prd_ProductID
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_Prd_ProductID = [existing]
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Prd_ProductID(), CtrlName, nameof(WA_Prd_ProductID_Update), tid); }
    }

    [HttpPost]
    [HttpPost("/OS_PrdCenter_PrdProductID/WA_OS_PrdCenter_Prd_ProductID_Delete")]
    public async Task<IActionResult> WA_Prd_ProductID_Delete([FromBody] MgRQ_Prd_ProductID? objRQ_Prd_ProductID)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Prd_ProductID);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var pid = (rq.Prd_ProductID?.ProductID ?? rq.productID)?.Trim() ?? "";
            var existing = await Db.PrdProductIDs.FirstOrDefaultAsync(x => x.ProductID == pid)
                ?? throw new MgBizException(MgErrW13.Prd_ProductID_NotFound, $"Không tìm thấy ProductID '{pid}'.");

            Db.PrdProductIDs.Remove(existing);
            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Prd_ProductID
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_Prd_ProductID = [existing]
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Prd_ProductID(), CtrlName, nameof(WA_Prd_ProductID_Delete), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Prd_ProductID_Exist_Active_Get([FromBody] MgRQ_Prd_ProductID? objRQ_Prd_ProductID)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Prd_ProductID);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var list = await Db.PrdProductIDs.AsNoTracking().Where(x => x.FlagExist == "1" && (x.ProductIDStatus == "ACTIVE" || x.ProductIDStatus == "ACTIVATED")).OrderBy(x => x.ProductID).ToListAsync();
            return ServiceSuccess(new MgRT_Prd_ProductID
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = list.Count, MyTotal = list.Count },
                Lst_Prd_ProductID = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Prd_ProductID(), CtrlName, nameof(WA_Prd_ProductID_Exist_Active_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Prd_ProductID_CheckListDB([FromBody] MgRQ_Prd_ProductID? objRQ_Prd_ProductID)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Prd_ProductID);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var pids = (rq.Lst_Prd_ProductID ?? []).Select(x => x.ProductID.Trim()).Where(s => s.Length > 0).ToList();
            if (!string.IsNullOrWhiteSpace(rq.productID)) pids.Add(rq.productID.Trim());
            var list = await Db.PrdProductIDs.AsNoTracking().Where(x => pids.Contains(x.ProductID)).ToListAsync();
            return ServiceSuccess(new MgRT_Prd_ProductID
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = list.Count, MyTotal = list.Count },
                Lst_Prd_ProductID = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Prd_ProductID(), CtrlName, nameof(WA_Prd_ProductID_CheckListDB), tid); }
    }
}
