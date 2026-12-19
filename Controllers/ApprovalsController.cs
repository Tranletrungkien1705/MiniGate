using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 100% ApprovalsController.cs (10 POST actions) — Quy trình Trình ký, Phê duyệt & Từ chối, Mẫu trình ký & Danh mục duyệt.
/// Nguồn canonical: MG.MobileGate.Biz.Web/Controllers/ApprovalsController.cs
/// </summary>
[Authorize(Policy = "ApiMutation")]
public class ApprovalsController : MgApiControllerBase
{
    private const string CtrlName = "Approvals";

    public ApprovalsController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    // ========================================================================
    // Razor Admin UI (/Approvals)
    // ========================================================================

    // ========================================================================
    // 1. WA_Apprv_Approval_Get
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Apprv_Approval_Get(
        MgRQ_Apprv_Approval? objRQ_Apprv_Approval,
        string? strKeyword,
        string? strApprvStatus,
        string? strApprvCodeSys,
        string? strFilterStatus,
        string? strCreateBy,
        string? strCreateDTimeFrom,
        string? strCreateDTimeTo,
        string? strLUDTimeFrom,
        string? strLUDTimeTo,
        string? strUserCodeActual,
        string? strUserCodeActualVA,
        string? strTplName,
        string? strOrderBy)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Apprv_Approval);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.ApprvApprovals.AsNoTracking();

            var codeSys = !string.IsNullOrWhiteSpace(strApprvCodeSys) ? strApprvCodeSys.Trim()
                : !string.IsNullOrWhiteSpace(rq.strApprvCodeSys) ? rq.strApprvCodeSys.Trim()
                : rq.Apprv_Approval?.ApprvCodeSys?.Trim();
            if (!string.IsNullOrWhiteSpace(codeSys))
                q = q.Where(x => x.ApprvCodeSys == codeSys);

            var apprvStatus = !string.IsNullOrWhiteSpace(strApprvStatus) ? strApprvStatus.Trim() : rq.strApprvStatus?.Trim();
            if (!string.IsNullOrWhiteSpace(apprvStatus))
                q = q.Where(x => x.ApprvStatus == apprvStatus);

            var filterStatus = !string.IsNullOrWhiteSpace(strFilterStatus) ? strFilterStatus : rq.strFilterStatus;
            if (!string.IsNullOrWhiteSpace(filterStatus))
            {
                var sts = SplitStatusList(filterStatus);
                if (sts.Count > 0) q = q.Where(x => sts.Contains(x.ApprvStatus));
            }
            var createBy = !string.IsNullOrWhiteSpace(strCreateBy) ? strCreateBy : rq.strCreateBy;
            if (!string.IsNullOrWhiteSpace(createBy))
            {
                var creators = SplitStatusList(createBy).Select(s => s.ToLowerInvariant()).ToList();
                if (creators.Count > 0) q = q.Where(x => creators.Contains(x.CreateBy.ToLower()));
            }
            var createFrom = !string.IsNullOrWhiteSpace(strCreateDTimeFrom) ? strCreateDTimeFrom.Trim() : rq.strCreateDTimeFrom?.Trim();
            if (!string.IsNullOrWhiteSpace(createFrom))
                q = q.Where(x => string.Compare(x.CreateDTimeUTC, createFrom) >= 0);
            var createTo = !string.IsNullOrWhiteSpace(strCreateDTimeTo) ? strCreateDTimeTo.Trim() : rq.strCreateDTimeTo?.Trim();
            if (!string.IsNullOrWhiteSpace(createTo))
                q = q.Where(x => string.Compare(x.CreateDTimeUTC, createTo) <= 0);
            var luFrom = !string.IsNullOrWhiteSpace(strLUDTimeFrom) ? strLUDTimeFrom.Trim() : rq.strLUDTimeFrom?.Trim();
            if (!string.IsNullOrWhiteSpace(luFrom))
                q = q.Where(x => string.Compare(x.LUDTimeUTC, luFrom) >= 0);
            var luTo = !string.IsNullOrWhiteSpace(strLUDTimeTo) ? strLUDTimeTo.Trim() : rq.strLUDTimeTo?.Trim();
            if (!string.IsNullOrWhiteSpace(luTo))
                q = q.Where(x => string.Compare(x.LUDTimeUTC, luTo) <= 0);
            var tplName = !string.IsNullOrWhiteSpace(strTplName) ? strTplName.Trim() : rq.strTplName?.Trim();
            if (!string.IsNullOrWhiteSpace(tplName))
                q = q.Where(x => x.mtpl_TplName == tplName);
            var keyword = !string.IsNullOrWhiteSpace(strKeyword) ? strKeyword.Trim() : rq.strKeyword?.Trim();
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kw = $"%{keyword}%";
                q = q.Where(x => EF.Functions.Like(x.ApprvName, kw) || EF.Functions.Like(x.ApprvCode, kw) || EF.Functions.Like(x.ApprvDesc, kw) || EF.Functions.Like(x.CreateBy, kw) || EF.Functions.Like(x.mtpl_TplName, kw));
            }

            var targetUser = !string.IsNullOrWhiteSpace(strUserCodeActual) ? strUserCodeActual.Trim()
                : !string.IsNullOrWhiteSpace(rq.strUserCodeActual) ? rq.strUserCodeActual.Trim()
                : !string.IsNullOrWhiteSpace(strUserCodeActualVA) ? strUserCodeActualVA.Trim()
                : rq.strUserCodeActualVA?.Trim();
            if (!string.IsNullOrWhiteSpace(targetUser))
            {
                var wfCodes = await Db.ApprvApprovalWorkFlowUsers.AsNoTracking()
                    .Where(u => u.UserCodeActual == targetUser || u.UserCodeInit == targetUser)
                    .Select(u => u.ApprvCodeSys).Distinct().ToListAsync();
                q = q.Where(x => wfCodes.Contains(x.ApprvCodeSys));
            }

            var (start, count) = ParsePaging(rq);
            var total = await q.CountAsync();
            var orderBy = !string.IsNullOrWhiteSpace(strOrderBy) ? strOrderBy : rq.strOrderBy;
            var ordered = string.Equals(orderBy, "ASC", StringComparison.OrdinalIgnoreCase)
                ? q.OrderBy(x => x.Id)
                : q.OrderByDescending(x => x.Id);
            var list = await ordered.Skip(start).Take(count).AsNoTracking().ToListAsync();
            var codes = list.Select(x => x.ApprvCodeSys).ToList();

            var dfs = await Db.ApprvApprovalDynamicFields.AsNoTracking().Where(x => codes.Contains(x.ApprvCodeSys)).ToListAsync();
            var wfs = await Db.ApprvApprovalWorkFlows.AsNoTracking().Where(x => codes.Contains(x.ApprvCodeSys)).OrderBy(x => x.Idx).ToListAsync();
            var wfUsers = await Db.ApprvApprovalWorkFlowUsers.AsNoTracking().Where(x => codes.Contains(x.ApprvCodeSys)).OrderBy(x => x.Idx).ToListAsync();
            var files = await Db.ApprvApprovalAttachFiles.AsNoTracking().Where(x => codes.Contains(x.ApprvCodeSys)).OrderBy(x => x.Idx).ToListAsync();
            var wfFiles = await Db.ApprvApprovalWorkFlowUserFileAttaches.AsNoTracking().Where(x => codes.Contains(x.ApprvCodeSys)).ToListAsync();

            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = start, MyCount = list.Count, MyTotal = total },
                UrlBase = $"{Request?.Scheme}://{Request?.Host}",
                Lst_Apprv_Approval = list,
                Lst_Apprv_ApprovalDynamicField = dfs,
                Lst_Apprv_ApprovalWorkFlow = wfs,
                Lst_Apprv_ApprovalWorkFlowUser = wfUsers,
                Lst_Apprv_ApprovalAttachFile = files,
                Lst_Apprv_ApprovalWorkFlowUserFileAttach = wfFiles
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Apprv_Approval_Get), tid)); }
    }

    // ========================================================================
    // 2. WA_Apprv_Approval_Save
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Apprv_Approval_Save(
        MgRQ_Apprv_Approval? objRQ_Apprv_Approval,
        string? strApprv_Approval,
        string? strLst_Apprv_ApprovalDynamicField,
        string? strLst_Apprv_ApprovalWorkFlow,
        string? strLst_Apprv_ApprovalWorkFlowUser,
        string? strLst_Apprv_ApprovalAttachFile,
        string? strFlagIsDelete)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Apprv_Approval);
        if (!string.IsNullOrWhiteSpace(strApprv_Approval))
            rq.Apprv_Approval = TryDeserialize<ApprvApproval>(strApprv_Approval) ?? rq.Apprv_Approval;
        if (!string.IsNullOrWhiteSpace(strLst_Apprv_ApprovalDynamicField))
            rq.Lst_Apprv_ApprovalDynamicField = TryDeserialize<List<ApprvApprovalDynamicField>>(strLst_Apprv_ApprovalDynamicField) ?? rq.Lst_Apprv_ApprovalDynamicField;
        if (!string.IsNullOrWhiteSpace(strLst_Apprv_ApprovalWorkFlow))
            rq.Lst_Apprv_ApprovalWorkFlow = TryDeserialize<List<ApprvApprovalWorkFlow>>(strLst_Apprv_ApprovalWorkFlow) ?? rq.Lst_Apprv_ApprovalWorkFlow;
        if (!string.IsNullOrWhiteSpace(strLst_Apprv_ApprovalWorkFlowUser))
            rq.Lst_Apprv_ApprovalWorkFlowUser = TryDeserialize<List<ApprvApprovalWorkFlowUser>>(strLst_Apprv_ApprovalWorkFlowUser) ?? rq.Lst_Apprv_ApprovalWorkFlowUser;
        if (!string.IsNullOrWhiteSpace(strLst_Apprv_ApprovalAttachFile))
            rq.Lst_Apprv_ApprovalAttachFile = TryDeserialize<List<ApprvApprovalAttachFile>>(strLst_Apprv_ApprovalAttachFile) ?? rq.Lst_Apprv_ApprovalAttachFile;
        if (!string.IsNullOrWhiteSpace(strFlagIsDelete))
            rq.FlagIsDelete = strFlagIsDelete;

        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var hdr = rq.Apprv_Approval ?? throw new MgBizException(MgErr.Apprv_Approval_Save, "Thiếu đối tượng Apprv_Approval.");
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var codeSys = string.IsNullOrWhiteSpace(hdr.ApprvCodeSys) ? await NextSeqAsync("APPRVCODESYS", "APV") : hdr.ApprvCodeSys.Trim();
            var existing = await Db.ApprvApprovals.FirstOrDefaultAsync(x => x.ApprvCodeSys == codeSys);

            if (rq.FlagIsDelete == "1")
            {
                if (existing == null) throw new MgBizException(MgErr.Apprv_Approval_Get, $"Không tìm thấy hồ sơ duyệt '{codeSys}'.");
                if (existing.ApprvStatus is "APPROVE" or "REJECT" or "CANCEL")
                    throw new MgBizException(MgErr.Apprv_Approval_Save, $"Hồ sơ '{codeSys}' ở trạng thái '{existing.ApprvStatus}', không thể hủy.");
                existing.ApprvStatus = "CANCEL";
                existing.LUDTimeUTC = now; existing.LUBy = actor;
                existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
                await Db.SaveChangesAsync();
                return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Apprv_Approval = new[] { existing } }));
            }

            if (existing == null)
            {
                hdr.Id = 0;
                hdr.ApprvCodeSys = codeSys;
                if (string.IsNullOrWhiteSpace(hdr.ApprvCode)) hdr.ApprvCode = codeSys;
                if (string.IsNullOrWhiteSpace(hdr.NetworkID)) hdr.NetworkID = netId;
                if (string.IsNullOrWhiteSpace(hdr.OrgID)) hdr.OrgID = orgId;
                if (string.IsNullOrWhiteSpace(hdr.ApprvStatus)) hdr.ApprvStatus = "PENDING";
                hdr.CreateDTimeUTC = now; hdr.CreateBy = actor;
                hdr.LUDTimeUTC = now; hdr.LUBy = actor;
                hdr.LogLUDTimeUTC = now; hdr.LogLUBy = actor;
                Db.ApprvApprovals.Add(hdr);
                existing = hdr;
            }
            else
            {
                if (existing.ApprvStatus is "APPROVE" or "REJECT" or "CANCEL")
                    throw new MgBizException(MgErr.Apprv_Approval_Save, $"Hồ sơ '{codeSys}' ở trạng thái '{existing.ApprvStatus}', không thể chỉnh sửa.");
                if (!string.IsNullOrWhiteSpace(hdr.ApprvCode)) existing.ApprvCode = hdr.ApprvCode;
                if (!string.IsNullOrWhiteSpace(hdr.TplCodeSys)) existing.TplCodeSys = hdr.TplCodeSys;
                if (!string.IsNullOrWhiteSpace(hdr.ApprvName)) existing.ApprvName = hdr.ApprvName;
                if (!string.IsNullOrWhiteSpace(hdr.ApprvDesc)) existing.ApprvDesc = hdr.ApprvDesc;
                if (!string.IsNullOrWhiteSpace(hdr.ApprvFileVersion)) existing.ApprvFileVersion = hdr.ApprvFileVersion;
                if (!string.IsNullOrWhiteSpace(hdr.ApprvFilePath)) existing.ApprvFilePath = hdr.ApprvFilePath;
                if (!string.IsNullOrWhiteSpace(hdr.ApprvFileName)) existing.ApprvFileName = hdr.ApprvFileName;
                if (!string.IsNullOrWhiteSpace(hdr.ApprvStatus)) existing.ApprvStatus = hdr.ApprvStatus;
                if (!string.IsNullOrWhiteSpace(hdr.Remark)) existing.Remark = hdr.Remark;
                existing.LUDTimeUTC = now; existing.LUBy = actor;
                existing.LogLUDTimeUTC = now; existing.LogLUBy = actor;
            }

            if (rq.Lst_Apprv_ApprovalDynamicField != null && rq.Lst_Apprv_ApprovalDynamicField.Count > 0)
            {
                var oldDf = await Db.ApprvApprovalDynamicFields.Where(x => x.ApprvCodeSys == codeSys).ToListAsync();
                if (oldDf.Count > 0) Db.ApprvApprovalDynamicFields.RemoveRange(oldDf);
                foreach (var df in rq.Lst_Apprv_ApprovalDynamicField)
                {
                    df.Id = 0; df.ApprvCodeSys = codeSys;
                    if (string.IsNullOrWhiteSpace(df.TplCodeSys)) df.TplCodeSys = existing.TplCodeSys;
                    df.NetworkID = existing.NetworkID; df.OrgID = existing.OrgID;
                    df.LogLUDTimeUTC = now; df.LogLUBy = actor;
                    Db.ApprvApprovalDynamicFields.Add(df);
                }
            }
            if (rq.Lst_Apprv_ApprovalWorkFlow != null && rq.Lst_Apprv_ApprovalWorkFlow.Count > 0)
            {
                var oldWf = await Db.ApprvApprovalWorkFlows.Where(x => x.ApprvCodeSys == codeSys).ToListAsync();
                if (oldWf.Count > 0) Db.ApprvApprovalWorkFlows.RemoveRange(oldWf);
                var i = 1;
                foreach (var wf in rq.Lst_Apprv_ApprovalWorkFlow)
                {
                    wf.Id = 0; wf.ApprvCodeSys = codeSys;
                    if (wf.Idx <= 0) wf.Idx = i;
                    i++;
                    if (string.IsNullOrWhiteSpace(wf.TplCodeSys)) wf.TplCodeSys = existing.TplCodeSys;
                    if (string.IsNullOrWhiteSpace(wf.ApprvStatusWF)) wf.ApprvStatusWF = "PENDING";
                    wf.NetworkID = existing.NetworkID; wf.OrgID = existing.OrgID;
                    wf.LogLUDTimeUTC = now; wf.LogLUBy = actor;
                    Db.ApprvApprovalWorkFlows.Add(wf);
                }
            }
            if (rq.Lst_Apprv_ApprovalWorkFlowUser != null && rq.Lst_Apprv_ApprovalWorkFlowUser.Count > 0)
            {
                var oldWu = await Db.ApprvApprovalWorkFlowUsers.Where(x => x.ApprvCodeSys == codeSys).ToListAsync();
                if (oldWu.Count > 0) Db.ApprvApprovalWorkFlowUsers.RemoveRange(oldWu);
                var i = 1;
                foreach (var wu in rq.Lst_Apprv_ApprovalWorkFlowUser)
                {
                    wu.Id = 0; wu.ApprvCodeSys = codeSys;
                    if (wu.Idx <= 0) wu.Idx = i;
                    i++;
                    if (string.IsNullOrWhiteSpace(wu.TplCodeSys)) wu.TplCodeSys = existing.TplCodeSys;
                    if (string.IsNullOrWhiteSpace(wu.UserCodeActual)) wu.UserCodeActual = wu.UserCodeInit;
                    if (string.IsNullOrWhiteSpace(wu.ApprvStatusWFUser)) wu.ApprvStatusWFUser = "PENDING";
                    wu.NetworkID = existing.NetworkID; wu.OrgID = existing.OrgID;
                    wu.LogLUDTimeUTC = now; wu.LogLUBy = actor;
                    Db.ApprvApprovalWorkFlowUsers.Add(wu);
                }
            }
            if (rq.Lst_Apprv_ApprovalAttachFile != null && rq.Lst_Apprv_ApprovalAttachFile.Count > 0)
            {
                var oldAf = await Db.ApprvApprovalAttachFiles.Where(x => x.ApprvCodeSys == codeSys).ToListAsync();
                if (oldAf.Count > 0) Db.ApprvApprovalAttachFiles.RemoveRange(oldAf);
                var i = 1;
                foreach (var af in rq.Lst_Apprv_ApprovalAttachFile)
                {
                    af.Id = 0; af.ApprvCodeSys = codeSys;
                    if (af.Idx <= 0) af.Idx = i;
                    i++;
                    af.NetworkID = existing.NetworkID; af.OrgID = existing.OrgID;
                    af.LogLUDTimeUTC = now; af.LogLUBy = actor;
                    Db.ApprvApprovalAttachFiles.Add(af);
                }
            }

            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Lst_Apprv_Approval = new[] { existing },
                Lst_Apprv_ApprovalDynamicField = await Db.ApprvApprovalDynamicFields.AsNoTracking().Where(x => x.ApprvCodeSys == codeSys).ToListAsync(),
                Lst_Apprv_ApprovalWorkFlow = await Db.ApprvApprovalWorkFlows.AsNoTracking().Where(x => x.ApprvCodeSys == codeSys).ToListAsync(),
                Lst_Apprv_ApprovalWorkFlowUser = await Db.ApprvApprovalWorkFlowUsers.AsNoTracking().Where(x => x.ApprvCodeSys == codeSys).ToListAsync(),
                Lst_Apprv_ApprovalAttachFile = await Db.ApprvApprovalAttachFiles.AsNoTracking().Where(x => x.ApprvCodeSys == codeSys).ToListAsync()
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Apprv_Approval_Save), tid)); }
    }

    // ========================================================================
    // 3-4. WA_Apprv_ApprovalWorkFlowUser_Approve & Reject
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Apprv_ApprovalWorkFlowUser_Approve(
        MgRQ_Apprv_ApprovalWorkFlowUser? objRQ_Apprv_ApprovalWorkFlowUser,
        string? strApprv_ApprovalWorkFlowUser,
        string? strApprv_ApprovalWorkFlowUserFileAttach)
        => await ProcessWorkflowDecisionAsync(objRQ_Apprv_ApprovalWorkFlowUser, strApprv_ApprovalWorkFlowUser, strApprv_ApprovalWorkFlowUserFileAttach, approve: true, nameof(WA_Apprv_ApprovalWorkFlowUser_Approve));

    [HttpPost]
    public async Task<IActionResult> WA_Apprv_ApprovalWorkFlowUser_Reject(
        MgRQ_Apprv_ApprovalWorkFlowUser? objRQ_Apprv_ApprovalWorkFlowUser,
        string? strApprv_ApprovalWorkFlowUser,
        string? strApprv_ApprovalWorkFlowUserFileAttach)
        => await ProcessWorkflowDecisionAsync(objRQ_Apprv_ApprovalWorkFlowUser, strApprv_ApprovalWorkFlowUser, strApprv_ApprovalWorkFlowUserFileAttach, approve: false, nameof(WA_Apprv_ApprovalWorkFlowUser_Reject));

    private async Task<IActionResult> ProcessWorkflowDecisionAsync(
        MgRQ_Apprv_ApprovalWorkFlowUser? bound,
        string? strWfUser,
        string? strFiles,
        bool approve,
        string actionName)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        if (!string.IsNullOrWhiteSpace(strWfUser))
            rq.Apprv_ApprovalWorkFlowUser = TryDeserialize<ApprvApprovalWorkFlowUser>(strWfUser) ?? rq.Apprv_ApprovalWorkFlowUser;
        if (!string.IsNullOrWhiteSpace(strFiles))
            rq.Lst_Apprv_ApprovalWorkFlowUserFileAttach = TryDeserialize<List<ApprvApprovalWorkFlowUserFileAttach>>(strFiles) ?? rq.Lst_Apprv_ApprovalWorkFlowUserFileAttach;

        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var wfIn = rq.Apprv_ApprovalWorkFlowUser
                ?? throw new MgBizException(MgErr.Apprv_WorkFlowUser_Approve, "Thiếu thông tin Apprv_ApprovalWorkFlowUser.");
            var codeSys = wfIn.ApprvCodeSys?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(codeSys))
                throw new MgBizException(MgErr.Apprv_WorkFlowUser_Approve, "Thiếu ApprvCodeSys.");

            var actor = !string.IsNullOrWhiteSpace(wfIn.UserCodeActual) ? wfIn.UserCodeActual.Trim()
                : !string.IsNullOrWhiteSpace(rq.WAUserCode) ? rq.WAUserCode.Trim() : user;
            var now = NowUtcStr();

            var apprv = await Db.ApprvApprovals.FirstOrDefaultAsync(x => x.ApprvCodeSys == codeSys);
            if (apprv is { ApprvStatus: "APPROVE" or "REJECT" or "CANCEL" })
                throw new MgBizException(MgErr.Apprv_WorkFlowUser_Approve, $"Hồ sơ '{codeSys}' đã ở trạng thái '{apprv.ApprvStatus}', không thể xử lý lại.");

            var wfUsers = await Db.ApprvApprovalWorkFlowUsers.Where(x => x.ApprvCodeSys == codeSys).OrderBy(x => x.Idx).ToListAsync();
            var target = (wfIn.Idx > 0
                    ? wfUsers.FirstOrDefault(x => x.Idx == wfIn.Idx && x.ApprvStatusWFUser == "PENDING")
                    : null)
                ?? wfUsers.FirstOrDefault(x =>
                    x.ApprvStatusWFUser == "PENDING" &&
                    (string.Equals(x.UserCodeActual, actor, StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(x.UserCodeInit, actor, StringComparison.OrdinalIgnoreCase)))
                ?? wfUsers.FirstOrDefault(x => x.ApprvStatusWFUser == "PENDING");

            if (target == null)
                throw new MgBizException(MgErr.Apprv_WorkFlowUser_Approve, $"Không tìm thấy bước duyệt cho '{codeSys}'.");

            if (approve)
            {
                target.ApprvStatusWFUser = "APPROVE";
                target.ApprDTimeUTC = now;
                target.ApprBy = actor;
            }
            else
            {
                target.ApprvStatusWFUser = "REJECT";
                target.RejectDTimeUTC = now;
                target.RejectBy = actor;
            }
            if (!string.IsNullOrWhiteSpace(wfIn.Remark)) target.Remark = wfIn.Remark;
            target.LogLUDTimeUTC = now; target.LogLUBy = actor;

            if (rq.Lst_Apprv_ApprovalWorkFlowUserFileAttach != null)
            {
                foreach (var fa in rq.Lst_Apprv_ApprovalWorkFlowUserFileAttach)
                {
                    fa.Id = 0; fa.ApprvCodeSys = codeSys; fa.Idx = target.Idx;
                    fa.UserCodeInit = target.UserCodeInit; fa.UserCodeActual = actor;
                    Db.ApprvApprovalWorkFlowUserFileAttaches.Add(fa);
                }
            }

            var wfs = await Db.ApprvApprovalWorkFlows.Where(x => x.ApprvCodeSys == codeSys).ToListAsync();
            foreach (var wf in wfs.Where(x => x.Idx == target.Idx))
            {
                wf.ApprvStatusWF = approve ? "APPROVE" : "REJECT";
                wf.LogLUDTimeUTC = now; wf.LogLUBy = actor;
            }

            if (apprv != null)
            {
                if (!approve)
                {
                    apprv.ApprvStatus = "REJECT";
                    apprv.RejectDTimeUTC = now;
                    apprv.RejectBy = actor;
                }
                else if (wfUsers.All(u => u.ApprvStatusWFUser == "APPROVE"))
                {
                    apprv.ApprvStatus = "APPROVE";
                    apprv.ApprDTimeUTC = now;
                    apprv.ApprBy = actor;
                }
                apprv.LUDTimeUTC = now; apprv.LUBy = actor;
                apprv.LogLUDTimeUTC = now; apprv.LogLUBy = actor;
            }

            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Lst_Apprv_ApprovalWorkFlowUser = new[] { target }
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    // ========================================================================
    // 5. WA_Mst_Template_Get
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Mst_Template_Get(MgRQ_Mst_Template? objRQ_Mst_Template, string? strTplCodeSys)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_Template);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstTemplates.AsNoTracking().Where(x => x.FlagActive == "1");
            var tplCode = !string.IsNullOrWhiteSpace(strTplCodeSys) ? strTplCodeSys.Trim() : rq.Mst_Template?.TplCodeSys?.Trim();
            if (!string.IsNullOrWhiteSpace(tplCode))
                q = q.Where(x => x.TplCodeSys == tplCode);

            var templates = await q.OrderBy(x => x.TplCodeSys).ToListAsync();
            var codes = templates.Select(x => x.TplCodeSys).ToList();
            var fields = await Db.TplDynamicFields.AsNoTracking().Where(x => codes.Contains(x.TplCodeSys)).OrderBy(x => x.Idx).ToListAsync();
            var flows = await Db.TplSignFlows.AsNoTracking().Where(x => codes.Contains(x.TplCodeSys)).OrderBy(x => x.Idx).ToListAsync();
            var flowUsers = await Db.TplSignFlowUsers.AsNoTracking().Where(x => codes.Contains(x.TplCodeSys)).OrderBy(x => x.Idx).ToListAsync();
            var cats = await Db.MstCategoryTemplateTypes.AsNoTracking().Where(x => x.FlagActive == "1").ToListAsync();

            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                UrlBase = $"{Request?.Scheme}://{Request?.Host}",
                Lst_Mst_Template = templates,
                Lst_Tpl_DynamicField = fields,
                Lst_Tpl_WorkFlow = flows,
                Lst_Tpl_WorkFlowUser = flowUsers,
                Lst_Mst_CategoryTemplateType = cats
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_Template_Get), tid)); }
    }

    // ========================================================================
    // 6-7. WA_Seq_Common_Get & WA_Seq_Common_GetMulti
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Seq_Common_Get(MgRQ_Apprv_Seq_Common? objRQ_Seq_Common)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Seq_Common);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var seqType = rq.SequenceType ?? rq.Seq_Common?.SequenceType ?? "APPRVCODE";
            var val = await NextSeqAsync(seqType, "APV", rq.Seq_Common?.Param_Prefix, rq.Seq_Common?.Param_Postfix);
            return PascalJson(BuildOkEntry(BuildSysInfo(tid, val)));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Seq_Common_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Seq_Common_GetMulti(MgRQ_Apprv_Seq_Common? objRQ_Seq_Common)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Seq_Common);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var seqType = rq.SequenceType ?? rq.Seq_Common?.SequenceType ?? "APPRVCODE";
            if (!int.TryParse(rq.SequenceAmount ?? rq.Seq_Common?.SequenceAmount, out var amt) || amt <= 0) amt = 1;
            if (amt > 100) amt = 100;

            var list = new List<string>(amt);
            for (var i = 0; i < amt; i++)
                list.Add(await NextSeqAsync(seqType, "APV", rq.Seq_Common?.Param_Prefix, rq.Seq_Common?.Param_Postfix));

            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid, list.FirstOrDefault() ?? ""),
                Lst_SeqCode = list
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Seq_Common_GetMulti), tid)); }
    }

    // ========================================================================
    // 8-10. WA_Mst_DataType_Get, WA_Mst_ApprovalType_Get, WA_Sys_User_Get
    // ========================================================================
    [HttpPost]
    public async Task<IActionResult> WA_Mst_DataType_Get(MgRQ_Mst_DataType? objRQ_Mst_DataType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_DataType);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstDataTypes.AsNoTracking().Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.Mst_DataType?.DataType))
                q = q.Where(x => x.DataType == rq.Mst_DataType.DataType.Trim());
            var list = await q.OrderBy(x => x.DataType).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_DataType = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_DataType_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Mst_ApprovalType_Get(MgRQ_Mst_ApprovalType? objRQ_Mst_ApprovalType)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_ApprovalType);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var q = Db.MstApprovalTypes.AsNoTracking().Where(x => x.FlagActive == "1");
            if (!string.IsNullOrWhiteSpace(rq.Mst_ApprovalType?.ApprovalType))
                q = q.Where(x => x.ApprovalType == rq.Mst_ApprovalType.ApprovalType.Trim());
            var list = await q.OrderBy(x => x.ApprovalType).ToListAsync();
            return PascalJson(BuildOkEntry(new { c_K_DT_Sys = BuildSysInfo(tid), Lst_Mst_ApprovalType = list }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Mst_ApprovalType_Get), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Sys_User_Get(MgRQ_Sys_User_W4? objRQ_Sys_User)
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
            var uCode = rq.Sys_User?.UserCode?.Trim() ?? rq.userCode?.Trim();
            if (!string.IsNullOrWhiteSpace(uCode))
                q = q.Where(x => x.UserCode == uCode);
            if (!string.IsNullOrWhiteSpace(rq.keyword))
            {
                var kw = $"%{rq.keyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.UserCode, kw) || EF.Functions.Like(x.UserName, kw));
            }
            var users = (await q.OrderBy(x => x.UserCode).ToListAsync()).Select(u => new SysUserAccount
            {
                Id = u.Id, OrgId = u.OrgId, UserCode = u.UserCode, NetworkID = u.NetworkID, UserName = u.UserName,
                UserPassword = "", PhoneNo = u.PhoneNo, EMail = u.EMail, MST = u.MST, OrganCode = u.OrganCode,
                DepartmentCode = u.DepartmentCode, Position = u.Position, VerificationCode = "", Avatar = u.Avatar,
                UUID = u.UUID, FlagDLAdmin = u.FlagDLAdmin, FlagSysAdmin = u.FlagSysAdmin, FlagNNTAdmin = u.FlagNNTAdmin,
                FlagSaleAdmin = u.FlagSaleAdmin, OrgID = u.OrgID, CustomerCodeSys = u.CustomerCodeSys, CustomerCode = u.CustomerCode,
                CustomerName = u.CustomerName, FlagActive = u.FlagActive, LogLUDTimeUTC = u.LogLUDTimeUTC, LogLUBy = u.LogLUBy,
                ACId = u.ACId, ACAvatar = u.ACAvatar, ACEmail = u.ACEmail, ACLanguage = u.ACLanguage, ACName = u.ACName,
                ACPhone = u.ACPhone, ACTimeZone = u.ACTimeZone
            }).ToList();
            var codes = users.Select(x => x.UserCode).ToList();
            var groups = await Db.SysUserInGroups.AsNoTracking().Where(x => codes.Contains(x.UserCode)).ToListAsync();
            return PascalJson(BuildOkEntry(new
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                Lst_Sys_User = users,
                Lst_Sys_UserInGroup = groups
            }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(WA_Sys_User_Get), tid)); }
    }
}
