using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MstSvMstNetworkController.cs (2 POST actions) — Tra cứu &amp; Khởi tạo Network theo MST (MstSv_Mst_Network &amp; MQ_Mst_Network).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/MstSvMstNetworkController.cs &amp; MasterServer.cs
/// </summary>
public class MstSvMstNetworkController : MgApiControllerBase
{
    private const string CtrlName = "MstSvMstNetwork";

    public MstSvMstNetworkController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? flagActive, int page = 1)
    {
        if (page < 1) page = 1;
        const int pageSize = 20;

        var qry = Db.MstSvNetworks.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.NetworkID, kw)
                              || EF.Functions.Like(x.NetworkName, kw)
                              || EF.Functions.Like(x.MST, kw));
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
        ViewBag.Items = await qry.OrderBy(x => x.NetworkID).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        ViewBag.QueueItems = await Db.MQMstNetworks.AsNoTracking().OrderBy(x => x.NetworkID).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_MstSv_Mst_Network_GetByMST(MgRQ_MstSv_Mst_Network? objRQ_MstSv_Mst_Network)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_MstSv_Mst_Network);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var mst = rq.MstSv_Mst_Network?.MST?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(mst))
                throw new MgBizException(MgErr.MstSv_Mst_Network_GetByMST, "Thiếu MST cần tra cứu Network.");

            var orgNet = await Db.MstSvOrgInNetworks.AsNoTracking()
                .FirstOrDefaultAsync(x => x.MST == mst);

            var networks = new List<MstSvNetwork>();
            var wsUrl = "";

            if (orgNet != null)
            {
                var net = await Db.MstSvNetworks.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.NetworkID == orgNet.NetworkID && x.FlagActive == "1");
                if (net == null)
                    throw new MgBizException(MgErr.MstSv_Mst_Network_GetByMST_NotFound, $"Network '{orgNet.NetworkID}' không tồn tại hoặc không hoạt động.");

                networks.Add(net);
                wsUrl = net.WSUrlAddr;
            }
            else
            {
                var directNets = await Db.MstSvNetworks.AsNoTracking()
                    .Where(x => x.MST == mst && x.FlagActive == "1")
                    .OrderBy(x => x.NetworkID)
                    .ToListAsync();
                networks.AddRange(directNets);
                wsUrl = directNets.FirstOrDefault()?.WSUrlAddr ?? "";
            }

            return ServiceSuccess(new MgRT_MstSv_Mst_Network
            {
                c_K_DT_Sys = BuildSysInfo(tid, wsUrl),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = networks.Count, MyTotal = networks.Count },
                Lst_MstSv_Mst_Network = networks
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_MstSv_Mst_Network(), CtrlName, nameof(WA_MstSv_Mst_Network_GetByMST), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_MstSv_Mst_Network_Gen(MgRQ_MstSv_Mst_Network? objRQ_MstSv_Mst_Network)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_MstSv_Mst_Network);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var mst = rq.MstSv_Mst_Network?.MST?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(mst))
                throw new MgBizException(MgErr.MstSv_Mst_Network_Gen, "Thiếu MST để khởi tạo Network.");

            var nnt = await Db.MstNNTs.FirstOrDefaultAsync(x => x.MST == mst && x.FlagActive == "1")
                ?? throw new MgBizException(MgErr.Mst_NNT_NotFound, $"Không tìm thấy NNT '{mst}' đang hoạt động.");

            var inosUser = await Db.MstSvInosUsers.AsNoTracking().FirstOrDefaultAsync(x => x.MST == mst);
            if (inosUser == null)
                throw new MgBizException(MgErr.MstSv_Mst_Network_Gen_InvalidUser, $"Thiếu tài khoản MstSv_Inos_User cho MST '{mst}'.");

            var inosOrg = await Db.MstSvInosOrgs.AsNoTracking().FirstOrDefaultAsync(x => x.MST == mst);
            if (inosOrg == null)
                throw new MgBizException(MgErr.MstSv_Mst_Network_Gen_InvalidOrg, $"Thiếu tổ chức MstSv_Inos_Org cho MST '{mst}'.");

            var mq = await Db.MQMstNetworks.AsNoTracking().FirstOrDefaultAsync(x => x.MST == mst);
            if (mq == null || mq.FlagActive != "1")
                throw new MgBizException(MgErr.MstSv_Mst_Network_Gen_InitFail, $"Hàng đợi MQ_Mst_Network cho MST '{mst}' chưa sẵn sàng (FlagActive != 1).");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var targetNetId = !string.IsNullOrWhiteSpace(mq.NetworkID) ? mq.NetworkID : (!string.IsNullOrWhiteSpace(rq.MstSv_Mst_Network?.NetworkID) ? rq.MstSv_Mst_Network.NetworkID.Trim() : netId);

            MstSvNetwork? netEntity;

            await using var tx = await Db.Database.BeginTransactionAsync();
            try
            {
                nnt.RegisterStatus = "FINISH";
                nnt.LogLUDTimeUTC = now;
                nnt.LogLUBy = actor;

                netEntity = await Db.MstSvNetworks.FirstOrDefaultAsync(x => x.NetworkID == targetNetId);
                if (netEntity == null)
                {
                    netEntity = new MstSvNetwork
                    {
                        NetworkID = targetNetId,
                        NetworkName = string.IsNullOrWhiteSpace(mq.NetworkName) ? nnt.NNTFullName : mq.NetworkName,
                        WSUrlAddr = string.IsNullOrWhiteSpace(mq.WSUrlAddr) ? "https://miniwms.onrender.com" : mq.WSUrlAddr,
                        DBUrlAddr = mq.DBUrlAddr,
                        FlagActive = "1",
                        MST = mst,
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    };
                    Db.MstSvNetworks.Add(netEntity);
                }

                if (!await Db.MstSvOrgInNetworks.AnyAsync(x => x.MST == mst && x.NetworkID == targetNetId))
                {
                    Db.MstSvOrgInNetworks.Add(new MstSvOrgInNetwork
                    {
                        NetworkID = targetNetId,
                        OrgID = string.IsNullOrWhiteSpace(nnt.OrgID) ? orgId : nnt.OrgID,
                        MST = mst,
                        OrgIDSln = "SLN_" + (string.IsNullOrWhiteSpace(nnt.OrgID) ? orgId : nnt.OrgID),
                        OrgParent = "0"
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

            return ServiceSuccess(new MgRT_MstSv_Mst_Network
            {
                c_K_DT_Sys = BuildSysInfo(tid, netEntity.WSUrlAddr),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_MstSv_Mst_Network = new List<MstSvNetwork> { netEntity }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_MstSv_Mst_Network(), CtrlName, nameof(WA_MstSv_Mst_Network_Gen), tid); }
    }
}
