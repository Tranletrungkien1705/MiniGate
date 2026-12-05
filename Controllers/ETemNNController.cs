using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 100% ETemNNController.cs (30 POST actions) — Truy xuất nguồn gốc, Sự kiện CTE/KDE, GLN, ElasticSearch &amp; Blockchain.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/ETemNNController.cs
/// </summary>
public class ETemNNController : MgApiControllerBase
{
    private const string CtrlName = "ETemNN";

    public ETemNNController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    // ========================================================================
    // Razor Admin UI (/ETemNN)
    // ========================================================================
    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? cte)
    {
        var qry = Db.EventEvents.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.EventNo, kw) || EF.Functions.Like(x.CTECode, kw) || EF.Functions.Like(x.GLNOrgName, kw));
        }
        if (!string.IsNullOrWhiteSpace(cte))
            qry = qry.Where(x => x.CTECode == cte.Trim());

        ViewBag.Q = q ?? "";
        ViewBag.CTE = cte ?? "";
        ViewBag.Events = await qry.OrderByDescending(x => x.Id).Take(100).ToListAsync();
        ViewBag.CTEs = await Db.MstCTEs.AsNoTracking().OrderBy(x => x.CTECode).ToListAsync();
        ViewBag.KDEs = await Db.MstKDEs.AsNoTracking().OrderBy(x => x.KDECode).ToListAsync();
        ViewBag.Farms = await Db.MstFarms.AsNoTracking().OrderBy(x => x.FarmCode).ToListAsync();
        ViewBag.GLNs = await Db.MstGLNs.AsNoTracking().OrderBy(x => x.GLNCode).ToListAsync();
        return View();
    }

    // ========================================================================
    // 1-5. ElasticSearch Event / KDE / NNT endpoints (5 POST actions)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_ELTS_Event_Event_Search(MgRQ_ELTS_Event_Event_Search? objRQ_ELTS_Event_Event_Search)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_ELTS_Event_Event_Search);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.EventEvents.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.ELTSEventId))
                q = q.Where(x => x.ELTSEventId == rq.ELTSEventId.Trim());
            if (!string.IsNullOrWhiteSpace(rq.QueryString))
            {
                var kw = $"%{rq.QueryString.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.EventNo, kw) || EF.Functions.Like(x.CTECode, kw) || EF.Functions.Like(x.CTEDesc, kw) || EF.Functions.Like(x.GLNOrgName, kw));
            }
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            var specs = new List<EventEventSpec>();
            if (rq.FlagIsGetKDE == "1" && list.Count > 0)
            {
                var nos = list.Select(x => x.EventNo).ToList();
                specs = await Db.EventEventSpecs.AsNoTracking().Where(x => nos.Contains(x.EventNo)).ToListAsync();
            }
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Event_Event = list,
                Lst_Event_EventSpec = specs
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_ELTS_Event_Event_Search), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_ELTS_Event_EventSpec_SearchByELTSEventId(MgRQ_ELTS_Event_EventSpec_SearchByELTSEventId? objRQ_ELTS_Event_EventSpec_SearchByELTSEventId)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_ELTS_Event_EventSpec_SearchByELTSEventId);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.EventEventSpecs.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.ELTSEventId))
                q = q.Where(x => x.ELTSEventId == rq.ELTSEventId.Trim());
            if (!string.IsNullOrWhiteSpace(rq.CTECode))
                q = q.Where(x => x.CTECode == rq.CTECode.Trim());
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.Id).Skip(start).Take(count).ToListAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Event_EventSpec = list
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_ELTS_Event_EventSpec_SearchByELTSEventId), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_ELTS_Event_EventSpec_GetByKDEValue(MgRQ_ELTS_Event_EventSpec_GetByKDEValue? objRQ_ELTS_Event_EventSpec_GetByKDEValue, string? strLst_Event_EventSpec)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_ELTS_Event_EventSpec_GetByKDEValue);
        if (!string.IsNullOrWhiteSpace(strLst_Event_EventSpec))
            rq.Lst_Event_EventSpec = TryDeserialize<List<EventEventSpec>>(strLst_Event_EventSpec);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.EventEventSpecs.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.ELTSEventId))
                q = q.Where(x => x.ELTSEventId == rq.ELTSEventId.Trim());
            var kdes = rq.Lst_Event_EventSpec?.Where(x => !string.IsNullOrWhiteSpace(x.KDEValue)).Select(x => x.KDEValue.Trim()).ToList() ?? new();
            if (kdes.Count > 0)
                q = q.Where(x => kdes.Contains(x.KDEValue));
            var list = await q.OrderBy(x => x.Id).Take(200).ToListAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = list.Count, MyTotal = list.Count },
                Lst_Event_EventSpec = list
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_ELTS_Event_EventSpec_GetByKDEValue), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_ELTS_Event_EventSpec_GetByEvenList(MgRQ_ELTS_Event_EventSpec_GetByEvenList? objRQ_ELTS_Event_EventSpec_GetByEvenList, string? strLst_Event_Event)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_ELTS_Event_EventSpec_GetByEvenList);
        if (!string.IsNullOrWhiteSpace(strLst_Event_Event))
            rq.Lst_Event_Event = TryDeserialize<List<EventEvent>>(strLst_Event_Event);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var nos = rq.Lst_Event_Event?.Where(x => !string.IsNullOrWhiteSpace(x.EventNo)).Select(x => x.EventNo.Trim()).ToList() ?? new();
            var q = Db.EventEventSpecs.AsNoTracking();
            if (nos.Count > 0)
                q = q.Where(x => nos.Contains(x.EventNo));
            var list = await q.OrderBy(x => x.Id).Take(500).ToListAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = list.Count, MyTotal = list.Count },
                Lst_Event_EventSpec = list
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_ELTS_Event_EventSpec_GetByEvenList), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_ELTS_Mst_NNT_GetByOrgID(MgRQ_ELTS_Mst_NNT_GetByOrgID? objRQ_ELTS_Mst_NNT_GetByOrgID)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_ELTS_Mst_NNT_GetByOrgID);
        var (_, _, hdrOrgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var targetOrg = !string.IsNullOrWhiteSpace(rq.OrgID) ? rq.OrgID.Trim() : hdrOrgId;
            var q = Db.MstNNTs.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(targetOrg))
                q = q.Where(x => x.OrgID == targetOrg);
            var list = await q.OrderBy(x => x.MST).Take(100).ToListAsync();
            foreach (var n in list) { n.UserPassword = ""; n.UserPasswordRepeat = ""; }
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = list.Count, MyTotal = list.Count },
                Lst_Mst_NNT = list
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_ELTS_Mst_NNT_GetByOrgID), tid)); }
    }

    // ========================================================================
    // 6-8. Event_Event Get / Search / Save (3 POST actions)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Event_Event_Get(MgRQ_Event_Event? objRQ_Event_Event)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Event_Event);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        return await QueryEventsAsync(rq, tid, nameof(WA_Event_Event_Get), true);
    }

    [HttpPost]
    public async Task<IActionResult> WA_Event_Event_Search(MgRQ_Event_Event? objRQ_Event_Event)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Event_Event);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        return await QueryEventsAsync(rq, tid, nameof(WA_Event_Event_Search), false);
    }

    private async Task<IActionResult> QueryEventsAsync(MgRQ_Event_Event rq, string tid, string actionName, bool includeSpecs)
    {
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.EventEvents.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.CTECode))
                q = q.Where(x => x.CTECode == rq.CTECode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.eventNo))
                q = q.Where(x => x.EventNo == rq.eventNo.Trim());
            if (!string.IsNullOrWhiteSpace(rq.datefrom))
                q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.datefrom.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(rq.dateto))
                q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.dateto.Trim()) <= 0);

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            var specs = new List<EventEventSpec>();
            if (includeSpecs && list.Count > 0)
            {
                var nos = list.Select(x => x.EventNo).ToList();
                specs = await Db.EventEventSpecs.AsNoTracking().Where(x => nos.Contains(x.EventNo)).OrderBy(x => x.Id).ToListAsync();
            }
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Event_Event = list,
                Lst_Event_EventSpec = specs
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Event_Event_Save(MgRQ_Event_Event? objRQ_Event_Event, string? strRQEvent_Event)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Event_Event);
        if (!string.IsNullOrWhiteSpace(strRQEvent_Event))
            rq = DeserializePreservingOuter(strRQEvent_Event, rq);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var evt = rq.Event_Event
                ?? throw new MgBizException(MgErr.ETemNN_Event_Event_Save, "Thiếu thông tin Event_Event.");
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var eventNo = string.IsNullOrWhiteSpace(evt.EventNo) ? await NextSeqAsync("EVENTNO", "EVT") : evt.EventNo.Trim();
            var existing = await Db.EventEvents.FirstOrDefaultAsync(x => x.EventNo == eventNo);

            if (rq.FlagIsDelete == "1")
            {
                if (existing == null)
                    throw new MgBizException(MgErr.ETemNN_Event_Event_Get, $"Không tìm thấy sự kiện '{eventNo}'.");
                var oldSpecs = await Db.EventEventSpecs.Where(x => x.EventNo == eventNo).ToListAsync();
                if (oldSpecs.Count > 0) Db.EventEventSpecs.RemoveRange(oldSpecs);
                Db.EventEvents.Remove(existing);
                await Db.SaveChangesAsync();
                return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Event_Event = new[] { existing } }));
            }

            if (existing == null)
            {
                evt.Id = 0;
                evt.EventNo = eventNo;
                if (string.IsNullOrWhiteSpace(evt.NetworkID)) evt.NetworkID = netId;
                if (string.IsNullOrWhiteSpace(evt.OrgID)) evt.OrgID = orgId;
                if (string.IsNullOrWhiteSpace(evt.EventStatus)) evt.EventStatus = "ACTIVE";
                if (string.IsNullOrWhiteSpace(evt.ELTSEventId)) evt.ELTSEventId = $"elts-{eventNo}";
                if (string.IsNullOrWhiteSpace(evt.BlockChainKeyEventIdCurr)) evt.BlockChainKeyEventIdCurr = $"BC_{eventNo}";
                evt.CreateDTimeUTC = now; evt.CreateBy = actor;
                evt.LUDTimeUTC = now; evt.LUBy = actor;
                evt.LogLUDTimeUTC = now; evt.LogLUBy = actor;
                Db.EventEvents.Add(evt);
                existing = evt;
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(evt.CTECode)) existing.CTECode = evt.CTECode;
                if (!string.IsNullOrWhiteSpace(evt.TplVECode)) existing.TplVECode = evt.TplVECode;
                if (!string.IsNullOrWhiteSpace(evt.TplVEDetail)) existing.TplVEDetail = evt.TplVEDetail;
                if (!string.IsNullOrWhiteSpace(evt.UIStyleCode)) existing.UIStyleCode = evt.UIStyleCode;
                if (!string.IsNullOrWhiteSpace(evt.GLNOrgCode)) existing.GLNOrgCode = evt.GLNOrgCode;
                if (!string.IsNullOrWhiteSpace(evt.GLNOrgName)) existing.GLNOrgName = evt.GLNOrgName;
                if (!string.IsNullOrWhiteSpace(evt.GPSLat)) existing.GPSLat = evt.GPSLat;
                if (!string.IsNullOrWhiteSpace(evt.GPSLong)) existing.GPSLong = evt.GPSLong;
                if (!string.IsNullOrWhiteSpace(evt.EventStatus)) existing.EventStatus = evt.EventStatus;
                if (!string.IsNullOrWhiteSpace(evt.Remark)) existing.Remark = evt.Remark;
                existing.LUDTimeUTC = now; existing.LUBy = actor;
                existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
            }

            if (rq.Lst_Event_EventSpec != null)
            {
                var oldSpecs = await Db.EventEventSpecs.Where(x => x.EventNo == eventNo).ToListAsync();
                if (oldSpecs.Count > 0) Db.EventEventSpecs.RemoveRange(oldSpecs);
                foreach (var sp in rq.Lst_Event_EventSpec)
                {
                    sp.Id = 0;
                    sp.EventNo = eventNo;
                    if (string.IsNullOrWhiteSpace(sp.CTECode)) sp.CTECode = existing.CTECode;
                    if (string.IsNullOrWhiteSpace(sp.NetworkID)) sp.NetworkID = existing.NetworkID;
                    if (string.IsNullOrWhiteSpace(sp.ELTSEventId)) sp.ELTSEventId = existing.ELTSEventId;
                    if (string.IsNullOrWhiteSpace(sp.BlockChainKeyEventIdCurr)) sp.BlockChainKeyEventIdCurr = existing.BlockChainKeyEventIdCurr;
                    sp.LogLUDTimeUTC = now; sp.LogLUBy = actor;
                    Db.EventEventSpecs.Add(sp);
                }
            }

            Db.BlEventLogs.Add(new BlEventLog
            {
                key = existing.BlockChainKeyEventIdCurr,
                value = $"{{\"EventNo\":\"{eventNo}\",\"CTECode\":\"{existing.CTECode}\",\"By\":\"{actor}\"}}",
                EventNo = eventNo,
                NetworkID = existing.NetworkID,
                LogLUDTimeUTC = now
            });

            await Db.SaveChangesAsync();
            var specs = await Db.EventEventSpecs.AsNoTracking().Where(x => x.EventNo == eventNo).ToListAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_Event_Event = new[] { existing },
                Lst_Event_EventSpec = specs
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Event_Event_Save), tid)); }
    }

    // ========================================================================
    // 9-22. Master CTE, KDE, CTE_KDE, DataType, Farm, MasterData, GLN, OrgIDMapGLN
    // ========================================================================
    [HttpPost] public Task<IActionResult> WA_Mst_CTE_Search(MgRQ_Mst_CTE? rq) => QueryCteAsync(rq, nameof(WA_Mst_CTE_Search));
    [HttpPost] public Task<IActionResult> WA_Mst_CTE_Get(MgRQ_Mst_CTE? rq) => QueryCteAsync(rq, nameof(WA_Mst_CTE_Get));
    private async Task<IActionResult> QueryCteAsync(MgRQ_Mst_CTE? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstCTEs.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.CTECode)) q = q.Where(x => x.CTECode == rq.CTECode.Trim());
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.CTECode).Skip(start).Take(count).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total }, Lst_Mst_CTE = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost] public Task<IActionResult> WA_Mst_KDE_Search(MgRQ_Mst_KDE? rq) => QueryKdeAsync(rq, nameof(WA_Mst_KDE_Search));
    [HttpPost] public Task<IActionResult> WA_Mst_KDE_Get(MgRQ_Mst_KDE? rq) => QueryKdeAsync(rq, nameof(WA_Mst_KDE_Get));
    private async Task<IActionResult> QueryKdeAsync(MgRQ_Mst_KDE? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstKDEs.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.KDECode)) q = q.Where(x => x.KDECode == rq.KDECode.Trim());
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.KDECode).Skip(start).Take(count).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total }, Lst_Mst_KDE = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost] public Task<IActionResult> WA_CTE_KDE_Get(MgRQ_CTE_KDE? rq) => QueryCteKdeAsync(rq, nameof(WA_CTE_KDE_Get));
    [HttpPost] public Task<IActionResult> WA_CTE_KDE_Search(MgRQ_CTE_KDE? rq) => QueryCteKdeAsync(rq, nameof(WA_CTE_KDE_Search));
    private async Task<IActionResult> QueryCteKdeAsync(MgRQ_CTE_KDE? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.CteKdes.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.CTECode)) q = q.Where(x => x.CTECode == rq.CTECode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.KDECode)) q = q.Where(x => x.KDECode == rq.KDECode.Trim());
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.CTECode).ThenBy(x => x.KDECode).Skip(start).Take(count).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total }, Lst_CTE_KDE = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost] public Task<IActionResult> WA_Mst_DataType_Get(MgRQ_Mst_DataType? rq) => QueryDataTypeAsync(rq, nameof(WA_Mst_DataType_Get));
    [HttpPost] public Task<IActionResult> WA_Mst_DataType_Search(MgRQ_Mst_DataType? rq) => QueryDataTypeAsync(rq, nameof(WA_Mst_DataType_Search));
    private async Task<IActionResult> QueryDataTypeAsync(MgRQ_Mst_DataType? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstDataTypes.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.DataType)) q = q.Where(x => x.DataType == rq.DataType.Trim());
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.DataType).Skip(start).Take(count).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total }, Lst_Mst_DataType = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost] public Task<IActionResult> WA_Mst_Farm_Get(MgRQ_Mst_Farm? rq) => QueryFarmAsync(rq, nameof(WA_Mst_Farm_Get));
    [HttpPost] public Task<IActionResult> WA_Mst_Farm_Search(MgRQ_Mst_Farm? rq) => QueryFarmAsync(rq, nameof(WA_Mst_Farm_Search));
    private async Task<IActionResult> QueryFarmAsync(MgRQ_Mst_Farm? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstFarms.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.FarmCode)) q = q.Where(x => x.FarmCode == rq.FarmCode.Trim());
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.FarmCode).Skip(start).Take(count).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total }, Lst_Mst_Farm = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost] public Task<IActionResult> WA_Mst_MasterData_Get(MgRQ_Mst_MasterData? rq) => QueryMasterDataAsync(rq, nameof(WA_Mst_MasterData_Get));
    [HttpPost] public Task<IActionResult> WA_Mst_MasterData_Search(MgRQ_Mst_MasterData? rq) => QueryMasterDataAsync(rq, nameof(WA_Mst_MasterData_Search));
    private async Task<IActionResult> QueryMasterDataAsync(MgRQ_Mst_MasterData? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstMasterDatas.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.MDCode)) q = q.Where(x => x.MDCode == rq.MDCode.Trim());
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.MDCode).Skip(start).Take(count).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total }, Lst_Mst_MasterData = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    // ========================================================================
    // 23-26. Mst_Product & Mst_Customer Get/Search
    // ========================================================================
    [HttpPost] public Task<IActionResult> WA_Mst_Product_Get(MgRQ_Mst_Product? rq) => QueryProductAsync(rq, nameof(WA_Mst_Product_Get));
    [HttpPost] public Task<IActionResult> WA_Mst_Product_Search(MgRQ_Mst_Product? rq) => QueryProductAsync(rq, nameof(WA_Mst_Product_Search));
    private async Task<IActionResult> QueryProductAsync(MgRQ_Mst_Product? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstProducts.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.productCode))
                q = q.Where(x => x.ProductCode == rq.productCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.productCodeUser))
                q = q.Where(x => x.ProductCodeUser == rq.productCodeUser.Trim());
            if (!string.IsNullOrWhiteSpace(rq.productCodeBase))
                q = q.Where(x => x.ProductCodeBase == rq.productCodeBase.Trim());
            if (!string.IsNullOrWhiteSpace(rq.productType))
                q = q.Where(x => x.ProductType == rq.productType.Trim());
            if (!string.IsNullOrWhiteSpace(rq.productGrpCode))
                q = q.Where(x => x.ProductGrpCode == rq.productGrpCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.productKeyword))
            {
                var kw = $"%{rq.productKeyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.ProductCodeUser, kw) || EF.Functions.Like(x.ProductName, kw));
            }
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.ProductCode).Skip(start).Take(count).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total }, Lst_Mst_Product = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost] public Task<IActionResult> WA_Mst_Customer_Get(MgRQ_Mst_Customer? rq) => QueryCustomerAsync(rq, nameof(WA_Mst_Customer_Get));
    [HttpPost] public Task<IActionResult> WA_Mst_Customer_Search(MgRQ_Mst_Customer? rq) => QueryCustomerAsync(rq, nameof(WA_Mst_Customer_Search));
    private async Task<IActionResult> QueryCustomerAsync(MgRQ_Mst_Customer? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstCustomers.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.customerCode))
                q = q.Where(x => x.CustomerCode == rq.customerCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.customerName))
                q = q.Where(x => EF.Functions.Like(x.CustomerName, $"%{rq.customerName.Trim()}%"));
            if (!string.IsNullOrWhiteSpace(rq.customerKeyword))
            {
                var kw = $"%{rq.customerKeyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.CustomerCode, kw) || EF.Functions.Like(x.CustomerName, kw));
            }
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.CustomerCode).Skip(start).Take(count).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total }, Lst_Mst_Customer = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    // ========================================================================
    // 27-30. BlockChain Log & GLN / OrgIDMapGLN
    // ========================================================================
    [HttpPost] public Task<IActionResult> WA_eTemNN_BlockChain_GetLog(MgRQ_BLEventLog? rq) => QueryBlockChainAsync(rq, nameof(WA_eTemNN_BlockChain_GetLog));
    [HttpPost] public Task<IActionResult> WA_eTemNN_BlockChain_SearchLog(MgRQ_BLEventLog? rq) => QueryBlockChainAsync(rq, nameof(WA_eTemNN_BlockChain_SearchLog));
    private async Task<IActionResult> QueryBlockChainAsync(MgRQ_BLEventLog? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.BlEventLogs.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.key))
                q = q.Where(x => x.key == rq.key.Trim());
            if (!string.IsNullOrWhiteSpace(rq.EventNo))
                q = q.Where(x => x.EventNo == rq.EventNo.Trim());
            var logs = await q.OrderByDescending(x => x.Id).Take(200).ToListAsync();
            var eventNos = logs.Select(x => x.EventNo).Distinct().ToList();
            var events = eventNos.Count > 0 ? await Db.EventEvents.AsNoTracking().Where(x => eventNos.Contains(x.EventNo)).ToListAsync() : new();
            var specs = eventNos.Count > 0 ? await Db.EventEventSpecs.AsNoTracking().Where(x => eventNos.Contains(x.EventNo)).ToListAsync() : new();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Lst_BLEventLog = logs,
                Lst_Event_Event = events,
                Lst_Event_EventSpec = specs
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost] public Task<IActionResult> WA_Mst_GLN_Get(MgRQ_Mst_GLN? rq) => QueryGlnAsync(rq, nameof(WA_Mst_GLN_Get));
    [HttpPost] public Task<IActionResult> WA_Mst_GLN_Search(MgRQ_Mst_GLN? rq) => QueryGlnAsync(rq, nameof(WA_Mst_GLN_Search));
    private async Task<IActionResult> QueryGlnAsync(MgRQ_Mst_GLN? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstGLNs.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.GLNCode)) q = q.Where(x => x.GLNCode == rq.GLNCode.Trim());
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.GLNCode).Skip(start).Take(count).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total }, Lst_Mst_GLN = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost] public Task<IActionResult> WA_Mst_OrgIDMapGLN_Get(MgRQ_Mst_OrgIDMapGLN? rq) => QueryOrgMapGlnAsync(rq, nameof(WA_Mst_OrgIDMapGLN_Get));
    [HttpPost] public Task<IActionResult> WA_Mst_OrgIDMapGLN_Search(MgRQ_Mst_OrgIDMapGLN? rq) => QueryOrgMapGlnAsync(rq, nameof(WA_Mst_OrgIDMapGLN_Search));
    private async Task<IActionResult> QueryOrgMapGlnAsync(MgRQ_Mst_OrgIDMapGLN? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstOrgIDMapGLNs.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(rq.GLNCode)) q = q.Where(x => x.GLNCode == rq.GLNCode.Trim());
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderBy(x => x.OrgID).Skip(start).Take(count).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total }, Lst_Mst_OrgIDMapGLN = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }
}
