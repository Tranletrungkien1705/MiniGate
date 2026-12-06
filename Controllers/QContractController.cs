using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;
using MiniGate.Services;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 100% QContractController.cs (24 POST actions) — Hợp đồng điện tử, Kiểm duyệt, Ký số ESign, Gửi mail &amp; Dashboard.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/QContractController.cs
/// </summary>
public class QContractController : MgApiControllerBase
{
    private const string CtrlName = "QContract";
    private readonly IContractEmailTemplateService _emailService;

    /// <summary>Khởi tạo bộ điều khiển QContract với DbContext, cấu hình và dịch vụ dựng Email đối tác.</summary>
    public QContractController(AppDbContext db, IConfiguration cfg, IContractEmailTemplateService? emailService = null)
        : base(db, cfg)
    {
        _emailService = emailService ?? new ContractEmailTemplateService(db);
    }

    private static string S(object? v) => v?.ToString()?.Trim() ?? "";
    private static double D(object? v) => double.TryParse(v?.ToString(), out var d) ? d : 0;

    // ========================================================================
    // Razor Admin UI (/QContract)
    // ========================================================================
    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? contractStatus)
    {
        var qry = Db.ContractContracts.AsNoTracking().Where(x => x.FlagActive == "1");
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.ContractCode, kw) || EF.Functions.Like(x.ContractNo, kw) || EF.Functions.Like(x.ContractName, kw));
        }
        if (!string.IsNullOrWhiteSpace(contractStatus))
            qry = qry.Where(x => x.ContractStatus == contractStatus.Trim());

        var contracts = await qry.OrderByDescending(x => x.Id).Take(100).ToListAsync();
        ViewBag.Q = q ?? "";
        ViewBag.ContractStatus = contractStatus ?? "";
        ViewBag.Contracts = contracts;
        ViewBag.ContractTypes = await Db.MstContractTypes.AsNoTracking().OrderBy(x => x.ContractType).ToListAsync();
        ViewBag.Currencies = await Db.MstCurrencyExes.AsNoTracking().OrderBy(x => x.CurrencyCode).ToListAsync();
        ViewBag.SendHists = await Db.ContractSendHists.AsNoTracking().OrderByDescending(x => x.Id).Take(30).ToListAsync();
        return View();
    }

    // ========================================================================
    // 1–3, 8–9. Contract Get / Save / GetWithoutLogin (public) / GetByLogin / Mst_ContractType_Get
    // ========================================================================

    [HttpPost]
    public async Task<IActionResult> WA_Contract_Contract_Get(MgRQ_Contract_Contract? objRQ_Contract_Contract)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Contract_Contract);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        return await QueryContractsAsync(rq, tid, nameof(WA_Contract_Contract_Get));
    }

    [HttpPost]
    public async Task<IActionResult> WA_Contract_Contract_GetWithoutLogin(MgRQ_Contract_Contract? objRQ_Contract_Contract)
    {
        // Public endpoint theo nguồn QContractController.cs:1438
        var rq = await ReadRequestOrBoundAsync(objRQ_Contract_Contract);
        var tid = GetNextTId();
        return await QueryContractsAsync(rq, tid, nameof(WA_Contract_Contract_GetWithoutLogin));
    }

    [HttpPost]
    public async Task<IActionResult> WA_Contract_Contract_GetByLogin(MgRQ_Contract_Contract? objRQ_Contract_Contract)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Contract_Contract);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        return await QueryContractsAsync(rq, tid, nameof(WA_Contract_Contract_GetByLogin));
    }

    private async Task<IActionResult> QueryContractsAsync(MgRQ_Contract_Contract rq, string tid, string actionName)
    {
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.ContractContracts.AsNoTracking().Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.contractCode)) q = q.Where(x => x.ContractCode == rq.contractCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.contractNo)) q = q.Where(x => x.ContractNo == rq.contractNo.Trim());
            if (!string.IsNullOrWhiteSpace(rq.contractType)) q = q.Where(x => x.ContractType == rq.contractType.Trim());
            if (!string.IsNullOrWhiteSpace(rq.contractStatus))
            {
                var sts = SplitStatusList(rq.contractStatus);
                if (sts.Count > 0) q = q.Where(x => sts.Contains(x.ContractStatus));
            }
            if (!string.IsNullOrWhiteSpace(rq.contractKeyword))
            {
                var kw = $"%{rq.contractKeyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.ContractCode, kw) || EF.Functions.Like(x.ContractNo, kw) || EF.Functions.Like(x.ContractName, kw));
            }
            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var list = await q.OrderByDescending(x => x.Id).Skip(start).Take(count).ToListAsync();
            var codes = list.Select(x => x.ContractCode).ToList();

            var dtls = await Db.ContractContractDtls.AsNoTracking().Where(x => codes.Contains(x.ContractCode)).ToListAsync();
            var parties = await Db.ContractContractParties.AsNoTracking().Where(x => codes.Contains(x.ContractCode)).ToListAsync();
            var checkers = await Db.ContractCheckers.AsNoTracking().Where(x => codes.Contains(x.ContractCode)).ToListAsync();
            var files = await Db.ContractContractFiles.AsNoTracking().Where(x => codes.Contains(x.ContractCode)).ToListAsync();
            var tbodies = await Db.ContractContractTBodies.AsNoTracking().Where(x => codes.Contains(x.ContractCode)).ToListAsync();
            var hists = await Db.ContractContractHistActions.AsNoTracking().Where(x => codes.Contains(x.ContractCode)).OrderByDescending(x => x.Id).ToListAsync();

            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                Lst_Contract_Contract = list,
                Lst_Contract_ContractDtl = dtls,
                Lst_Contract_ContractParty = parties,
                Lst_Contract_Checker = checkers,
                Lst_Contract_ContractFiles = files,
                Lst_Contract_ContractTBody = tbodies,
                Lst_Contract_Contract_HistAction = hists
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Contract_Contract_Save(MgRQ_Contract_Contract? objRQ_Contract_Contract)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Contract_Contract);
        if (!string.IsNullOrWhiteSpace(rq.contract)) rq = DeserializePreservingOuter(rq.contract, rq);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var hdr = rq.Contract_Contract ?? throw new MgBizException(MgErr.QContract_Contract_Save, "Thiếu đối tượng Contract_Contract.");
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var code = string.IsNullOrWhiteSpace(hdr.ContractCode) ? await NextSeqAsync("ContractCode", "HD") : hdr.ContractCode.Trim();
            var existing = await Db.ContractContracts.FirstOrDefaultAsync(x => x.ContractCode == code);

            if (rq.FlagIsDelete == "1")
            {
                if (existing == null) throw new MgBizException(MgErr.QContract_Contract_Get, $"Không tìm thấy hợp đồng '{code}'.");
                if (existing.ContractStatus is "APPROVED" or "SIGNED" or "FINISHED")
                    throw new MgBizException(MgErr.QContract_Contract_Save, $"Hợp đồng '{code}' ở trạng thái '{existing.ContractStatus}', không thể xóa.");
                existing.FlagActive = "0"; existing.ContractStatus = "CANCEL"; existing.CancelDTimeUTC = now;
                existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
                Db.ContractContractHistActions.Add(new ContractContractHistAction
                {
                    ContractCode = code, Version = existing.ContractFileVersion, UserCode = actor, UserName = actor,
                    Description = "Hủy/Xóa hợp đồng", FunctionName = nameof(WA_Contract_Contract_Save), FunctionActionType = "DELETE",
                    LogLUDTimeUTC = now, LogLUBy = actor
                });
                await Db.SaveChangesAsync();
                return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Contract_Contract = new[] { existing } }));
            }

            if (existing != null)
            {
                if (existing.ContractStatus is "APPROVED" or "SIGNED" or "FINISHED")
                    throw new MgBizException(MgErr.QContract_Contract_Save, $"Hợp đồng '{code}' ở trạng thái '{existing.ContractStatus}', không thể chỉnh sửa.");
                if (!string.IsNullOrWhiteSpace(hdr.ContractNo)) existing.ContractNo = hdr.ContractNo;
                if (!string.IsNullOrWhiteSpace(hdr.ContractName)) existing.ContractName = hdr.ContractName;
                if (!string.IsNullOrWhiteSpace(hdr.ContractType)) existing.ContractType = hdr.ContractType;
                if (!string.IsNullOrWhiteSpace(hdr.ContractStatus)) existing.ContractStatus = hdr.ContractStatus;
                if (!string.IsNullOrWhiteSpace(hdr.EffDateStart)) existing.EffDateStart = hdr.EffDateStart;
                if (!string.IsNullOrWhiteSpace(hdr.EffDateEnd)) existing.EffDateEnd = hdr.EffDateEnd;
                if (!string.IsNullOrWhiteSpace(hdr.Remark)) existing.Remark = hdr.Remark;
                if (hdr.ValContract > 0) existing.ValContract = hdr.ValContract;
                if (hdr.ValExchange > 0) existing.ValExchange = hdr.ValExchange;
                existing.LUDTimeUTC = now; existing.LUBy = actor; existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
                hdr = existing;

                if (rq.Lst_Contract_ContractDtl != null)
                    Db.ContractContractDtls.RemoveRange(Db.ContractContractDtls.Where(x => x.ContractCode == code));
                if (rq.Lst_Contract_ContractParty != null)
                    Db.ContractContractParties.RemoveRange(Db.ContractContractParties.Where(x => x.ContractCode == code));
                if (rq.Lst_Contract_Checker != null)
                    Db.ContractCheckers.RemoveRange(Db.ContractCheckers.Where(x => x.ContractCode == code));
                if (rq.Lst_Contract_ContractFiles != null)
                    Db.ContractContractFiles.RemoveRange(Db.ContractContractFiles.Where(x => x.ContractCode == code));
            }
            else
            {
                hdr.Id = 0; hdr.ContractCode = code; hdr.NetworkID = netId; hdr.OrgID = orgId; hdr.FlagActive = "1";
                if (string.IsNullOrWhiteSpace(hdr.ContractStatus)) hdr.ContractStatus = "WAITCHECK";
                if (string.IsNullOrWhiteSpace(hdr.CurrencyCode)) hdr.CurrencyCode = "VND";
                if (hdr.CurrencyRate <= 0) hdr.CurrencyRate = 1;
                hdr.UserCodeCreate = actor; hdr.CreateDTimeUTC = now; hdr.CreateBy = actor;
                hdr.LUDTimeUTC = now; hdr.LUBy = actor; hdr.LogLUDTimeUTC = now; hdr.LogLUBy = actor;
                Db.ContractContracts.Add(hdr);
            }

            foreach (var d in rq.Lst_Contract_ContractDtl ?? new())
            {
                d.Id = 0; d.ContractCode = code; d.NetworkID = netId; d.LogLUDTimeUTC = now; d.LogLUBy = actor;
                Db.ContractContractDtls.Add(d);
            }
            foreach (var p in rq.Lst_Contract_ContractParty ?? new())
            {
                p.Id = 0; p.ContractCode = code; p.NetworkID = netId; p.FlagActive = "1";
                if (string.IsNullOrWhiteSpace(p.ContractPartyStatus)) p.ContractPartyStatus = "PENDING";
                p.LogLUDTimeUTC = now; p.LogLUBy = actor;
                Db.ContractContractParties.Add(p);
            }
            foreach (var c in rq.Lst_Contract_Checker ?? new())
            {
                c.Id = 0; c.ContractCode = code; c.NetworkID = netId; c.FlagActive = "1";
                if (string.IsNullOrWhiteSpace(c.FlagCheck)) c.FlagCheck = "0";
                c.LogLUDTimeUTC = now; c.LogLUBy = actor;
                Db.ContractCheckers.Add(c);
            }
            foreach (var f in rq.Lst_Contract_ContractFiles ?? new())
            {
                f.Id = 0; f.ContractCode = code; f.NetworkID = netId; f.FlagActive = "1"; f.LogLUDTimeUTC = now; f.LogLUBy = actor;
                Db.ContractContractFiles.Add(f);
            }
            Db.ContractContractHistActions.Add(new ContractContractHistAction
            {
                ContractCode = code, Version = hdr.ContractFileVersion, UserCode = actor, UserName = actor,
                Description = "Lưu thông tin hợp đồng", FunctionName = nameof(WA_Contract_Contract_Save), FunctionActionType = "SAVE",
                LogLUDTimeUTC = now, LogLUBy = actor
            });
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Contract_Contract = new[] { hdr } }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Contract_Contract_Save), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_ContractType_Get(MgRQ_Mst_ContractType? objRQ_Mst_ContractType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_ContractType);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstContractTypes.AsNoTracking().Where(x => x.FlagActive == "1");
            if (rq.Mst_ContractType != null && !string.IsNullOrWhiteSpace(rq.Mst_ContractType.ContractType))
                q = q.Where(x => x.ContractType == rq.Mst_ContractType.ContractType.Trim());
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_ContractType = await q.OrderBy(x => x.ContractType).ToListAsync() }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_ContractType_Get), tid)); }
    }

    // ========================================================================
    // 4–7. Checker_Accept / ContractParty_UpdAfterApproved / Cancel / CurrencyEx
    // ========================================================================

    [HttpPost]
    public async Task<IActionResult> WA_Contract_Checker_Accept(MgRQ_Contract_Checker? objRQ_Contract_Checker)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Contract_Checker);
        if (!string.IsNullOrWhiteSpace(rq.contractChecker))
        {
            var cc = TryDeserialize<ContractChecker>(rq.contractChecker);
            if (cc != null) rq.Contract_Checker = cc; else rq = DeserializePreservingOuter(rq.contractChecker, rq);
        }
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var checkerReq = rq.Contract_Checker ?? throw new MgBizException(MgErr.QContract_Checker_Accept, "Thiếu thông tin Contract_Checker.");
            var code = checkerReq.ContractCode.Trim();
            var ucode = string.IsNullOrWhiteSpace(checkerReq.UserCode) ? user : checkerReq.UserCode.Trim();
            var contract = await Db.ContractContracts.FirstOrDefaultAsync(x => x.ContractCode == code)
                ?? throw new MgBizException(MgErr.QContract_Checker_Accept, $"Không tìm thấy hợp đồng '{code}'.");
            if (contract.ContractStatus is "CANCEL" or "SIGNED" or "FINISHED")
                throw new MgBizException(MgErr.QContract_Checker_Accept, $"Hợp đồng '{code}' ở trạng thái '{contract.ContractStatus}', không thể duyệt kiểm tra.");

            var checkers = await Db.ContractCheckers.Where(x => x.ContractCode == code && x.FlagActive == "1").OrderBy(x => x.Idx).ToListAsync();
            var target = checkers.FirstOrDefault(x => x.UserCode == ucode)
                ?? throw new MgBizException(MgErr.QContract_Checker_Accept, $"Người kiểm duyệt '{ucode}' không thuộc hợp đồng '{code}'.");

            var now = NowUtcStr();
            target.FlagCheck = "1";
            target.CheckDTimeUTC = now;
            target.ApprovedDTimeUTC = now;
            target.LogLUDTimeUTC = now; target.LogLUBy = ucode;

            if (checkers.All(c => c.FlagCheck == "1"))
            {
                contract.ContractStatus = "APPROVED";
                contract.ApprDTimeUTC = now;
                contract.ApprBy = ucode;
            }
            contract.LogLUDTimeUTC = now; contract.LogLUBy = ucode;
            Db.ContractContractHistActions.Add(new ContractContractHistAction
            {
                ContractCode = code, UserCode = ucode, UserName = ucode, Description = "Duyệt kiểm tra hợp đồng",
                FunctionName = nameof(WA_Contract_Checker_Accept), FunctionActionType = "CHECKER_ACCEPT",
                LogLUDTimeUTC = now, LogLUBy = ucode
            });
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Contract_Contract = new[] { contract }, Lst_Contract_Checker = checkers }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Contract_Checker_Accept), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Contract_ContractParty_UpdAfterApproved(MgRQ_Contract_ContractParty? objRQ_Contract_ContractParty)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Contract_ContractParty);
        if (!string.IsNullOrWhiteSpace(rq.contractParty))
        {
            var cp = TryDeserialize<ContractContractParty>(rq.contractParty);
            if (cp != null) rq.Contract_ContractParty = cp; else rq = DeserializePreservingOuter(rq.contractParty, rq);
        }
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var reqParty = rq.Contract_ContractParty ?? throw new MgBizException(MgErr.QContract_Party_UpdAfterApproved, "Thiếu thông tin Contract_ContractParty.");
            var code = reqParty.ContractCode.Trim();
            var contract = await Db.ContractContracts.FirstOrDefaultAsync(x => x.ContractCode == code)
                ?? throw new MgBizException(MgErr.QContract_Party_UpdAfterApproved, $"Không tìm thấy hợp đồng '{code}'.");

            var parties = await Db.ContractContractParties.Where(x => x.ContractCode == code && x.FlagActive == "1").ToListAsync();
            var party = parties.FirstOrDefault(x => string.IsNullOrWhiteSpace(reqParty.PartyCode) || x.PartyCode == reqParty.PartyCode.Trim())
                ?? throw new MgBizException(MgErr.QContract_Party_UpdAfterApproved, $"Không tìm thấy bên ký '{reqParty.PartyCode}' trong hợp đồng '{code}'.");

            var now = NowUtcStr();
            party.ContractPartyStatus = "APPROVED";
            party.SignDateUTC = now;
            party.SignBy = string.IsNullOrWhiteSpace(reqParty.SignBy) ? user : reqParty.SignBy;
            party.LogLUDTimeUTC = now; party.LogLUBy = user;

            foreach (var f in rq.Lst_Contract_ContractFiles ?? new())
            {
                f.Id = 0; f.ContractCode = code; f.NetworkID = netId; f.FlagActive = "1"; f.LogLUDTimeUTC = now; f.LogLUBy = user;
                Db.ContractContractFiles.Add(f);
            }

            if (parties.All(p => p.ContractPartyStatus == "APPROVED" || p.ContractPartyStatus == "SIGNED"))
            {
                contract.ContractStatus = "FINISHED";
                contract.FinishedDTimeUTC = now;
            }
            contract.LogLUDTimeUTC = now; contract.LogLUBy = user;
            Db.ContractContractHistActions.Add(new ContractContractHistAction
            {
                ContractCode = code, UserCode = user, UserName = user, Description = $"Bên {party.PartyCode} xác nhận hoàn tất",
                FunctionName = nameof(WA_Contract_ContractParty_UpdAfterApproved), FunctionActionType = "PARTY_APPROVED",
                LogLUDTimeUTC = now, LogLUBy = user
            });
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Contract_Contract = new[] { contract }, Lst_Contract_ContractParty = parties }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Contract_ContractParty_UpdAfterApproved), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Contract_ContractParty_Cancel(MgRQ_Contract_ContractParty? objRQ_Contract_ContractParty)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Contract_ContractParty);
        if (!string.IsNullOrWhiteSpace(rq.contractParty))
        {
            var cp = TryDeserialize<ContractContractParty>(rq.contractParty);
            if (cp != null) rq.Contract_ContractParty = cp; else rq = DeserializePreservingOuter(rq.contractParty, rq);
        }
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var reqParty = rq.Contract_ContractParty ?? throw new MgBizException(MgErr.QContract_Party_Cancel, "Thiếu thông tin Contract_ContractParty.");
            var code = reqParty.ContractCode.Trim();
            var contract = await Db.ContractContracts.FirstOrDefaultAsync(x => x.ContractCode == code)
                ?? throw new MgBizException(MgErr.QContract_Party_Cancel, $"Không tìm thấy hợp đồng '{code}'.");

            var party = await Db.ContractContractParties.FirstOrDefaultAsync(x => x.ContractCode == code && (string.IsNullOrWhiteSpace(reqParty.PartyCode) || x.PartyCode == reqParty.PartyCode.Trim()))
                ?? throw new MgBizException(MgErr.QContract_Party_Cancel, $"Không tìm thấy bên ký thuộc hợp đồng '{code}'.");

            var now = NowUtcStr();
            party.ContractPartyStatus = "CANCEL";
            party.CancelDTimeUTC = now; party.CancelBy = user;
            party.Remark = reqParty.Remark; party.LogLUDTimeUTC = now; party.LogLUBy = user;
            contract.ContractStatus = "CANCEL"; contract.CancelDTimeUTC = now;
            contract.LogLUDTimeUTC = now; contract.LogLUBy = user;
            Db.ContractContractHistActions.Add(new ContractContractHistAction
            {
                ContractCode = code, UserCode = user, UserName = user, Description = $"Từ chối/hủy hợp đồng ({party.PartyCode})",
                FunctionName = nameof(WA_Contract_ContractParty_Cancel), FunctionActionType = "CANCEL",
                LogLUDTimeUTC = now, LogLUBy = user
            });
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Contract_Contract = new[] { contract }, Lst_Contract_ContractParty = new[] { party } }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Contract_ContractParty_Cancel), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_CurrencyEx_Get(MgRQ_Mst_CurrencyEx? objRQ_Mst_CurrencyEx)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_CurrencyEx);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstCurrencyExes.AsNoTracking().AsQueryable();
            if (rq.Mst_CurrencyEx != null && !string.IsNullOrWhiteSpace(rq.Mst_CurrencyEx.CurrencyCode))
                q = q.Where(x => x.CurrencyCode == rq.Mst_CurrencyEx.CurrencyCode.Trim());
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_CurrencyEx = await q.OrderBy(x => x.CurrencyCode).ToListAsync() }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_CurrencyEx_Get), tid)); }
    }

    // ========================================================================
    // 10–12. Sys_Access_Save / UserInContract_Save / Mst_NNT_Get
    // ========================================================================

    [HttpPost]
    public async Task<IActionResult> WA_Sys_Access_Save(MgRQ_Sys_Access? objRQ_Sys_Access)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_Access);
        if (!string.IsNullOrWhiteSpace(rq.sysGroup)) rq.Sys_Group = TryDeserialize<SysGroup>(rq.sysGroup);
        if (!string.IsNullOrWhiteSpace(rq.sysAccess)) rq.Lst_Sys_Access = TryDeserialize<List<SysAccess>>(rq.sysAccess);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var grp = rq.Sys_Group ?? throw new MgBizException(MgErr.QContract_Sys_Access_Save, "Thiếu thông tin Sys_Group.");
            var gcode = grp.GroupCode.Trim();
            var now = NowUtcStr();
            var exGrp = await Db.SysGroups.FirstOrDefaultAsync(x => x.GroupCode == gcode);
            if (exGrp == null)
            {
                grp.Id = 0; grp.NetworkID = netId; grp.FlagActive = "1"; grp.LogLUDTimeUTC = now; grp.LogLUBy = user;
                Db.SysGroups.Add(grp);
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(grp.GroupName)) exGrp.GroupName = grp.GroupName;
                exGrp.LogLUDTimeUTC = now; exGrp.LogLUBy = user;
                grp = exGrp;
            }
            if (rq.Lst_Sys_Access != null)
            {
                Db.SysAccesses.RemoveRange(Db.SysAccesses.Where(x => x.GroupCode == gcode));
                foreach (var a in rq.Lst_Sys_Access)
                {
                    a.Id = 0; a.GroupCode = gcode; a.LogLUDTimeUTC = now; a.LogLUBy = user;
                    Db.SysAccesses.Add(a);
                }
            }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Sys_Group = grp, Lst_Sys_Access = rq.Lst_Sys_Access ?? new() }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Sys_Access_Save), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Contract_UserInContract_Save(MgRQ_Contract_UserInContract? objRQ_Contract_UserInContract)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Contract_UserInContract);
        if (!string.IsNullOrWhiteSpace(rq.contract)) rq.Contract_Contract = TryDeserialize<ContractContract>(rq.contract);
        if (!string.IsNullOrWhiteSpace(rq.userInContract)) rq.Lst_Contract_UserInContract = TryDeserialize<List<ContractUserInContract>>(rq.userInContract);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var code = (rq.Contract_Contract?.ContractCode ?? rq.Lst_Contract_UserInContract?.FirstOrDefault()?.ContractCode ?? "").Trim();
            if (string.IsNullOrEmpty(code)) throw new MgBizException(MgErr.QContract_UserInContract_Save, "Thiếu ContractCode.");
            var now = NowUtcStr();
            Db.ContractUserInContracts.RemoveRange(Db.ContractUserInContracts.Where(x => x.ContractCode == code));
            var list = rq.Lst_Contract_UserInContract ?? new();
            foreach (var u in list)
            {
                u.Id = 0; u.ContractCode = code; u.LogLUDTimeUTC = now; u.LogLUBy = user;
                Db.ContractUserInContracts.Add(u);
            }
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Contract_UserInContract = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Contract_UserInContract_Save), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_NNT_Get(MgRQ_Mst_NNT? objRQ_Mst_NNT)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_NNT);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstNNTs.AsNoTracking().Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.MST)) q = q.Where(x => x.MST == rq.MST.Trim());
            if (!string.IsNullOrWhiteSpace(rq.DLCode)) q = q.Where(x => x.DLCode == rq.DLCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.nntKeyword))
            {
                var kw = $"%{rq.nntKeyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.MST, kw) || EF.Functions.Like(x.NNTFullName, kw));
            }
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_NNT = await q.OrderBy(x => x.MST).ToListAsync() }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_NNT_Get), tid)); }
    }

    // ========================================================================
    // 13, 18–20. ESign (WA_Contract_Sign / SaveAndSign / SaveAndSignAndSendMail / SendMail)
    // ========================================================================

    [HttpPost]
    public Task<IActionResult> WA_Contract_Sign(MgESignModel? objRQ_Contract_Sign, string? utcOffset, string? flagIsDelete)
        => HandleSignCoreAsync(objRQ_Contract_Sign, saveIfMissing: false, sendMail: false, nameof(WA_Contract_Sign));

    [HttpPost]
    public Task<IActionResult> WA_Contract_SaveAndSign(MgESignModel? objRQ_Contract_SaveAndSign, string? utcOffset, string? flagIsDelete)
        => HandleSignCoreAsync(objRQ_Contract_SaveAndSign, saveIfMissing: true, sendMail: false, nameof(WA_Contract_SaveAndSign));

    [HttpPost]
    public Task<IActionResult> WA_Contract_SaveAndSignAndSendMail(MgESignModel? objRQ_Contract_SaveAndSign, string? utcOffset, string? flagIsDelete)
        => HandleSignCoreAsync(objRQ_Contract_SaveAndSign, saveIfMissing: true, sendMail: true, nameof(WA_Contract_SaveAndSignAndSendMail));

    private async Task<IActionResult> HandleSignCoreAsync(MgESignModel? bound, bool saveIfMissing, bool sendMail, string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        if (!string.IsNullOrWhiteSpace(rq.contractSign))
        {
            var m = TryDeserialize<MgContractModelDto>(rq.contractSign);
            if (m != null) rq.ContractModel = m;
        }
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var m = rq.ContractModel ?? throw new MgBizException(MgErr.QContract_ESign, "Thiếu thông tin ContractModel để ký số.");
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var code = S(m.ContractCode);
            if (string.IsNullOrEmpty(code)) code = await NextSeqAsync("ContractCode", "HD");

            var contract = await Db.ContractContracts.FirstOrDefaultAsync(x => x.ContractCode == code);
            if (contract == null)
            {
                if (!saveIfMissing)
                    throw new MgBizException(MgErr.QContract_ESign, $"Không tìm thấy hợp đồng '{code}' để ký số.");
                contract = new ContractContract
                {
                    ContractCode = code, NetworkID = netId, OrgID = orgId, ContractNo = string.IsNullOrEmpty(S(m.ContractNo)) ? code : S(m.ContractNo),
                    ContractName = S(m.ContractName), ContractType = string.IsNullOrEmpty(S(m.ContractType)) ? "SALES" : S(m.ContractType),
                    ContractDateUTC = string.IsNullOrEmpty(S(m.ContractDateUTC)) ? now : S(m.ContractDateUTC),
                    EffDateStart = S(m.EffDateStart), EffDateEnd = S(m.EffDateEnd),
                    CurrencyCode = string.IsNullOrEmpty(S(m.CurrencyCode)) ? "VND" : S(m.CurrencyCode),
                    CurrencyRate = D(m.CurrencyRate) > 0 ? D(m.CurrencyRate) : 1,
                    ValContract = D(m.ValContract), ValExchange = D(m.ValExchange), ValRemain = D(m.ValRemain),
                    FlagActive = "1", UserCodeCreate = actor, CreateDTimeUTC = now, CreateBy = actor
                };
                Db.ContractContracts.Add(contract);
            }

            contract.ContractStatus = "SIGNED";
            if (!string.IsNullOrEmpty(S(m.ContractFileName))) contract.ContractFileName = S(m.ContractFileName);
            if (!string.IsNullOrEmpty(S(m.ContractFilePath))) contract.ContractFilePath = S(m.ContractFilePath);
            if (!string.IsNullOrEmpty(S(m.ContractFileVersion))) contract.ContractFileVersion = S(m.ContractFileVersion);
            contract.ConfirmDTimeUTC = now; contract.ConfirmBy = actor;
            contract.LUDTimeUTC = now; contract.LUBy = actor; contract.LogLUDTimeUTC = now; contract.LogLUBy = actor;

            if (m.DetailList is { Count: > 0 } && saveIfMissing)
            {
                Db.ContractContractDtls.RemoveRange(Db.ContractContractDtls.Where(x => x.ContractCode == code));
                int idx = 1;
                foreach (var d in m.DetailList)
                {
                    Db.ContractContractDtls.Add(new ContractContractDtl
                    {
                        ContractCode = code, Idx = idx++, NetworkID = netId, SpecCode = S(d.SpecCode), SpecName = S(d.SpecName),
                        UnitCode = S(d.UnitCode), UnitName = S(d.UnitName), Qty = D(d.Qty), UnitPrice = D(d.UnitPrice),
                        ValContract = D(d.ValContract), VATRate = D(d.VATRate), ValTax = D(d.ValTax), LogLUDTimeUTC = now, LogLUBy = actor
                    });
                }
            }
            if (m.PartyList is { Count: > 0 } && saveIfMissing)
            {
                Db.ContractContractParties.RemoveRange(Db.ContractContractParties.Where(x => x.ContractCode == code));
                foreach (var p in m.PartyList)
                {
                    Db.ContractContractParties.Add(new ContractContractParty
                    {
                        ContractCode = code, PartyCode = string.IsNullOrEmpty(S(p.PartyCode)) ? "PARTY_B" : S(p.PartyCode),
                        NetworkID = netId, CustomerCodeSys = S(p.CustomerCodeSys), CustomerCode = S(p.CustomerCode),
                        CustomerName = S(p.CustomerName), MST = S(p.MST), CustomerEmail = S(p.CustomerEmail),
                        CustomerPhoneNo = S(p.CustomerPhoneNo), RepresentName = S(p.RepresentName),
                        ContractPartyStatus = "PENDING", FlagActive = "1", LogLUDTimeUTC = now, LogLUBy = actor
                    });
                }
            }

            Db.ContractContractHistActions.Add(new ContractContractHistAction
            {
                ContractCode = code, Version = contract.ContractFileVersion, UserCode = actor, UserName = actor,
                Description = sendMail ? "Lưu, ký số và gửi mail hợp đồng" : (saveIfMissing ? "Lưu và ký số hợp đồng" : "Ký số hợp đồng"),
                FunctionName = actionName, FunctionActionType = "ESIGN", LogLUDTimeUTC = now, LogLUBy = actor
            });

            if (sendMail)
            {
                var parties = await Db.ContractContractParties.Where(x => x.ContractCode == code && x.FlagActive == "1").ToListAsync();
                foreach (var p in parties)
                {
                    Db.ContractSendHists.Add(new ContractSendHist
                    {
                        ContractCode = code, PartyCode = p.PartyCode, PartyName = p.CustomerName, UserName = actor,
                        DTimeSend = now, ChannelType = "EMAIL", BulletinType = "EMAIL", InfoReceive = p.CustomerEmail,
                        FlagActive = "1", LogLUDTimeUTC = now, LogLUBy = actor
                    });
                }
            }

            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Contract_Contract = contract, Lst_Contract_Contract = new[] { contract } }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    // ========================================================================
    // 14–17. QContract_ApiUrl_Get (public) / User_GetForCurrentUser / Login (public) / Sys_User_Get
    // ========================================================================

    [HttpPost]
    public async Task<IActionResult> WA_MstSv_QContract_ApiUrl_Get(MgRQ_MstSv_Sys_User? objRQ_MstSv_Sys_User)
    {
        // Public endpoint theo nguồn QContractController.cs:2470
        var rq = await ReadRequestOrBoundAsync(objRQ_MstSv_Sys_User);
        var (_, netId, _, _) = ExtractHeaders();
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var net = await Db.MstSvNetworks.AsNoTracking().FirstOrDefaultAsync(x => x.NetworkID == netId);
            var url = Cfg["QContractApiUrl"] ?? net?.WSUrlAddr ?? "https://minigate.onrender.com";
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), ApiUrl = url, QContractApiUrl = url, WSUrlAddr = net?.WSUrlAddr ?? url }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_MstSv_QContract_ApiUrl_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Sys_User_GetForCurrentUser(MgRQ_Sys_User? objRQ_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_User);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, authUser) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var ucode = !string.IsNullOrWhiteSpace(rq.userCode) ? rq.userCode.Trim() : (!string.IsNullOrWhiteSpace(rq.WAUserCode) ? rq.WAUserCode.Trim() : authUser);
            var list = (await Db.SysUserAccounts.AsNoTracking().Where(x => x.FlagActive == "1" && (x.UserCode == ucode || x.EMail == ucode)).ToListAsync())
                .Select(RedactUser).ToList();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Sys_User = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Sys_User_GetForCurrentUser), tid)); }
    }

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

    [HttpPost]
    public async Task<IActionResult> WA_MstSv_Sys_User_Login(MgRQ_MstSv_Sys_User? objRQ_MstSv_Sys_User)
    {
        // Public login endpoint theo nguồn QContractController.cs:2724
        var rq = await ReadRequestOrBoundAsync(objRQ_MstSv_Sys_User);
        var tid = GetNextTId();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var reqUser = rq.MstSv_Sys_User;
            var ucode = (reqUser?.UserCode ?? reqUser?.EMail ?? rq.WAUserCode ?? "").Trim();
            var pwd = (reqUser?.UserPassword ?? rq.WAUserPassword ?? "").Trim();
            if (string.IsNullOrEmpty(ucode))
                throw new MgBizException(MgErr.QContract_User_Login, "Thiếu tên đăng nhập (UserCode).");

            var user = await Db.SysUserAccounts.AsNoTracking().FirstOrDefaultAsync(x => x.FlagActive == "1" && (x.UserCode == ucode || x.EMail == ucode));
            if (user == null || string.IsNullOrEmpty(pwd) || user.UserPassword != pwd)
                throw new MgBizException(MgErr.QContract_User_Login, "Sai tài khoản hoặc mật khẩu QContract.");

            var safeUser = RedactUser(user);
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), MstSv_Sys_User = safeUser, Lst_MstSv_Sys_User = new[] { safeUser } }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_MstSv_Sys_User_Login), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Sys_User_Get(MgRQ_Sys_User? objRQ_Sys_User)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Sys_User);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.SysUserAccounts.AsNoTracking().Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.userCode)) q = q.Where(x => x.UserCode == rq.userCode.Trim());
            if (!string.IsNullOrWhiteSpace(rq.customerCodeSys)) q = q.Where(x => x.CustomerCodeSys == rq.customerCodeSys.Trim());
            if (!string.IsNullOrWhiteSpace(rq.keyword))
            {
                var kw = $"%{rq.keyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.UserCode, kw) || EF.Functions.Like(x.UserName, kw) || EF.Functions.Like(x.EMail, kw));
            }
            var list = (await q.OrderBy(x => x.UserCode).ToListAsync()).Select(RedactUser).ToList();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Sys_User = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Sys_User_Get), tid)); }
    }

    // ========================================================================
    // 20–24. SendMail / Dashboard / SendHist_Get / SendParty (public) / Send (public)
    // ========================================================================

    [HttpPost]
    public async Task<IActionResult> WA_Contract_SendMail(string? utcOffset, string? strRT_Contract_Contract)
    {
        var rq = await ReadRequestOrBoundAsync<MgRQ_Contract_Contract>(null);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        return await RecordContractSendAsync(rq, strRT_Contract_Contract, user, "EMAIL", tid, nameof(WA_Contract_SendMail));
    }

    [HttpPost]
    public async Task<IActionResult> WA_Rpt_ContractForDashboard_Get(MgRQ_Rpt_ContractForDashboard? objRQ_Rpt_ContractForDashboard)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Rpt_ContractForDashboard);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.ContractContracts.AsNoTracking().Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.ReportDTimeFrom)) q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.ReportDTimeFrom.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(rq.ReportDTimeTo)) q = q.Where(x => string.Compare(x.CreateDTimeUTC, rq.ReportDTimeTo.Trim() + " 23:59:59") <= 0);
            var list = await q.ToListAsync();
            var summary = list.GroupBy(x => x.ContractStatus).Select(g => new
            {
                ContractStatus = g.Key,
                Count = g.Count(),
                TotalValContract = g.Sum(x => x.ValContract),
                TotalValExchange = g.Sum(x => x.ValExchange)
            }).ToList();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                TotalContracts = list.Count,
                TotalValContract = list.Sum(x => x.ValContract),
                Lst_Rpt_ContractForDashboard = summary
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Rpt_ContractForDashboard_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Contract_SendHist_Get(MgRQ_Contract_SendHist? objRQ_Contract_SendHist)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Contract_SendHist);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.ContractSendHists.AsNoTracking().Where(x => x.FlagActive == "1");
            var code = !string.IsNullOrWhiteSpace(rq.Contractcode) ? rq.Contractcode.Trim() : rq.Contract_SendHist?.ContractCode?.Trim();
            if (!string.IsNullOrWhiteSpace(code)) q = q.Where(x => x.ContractCode == code);
            if (!string.IsNullOrWhiteSpace(rq.BulletinType)) q = q.Where(x => x.BulletinType == rq.BulletinType.Trim());
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Contract_SendHist = await q.OrderByDescending(x => x.Id).ToListAsync() }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Contract_SendHist_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Contract_SendParty(MgRQ_Contract_Contract? objRQ_Contract_Contract, string? utcOffset, string? strRT_Contract_Contract)
    {
        // Public endpoint theo nguồn QContractController.cs:3987
        var rq = await ReadRequestOrBoundAsync(objRQ_Contract_Contract);
        var tid = GetNextTId();
        return await RecordContractSendAsync(rq, strRT_Contract_Contract, rq.WAUserCode ?? "system", "PARTY", tid, nameof(WA_Contract_SendParty));
    }

    [HttpPost]
    public async Task<IActionResult> WA_Contract_Send(MgRQ_Contract_Contract? objRQ_Contract_Contract, string? utcOffset, string? strRT_Contract_Contract)
    {
        // Public endpoint theo nguồn QContractController.cs:4270
        var rq = await ReadRequestOrBoundAsync(objRQ_Contract_Contract);
        var tid = GetNextTId();
        return await RecordContractSendAsync(rq, strRT_Contract_Contract, rq.WAUserCode ?? "system", "SEND", tid, nameof(WA_Contract_Send));
    }

    private async Task<IActionResult> RecordContractSendAsync(MgRQ_Contract_Contract rq, string? rawRt, string actor, string channel, string tid, string actionName)
    {
        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            if (!string.IsNullOrWhiteSpace(rawRt)) rq = DeserializePreservingOuter(rawRt, rq);
            var code = (rq.contractCode ?? rq.Contract_Contract?.ContractCode ?? rq.Lst_Contract_Contract?.FirstOrDefault()?.ContractCode ?? "").Trim();
            if (string.IsNullOrEmpty(code))
                throw new MgBizException(MgErr.QContract_SendParty, "Thiếu mã hợp đồng (ContractCode).");

            var parties = rq.Lst_Contract_ContractParty is { Count: > 0 }
                ? rq.Lst_Contract_ContractParty
                : await Db.ContractContractParties.Where(x => x.ContractCode == code && x.FlagActive == "1").ToListAsync();

            var contract = await Db.ContractContracts.AsNoTracking().FirstOrDefaultAsync(x => x.ContractCode == code);
            var nnt = contract == null
                ? await Db.MstNNTs.AsNoTracking().FirstOrDefaultAsync()
                : await Db.MstNNTs.AsNoTracking().FirstOrDefaultAsync(x => x.FlagActive == "1" && (x.OrgID == contract.OrgID || x.NetworkID == contract.NetworkID))
                  ?? await Db.MstNNTs.AsNoTracking().FirstOrDefaultAsync();
            var emailPreviews = new List<ContractPartnerEmailPreview>();
            var baseUrl = Request != null ? $"{Request.Scheme}://{Request.Host}" : "https://qcontract.vn";

            var now = NowUtcStr();
            var hists = new List<ContractSendHist>();
            if (parties.Count == 0)
            {
                if (contract != null)
                    emailPreviews.Add(_emailService.BuildPartnerEmail(contract, null, nnt, baseUrl));
                var h = new ContractSendHist
                {
                    ContractCode = code, UserName = actor, DTimeSend = now, ChannelType = channel, BulletinType = channel,
                    FlagActive = "1", LogLUDTimeUTC = now, LogLUBy = actor
                };
                Db.ContractSendHists.Add(h);
                hists.Add(h);
            }
            else
            {
                foreach (var p in parties)
                {
                    if (contract != null && p.FlagOrgCreate != "1")
                        emailPreviews.Add(_emailService.BuildPartnerEmail(contract, p, nnt, baseUrl));
                    var h = new ContractSendHist
                    {
                        ContractCode = code, PartyCode = p.PartyCode, PartyName = p.CustomerName, UserName = actor,
                        DTimeSend = now, ChannelType = channel, BulletinType = channel, InfoReceive = p.CustomerEmail,
                        FlagActive = "1", LogLUDTimeUTC = now, LogLUBy = actor
                    };
                    Db.ContractSendHists.Add(h);
                    hists.Add(h);
                }
            }
            Db.ContractContractHistActions.Add(new ContractContractHistAction
            {
                ContractCode = code, UserCode = actor, UserName = actor, Description = $"Gửi thông báo hợp đồng ({channel})",
                FunctionName = actionName, FunctionActionType = channel, LogLUDTimeUTC = now, LogLUBy = actor
            });
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Contract_SendHist = hists, EmailPreviews = emailPreviews }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }
}
