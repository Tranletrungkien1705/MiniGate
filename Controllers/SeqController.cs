using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 100% SeqController.cs (7 POST actions) — Sinh mã tự động (TranNo, TCTTranNo, Common, InvoiceCode, FormNo).
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/SeqController.cs + idN.MobileGate.Biz/Seq.cs
/// </summary>
public class SeqController : MgApiControllerBase
{
    private const string CtrlName = "Seq";

    // Bảng ánh xạ SequenceType chuẩn từ Seq.cs:50-75
    private static readonly Dictionary<string, (string Table, string CodeTag)> SeqMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Id"] = ("SEQ_ID", "ID"),
        ["InsuranceClaimDocCode"] = ("SEQ_TRANSACTIONDATAID", "ICDC"),
        ["InsuranceClaimNo"] = ("SEQ_TRANSACTIONDATAID", "ICN"),
        ["WorkingRecordNo"] = ("SEQ_TRANSACTIONDATAID", "WRN"),
        ["LevelCode"] = ("SEQ_TRANSACTIONDATAID", "LVC"),
        ["CampaignCrAwardCode"] = ("SEQ_TRANSACTIONDATAID", "CCRAC"),
        ["CampaignCode"] = ("SEQ_TRANSACTIONDATAID", "CCRAC"),
        ["CICode"] = ("SEQ_TRANSACTIONDATAID", "CIC"),
        ["InputCode"] = ("SEQ_INPUTCODE", "IPC"),
        ["PrdStateNo"] = ("SEQ_PRDSTATENO", "PRDNO"),
        ["ColReleaseNo"] = ("SEQ_COLRELEASENO", "COLRELEASENO"),
        ["MDCrtBatchNo"] = ("SEQ_MDCRTBATCHNO", "MDCRTBATCHNO"),
        ["MDAutoBatchNo"] = ("SEQ_MDAUTOBATCHNO", "MDAUTOBATCHNO"),
        ["CBABatchNo"] = ("SEQ_CBABATCHNO", "CBABATCHNO"),
        ["TranNo"] = ("SEQ_TRANNO", "TRANNO"),
        ["TaxRegNo"] = ("SEQ_TAXREGNO", "REGNO"),
        ["TaxRegStopNo"] = ("SEQ_TAXREGSTOPNO", "REGSTOPNO"),
        ["TaxSubNo"] = ("SEQ_TAXSUBNO", "SUBNO"),
        ["TInvoiceCode"] = ("SEQ_TINVOICECODE", "TINVOICODE"),
        ["BatchNo"] = ("SEQ_BATCHNO", "BATCHNO"),
        ["NotifyNo"] = ("SEQ_NOTIFYNO", "NOTIFYNO"),
        ["InvoiceCode"] = ("MSTSV_SEQ_INVOICECODE", "INVOICECODE")
    };

    public SeqController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    // ========================================================================
    // Razor Admin UI (/Seq)
    // ========================================================================
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        ViewBag.Counters = await Db.SeqCounters.AsNoTracking().OrderBy(x => x.SequenceType).ToListAsync();
        ViewBag.SeqTypes = SeqMap.Keys.OrderBy(x => x).ToList();
        return View();
    }

    // ========================================================================
    // 1. WA_Seq_Common_Get_TranNo (Seq.cs:1461)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Seq_Common_Get_TranNo(MgRQ_Seq_TranNo? objRQ_Seq_TranNo)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Seq_TranNo);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var n = await NextRawSeqAsync("SEQ_TRANNO");
            var val = $"TVAN{DateTime.UtcNow.Year}{n:D10}";
            return ServiceSuccess(new MgRT_Seq_TranNo { c_K_DT_Sys = BuildSysInfo(tid, val) });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Seq_TranNo(), CtrlName, nameof(WA_Seq_Common_Get_TranNo), tid); }
    }

    // ========================================================================
    // 2. WA_Seq_TCTTranNo_Get (Seq.cs:534)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Seq_TCTTranNo_Get(MgRQ_Seq_TCTTranNo? objRQ_Seq_TCTTranNo)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Seq_TCTTranNo);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var n = await NextRawSeqAsync("SEQ_TCTTRANNO");
            var val = $"TVAN{DateTime.UtcNow.Year}{n:D10}";
            return ServiceSuccess(new MgRT_Seq_TCTTranNo { c_K_DT_Sys = BuildSysInfo(tid, val) });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Seq_TCTTranNo(), CtrlName, nameof(WA_Seq_TCTTranNo_Get), tid); }
    }

    // ========================================================================
    // 3-4. WA_Seq_Common_Get & WA_RptSv_Seq_Common_Get (Seq.cs:42)
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Seq_Common_Get(MgRQ_Apprv_Seq_Common? objRQ_Seq_Common)
        => await GetCommonSeqAsync(objRQ_Seq_Common, nameof(WA_Seq_Common_Get));

    [HttpPost]
    public async Task<IActionResult> WA_RptSv_Seq_Common_Get(MgRQ_Apprv_Seq_Common? objRQ_Seq_Common)
        => await GetCommonSeqAsync(objRQ_Seq_Common, nameof(WA_RptSv_Seq_Common_Get));

    private async Task<IActionResult> GetCommonSeqAsync(MgRQ_Apprv_Seq_Common? bound, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var seqType = rq.Seq_Common?.SequenceType?.Trim() ?? rq.SequenceType?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(seqType) || !SeqMap.TryGetValue(seqType, out var map))
                throw new MgBizException(MgErr.Seq_Common_MyGet_InvalidSequenceType, $"SequenceType '{seqType}' không hợp lệ.");

            var prefix = rq.Seq_Common?.Param_Prefix ?? "";
            var postfix = rq.Seq_Common?.Param_Postfix ?? "";
            var n = await NextRawSeqAsync(map.Table);
            const string enc = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            var now = DateTime.UtcNow;
            var yIdx = Math.Clamp(now.Year - 2010, 0, enc.Length - 1);
            var dateTag = $"{enc[yIdx]}{enc[now.Month]}{enc[now.Day]}";
            var val = string.Equals(seqType, "Id", StringComparison.OrdinalIgnoreCase)
                ? $"{prefix}{n}{postfix}"
                : $"{prefix}{map.CodeTag}.{dateTag}.{n % 100000:D5}{postfix}";

            return ServiceSuccess(new MgRT_Seq_Common { c_K_DT_Sys = BuildSysInfo(tid, val) });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Seq_Common(), CtrlName, actionName, tid); }
    }

    // ========================================================================
    // 5-6. WA_Seq_InvoiceCode_Get & WA_Seq_InvoiceCode_GetByAmount
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Seq_InvoiceCode_Get(MgRQ_Seq_InvoiceCode? objRQ_Seq_InvoiceCode)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Seq_InvoiceCode);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var code = await NextSeqAsync("SEQ_INVOICECODE", "INV");
            return ServiceSuccess(new MgRT_Seq_InvoiceCode
            {
                c_K_DT_Sys = BuildSysInfo(tid, code),
                Lst_Seq_InvoiceCode = new List<string> { code }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Seq_InvoiceCode(), CtrlName, nameof(WA_Seq_InvoiceCode_Get), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Seq_InvoiceCode_GetByAmount(MgRQ_Seq_InvoiceCode? objRQ_Seq_InvoiceCode)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Seq_InvoiceCode);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var amt = rq.InvoiceAmount ?? 1;
            if (amt <= 0) amt = 1;
            if (amt > 500) amt = 500;
            var list = new List<string>(amt);
            for (var i = 0; i < amt; i++)
                list.Add(await NextSeqAsync("SEQ_INVOICECODE", "INV"));

            return ServiceSuccess(new MgRT_Seq_InvoiceCode
            {
                c_K_DT_Sys = BuildSysInfo(tid, list.FirstOrDefault() ?? ""),
                Lst_Seq_InvoiceCode = list
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Seq_InvoiceCode(), CtrlName, nameof(WA_Seq_InvoiceCode_GetByAmount), tid); }
    }

    // ========================================================================
    // 7. WA_Seq_FormNo_Get
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Seq_FormNo_Get(MgRQ_Seq_FormNo? objRQ_Seq_FormNo)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Seq_FormNo);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var invType = rq.Seq_FormNo?.InvoiceType?.Trim() ?? "01GTKT";
            var mst = rq.Seq_FormNo?.MST?.Trim() ?? "0101234567";
            var n = await NextRawSeqAsync($"SEQ_FORMNO_{invType}_{mst}");
            var formNo = $"{invType}0/{n % 1000:D3}";
            return ServiceSuccess(new MgRT_Seq_FormNo { c_K_DT_Sys = BuildSysInfo(tid, formNo) });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Seq_FormNo(), CtrlName, nameof(WA_Seq_FormNo_Get), tid); }
    }

    private async Task<long> NextRawSeqAsync(string key)
    {
        var norm = key.Trim().ToUpperInvariant();
        var counter = await Db.SeqCounters.FirstOrDefaultAsync(x => x.SequenceType == norm);
        if (counter == null)
        {
            counter = new SeqCounter { SequenceType = norm, Prefix = "", CurrentVal = 0, LogLUDTimeUTC = NowUtcStr() };
            Db.SeqCounters.Add(counter);
        }
        counter.CurrentVal++;
        counter.LogLUDTimeUTC = NowUtcStr();
        await Db.SaveChangesAsync();
        return counter.CurrentVal;
    }
}
