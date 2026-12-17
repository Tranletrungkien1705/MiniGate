using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MstUserBlackListController.cs (1 POST action) — Danh sách đen người dùng (Mst_UserBlackList).
/// Nguồn canonical: MG.MobileGate.Biz.Web/Controllers/MstUserBlackListController.cs &amp; zTemp.cs
/// </summary>
[Authorize(Policy = "ApiMutation")]
public class MstUserBlackListController : MgApiControllerBase
{
    private const string CtrlName = "MstUserBlackList";

    public MstUserBlackListController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }


    [HttpPost]
    public async Task<IActionResult> WA_Mst_UserBlackList_Save(MgRQ_Mst_UserBlackList? objRQ_Mst_UserBlackList)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Mst_UserBlackList);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var item = rq.Mst_UserBlackList
                ?? throw new MgBizException(MgErr.GatewayCore_Mst_UserBlackList_Save, "Thiếu thông tin Mst_UserBlackList.");

            var userCode = item.UserCode?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(userCode))
                throw new MgBizException(MgErr.GatewayCore_Mst_UserBlackList_Save, "Thiếu UserCode.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var isDelete = string.Equals(rq.FlagIsDelete?.Trim(), "1", StringComparison.Ordinal);

            await using var tx = await Db.Database.BeginTransactionAsync();
            MstUserBlackList? saved = null;
            try
            {
                var existing = await Db.MstUserBlackLists.FirstOrDefaultAsync(x => x.UserCode == userCode);
                if (isDelete)
                {
                    if (existing != null)
                    {
                        Db.MstUserBlackLists.Remove(existing);
                        await Db.SaveChangesAsync();
                    }
                    await tx.CommitAsync();
                    return ServiceSuccess(new MgRT_Mst_UserBlackList
                    {
                        c_K_DT_Sys = BuildSysInfo(tid),
                        MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 0, MyTotal = 0 },
                        Lst_Mst_UserBlackList = new List<MstUserBlackList>()
                    });
                }

                if (existing == null)
                {
                    saved = new MstUserBlackList
                    {
                        UserCode = userCode,
                        NetworkID = string.IsNullOrWhiteSpace(item.NetworkID) ? (string.IsNullOrWhiteSpace(rq.NetworkID) ? netId : rq.NetworkID.Trim()) : item.NetworkID.Trim(),
                        ProviderCode = item.ProviderCode?.Trim() ?? "LOCAL",
                        UserName = item.UserName?.Trim() ?? "",
                        UserPassword = "",
                        PhoneNo = item.PhoneNo?.Trim() ?? "",
                        EMail = item.EMail?.Trim() ?? "",
                        UUID = item.UUID?.Trim() ?? "",
                        FlagActive = string.IsNullOrWhiteSpace(item.FlagActive) ? "1" : item.FlagActive.Trim(),
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    };
                    Db.MstUserBlackLists.Add(saved);
                }
                else
                {
                    // Partial update anti-wipe
                    if (!string.IsNullOrWhiteSpace(item.ProviderCode)) existing.ProviderCode = item.ProviderCode.Trim();
                    if (!string.IsNullOrWhiteSpace(item.UserName)) existing.UserName = item.UserName.Trim();
                    if (!string.IsNullOrWhiteSpace(item.PhoneNo)) existing.PhoneNo = item.PhoneNo.Trim();
                    if (!string.IsNullOrWhiteSpace(item.EMail)) existing.EMail = item.EMail.Trim();
                    if (!string.IsNullOrWhiteSpace(item.UUID)) existing.UUID = item.UUID.Trim();
                    if (!string.IsNullOrWhiteSpace(item.FlagActive)) existing.FlagActive = item.FlagActive.Trim();
                    existing.LogLUDTimeUTC = now;
                    existing.LogLUBy = actor;
                    saved = existing;
                }

                await Db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch
            {
                await tx.RollbackAsync();
                throw;
            }

            return ServiceSuccess(new MgRT_Mst_UserBlackList
            {
                c_K_DT_Sys = BuildSysInfo(tid),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_Mst_UserBlackList = new List<MstUserBlackList> { RedactBlackList(saved) }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Mst_UserBlackList(), CtrlName, nameof(WA_Mst_UserBlackList_Save), tid); }
    }

    private static MstUserBlackList RedactBlackList(MstUserBlackList b) => new()
    {
        Id = b.Id,
        UserCode = b.UserCode,
        NetworkID = b.NetworkID,
        ProviderCode = b.ProviderCode,
        UserName = b.UserName,
        UserPassword = "",
        PhoneNo = b.PhoneNo,
        EMail = b.EMail,
        UUID = b.UUID,
        FlagActive = b.FlagActive,
        LogLUDTimeUTC = b.LogLUDTimeUTC,
        LogLUBy = b.LogLUBy
    };
}
