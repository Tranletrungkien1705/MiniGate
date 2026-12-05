using Microsoft.AspNetCore.Mvc;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 CommonController.cs (1 POST action) — Lấy thời gian chuẩn UTC từ cổng MobileGate.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/CommonController.cs &amp; Common.cs
/// </summary>
public class CommonController : MgApiControllerBase
{
    private const string CtrlName = "Common";

    public CommonController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public IActionResult Index()
    {
        ViewBag.UtcNow = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss.ffffff");
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_Common_GetDTime(MgRQ_Common? objRQ_Common, string? strRQ_Map_IDInBox)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Common);
        if (!string.IsNullOrWhiteSpace(strRQ_Map_IDInBox))
            rq = DeserializePreservingOuter(strRQ_Map_IDInBox, rq);

        var (token, netId, orgId, appVer) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            var gwUser = !string.IsNullOrEmpty(rq.GwUserCode) ? rq.GwUserCode : (Cfg["Biz_GwUserCode"] ?? Cfg["GwUserCode"] ?? "");
            var gwPass = !string.IsNullOrEmpty(rq.GwPassword) ? rq.GwPassword : (Cfg["Biz_GwPassword"] ?? Cfg["GwPassword"] ?? "");
            CheckGatewayAuthentication(gwUser, gwPass);

            var utcStr = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss.ffffff");
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid, utcStr),
                ServerTimeUTC = utcStr,
                NetworkID = netId,
                OrgID = orgId,
                AppVersion = string.IsNullOrWhiteSpace(rq.AppVersion) ? appVer : rq.AppVersion,
                WAUserCode = user
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Common_GetDTime), tid)); }
    }
}
