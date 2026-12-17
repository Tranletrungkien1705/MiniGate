using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 OS_MstSvTVAN20_MstSvSeqCommonController.cs (1 POST action) — Sinh mã Sequence MasterServer OutSide.
/// Nguồn canonical: MG.MobileGate.Biz.Web/Controllers/OS_MstSvTVAN20_MstSvSeqCommonController.cs &amp; OS_MstServerTVAN20.cs
/// </summary>
[Authorize(Policy = "ApiMutation")]
public class OS_MstSvTVAN20_MstSvSeqCommonController : MgApiControllerBase
{
    private const string CtrlName = "OS_MstSvTVAN20_MstSvSeqCommon";

    public OS_MstSvTVAN20_MstSvSeqCommonController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }


    [HttpPost]
    public async Task<IActionResult> WA_OS_MstSvTVAN20_MstSv_Seq_Common_Get(MgRQ_OS_MstSvTVAN20_MstSv_Seq_Common? objRQ_OS_MstSvTVAN20_MstSv_Seq_Common)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_OS_MstSvTVAN20_MstSv_Seq_Common);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var seqType = rq.Seq_Common?.SequenceType?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(seqType))
                throw new MgBizException(MgErr.Seq_Common_MyGet_InvalidSequenceType, "Thiếu SequenceType.");

            var prefix = rq.Seq_Common?.Param_Prefix?.Trim();
            var postfix = rq.Seq_Common?.Param_Postfix?.Trim();
            var code = await NextSeqAsync(seqType, seqType.ToUpperInvariant(), prefix, postfix);

            return ServiceSuccess(new MgRT_OS_MstSvTVAN20_MstSv_Seq_Common
            {
                c_K_DT_Sys = BuildSysInfo(tid, code)
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_OS_MstSvTVAN20_MstSv_Seq_Common(), CtrlName, nameof(WA_OS_MstSvTVAN20_MstSv_Seq_Common_Get), tid); }
    }
}
