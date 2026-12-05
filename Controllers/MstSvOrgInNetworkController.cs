using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MstSvOrgInNetworkController.cs (1 POST action) — Khởi tạo tổ chức trong mạng Network (MstSv_OrgInNetwork).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/MstSvOrgInNetworkController.cs &amp; MasterServer.cs
/// </summary>
public class MstSvOrgInNetworkController : MgApiControllerBase
{
    private const string CtrlName = "MstSvOrgInNetwork";

    public MstSvOrgInNetworkController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.MstSvOrgInNetworks.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.NetworkID, kw)
                              || EF.Functions.Like(x.OrgID, kw)
                              || EF.Functions.Like(x.MST, kw)
                              || EF.Functions.Like(x.OrgIDSln, kw)
                              || EF.Functions.Like(x.OrgParent, kw));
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
        ViewBag.Items = await qry.OrderBy(x => x.NetworkID).ThenBy(x => x.OrgID).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_MstSv_OrgInNetwork_Create(MgRQ_MstSv_OrgInNetwork? objRQ_MstSv_OrgInNetwork)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_MstSv_OrgInNetwork);
        var (token, _, hdrOrgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, hdrOrgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);

            var input = rq.MstSv_OrgInNetwork ?? rq.Lst_MstSv_OrgInNetwork?.FirstOrDefault()
                ?? throw new MgBizException(MgErr.MstSv_OrgInNetwork_Create, "Thiếu thông tin MstSv_OrgInNetwork.");

            var netId = (!string.IsNullOrWhiteSpace(input.NetworkID) ? input.NetworkID : rq.NetworkID)?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(netId))
                throw new MgBizException(MgErr.MstSv_OrgInNetwork_Create_InvalidNetworkID, "Thiếu mã NetworkID.");

            var orgParent = input.OrgParent?.Trim() ?? "";
            var parent = await Db.MstSvOrgInNetworks.AsNoTracking()
                .FirstOrDefaultAsync(x => x.NetworkID == netId && x.OrgID == orgParent)
                ?? throw new MgBizException(MgErr.MstSv_OrgInNetwork_NotFound, $"Không tìm thấy tổ chức cha '{orgParent}' trong Network '{netId}'.");

            if (parent.FlagActive != "1")
                throw new MgBizException(MgErr.MstSv_OrgInNetwork_FlagActiveNotMatched, $"Tổ chức cha '{orgParent}' không hoạt động.");

            var orgIdSln = parent.OrgIDSln?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(orgIdSln))
                throw new MgBizException(MgErr.MstSv_OrgInNetwork_Create_InvalidOrgIDSln, $"Tổ chức cha '{orgParent}' chưa có OrgIDSln.");

            var mst = input.MST?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(mst))
                throw new MgBizException(MgErr.MstSv_OrgInNetwork_Create_InvalidMST, "Thiếu mã số thuế MST.");

            var orgId = input.OrgID?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(orgId))
                throw new MgBizException(MgErr.MstSv_OrgInNetwork_Create_InvalidOrgID, "Thiếu mã OrgID.");

            if (await Db.MstSvOrgInNetworks.AnyAsync(x => x.NetworkID == netId && x.OrgID == orgId))
                throw new MgBizException(MgErr.MstSv_OrgInNetwork_Exist, $"Tổ chức '{orgId}' đã tồn tại trong Network '{netId}'.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var entity = new MstSvOrgInNetwork
            {
                NetworkID = netId,
                OrgID = orgId,
                MST = mst,
                OrgIDSln = orgIdSln,
                OrgParent = orgParent,
                FlagActive = "1",
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                Db.MstSvOrgInNetworks.Add(entity);
                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            return ServiceSuccess(new MgRT_MstSv_OrgInNetwork
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_MstSv_OrgInNetwork = new List<MstSvOrgInNetwork> { entity }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_MstSv_OrgInNetwork(), CtrlName, nameof(WA_MstSv_OrgInNetwork_Create), tid); }
    }
}
