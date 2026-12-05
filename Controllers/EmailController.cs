using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 EmailController.cs (2 POST actions) — Gửi Email hàng loạt &amp; Email kích hoạt tài khoản Inos.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/EmailController.cs &amp; Email.cs
/// </summary>
public class EmailController : MgApiControllerBase
{
    private const string CtrlName = "Email";

    public EmailController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? status)
    {
        var qry = Db.EmailBatchSendEmails.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qry = qry.Where(x => EF.Functions.Like(x.BatchNo, kw) || EF.Functions.Like(x.Subject, kw) || EF.Functions.Like(x.TEmailCode, kw));
        }
        if (!string.IsNullOrWhiteSpace(status))
            qry = qry.Where(x => x.BatchStatus == status.Trim());

        ViewBag.Q = q ?? "";
        ViewBag.Status = status ?? "";
        ViewBag.Items = await qry.OrderByDescending(x => x.Id).Take(100).ToListAsync();
        ViewBag.Details = await Db.EmailBatchSendEmailDtls.AsNoTracking().OrderByDescending(x => x.Id).Take(200).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WA_Email_BatchSendEmail_SaveAndSend(MgRQ_Email_BatchSendEmail? objRQ_Email_BatchSendEmail)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Email_BatchSendEmail);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var hdr = rq.Email_BatchSendEmail
                ?? throw new MgBizException(MgErr.Email_BatchSendEmail_SaveAndSend, "Thiếu thông tin Email_BatchSendEmail.");

            var toList = rq.Lst_Email_BatchSendEmailTo ?? new List<MgEmailToDto>();
            if (toList.Count == 0)
                throw new MgBizException(MgErr.Email_BatchSendEmail_ToNotFound, "Danh sách người nhận (To) trống.");

            var validTo = toList.Where(x => !string.IsNullOrWhiteSpace(x.EmailCode) && x.EmailCode.Contains('@')).ToList();
            if (validTo.Count == 0)
                throw new MgBizException(MgErr.Email_BatchSendEmail_ToInvalid, "Không có địa chỉ email To hợp lệ.");

            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            var batchNo = string.IsNullOrWhiteSpace(hdr.BatchNo) ? await NextSeqAsync("EMAILBATCH", "EMAIL") : hdr.BatchNo.Trim();

            var batch = new EmailBatchSendEmail
            {
                BatchNo = batchNo,
                NetworkID = string.IsNullOrWhiteSpace(hdr.NetworkID) ? (string.IsNullOrWhiteSpace(rq.NetworkID) ? netId : rq.NetworkID.Trim()) : hdr.NetworkID.Trim(),
                ConfigCode = string.IsNullOrWhiteSpace(hdr.ConfigCode) ? "SMTP_DEFAULT" : hdr.ConfigCode.Trim(),
                TEmailCode = string.IsNullOrWhiteSpace(hdr.TEmailCode) ? "CUSTOM" : hdr.TEmailCode.Trim(),
                Subject = (hdr.Subject ?? "").Trim(),
                BodyText = hdr.BodyText ?? "",
                BodyHTML = hdr.BodyHTML ?? "",
                WSPath = hdr.WSPath ?? "",
                CreatedDate = today,
                EffectDate = string.IsNullOrWhiteSpace(hdr.EffectDate) ? today : hdr.EffectDate.Trim(),
                SendBy = actor,
                DealerCode = string.IsNullOrWhiteSpace(hdr.DealerCode) ? "ROOT" : hdr.DealerCode.Trim(),
                BatchStatus = "SENT",
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };
            Db.EmailBatchSendEmails.Add(batch);

            foreach (var to in validTo)
                Db.EmailBatchSendEmailDtls.Add(new EmailBatchSendEmailDtl { BatchNo = batchNo, RecipientType = "TO", EmailCode = to.EmailCode!.Trim(), LogLUDTimeUTC = now, LogLUBy = actor });
            foreach (var cc in (rq.Lst_Email_BatchSendEmailCC ?? new()).Where(x => !string.IsNullOrWhiteSpace(x.EmailCode)))
                Db.EmailBatchSendEmailDtls.Add(new EmailBatchSendEmailDtl { BatchNo = batchNo, RecipientType = "CC", EmailCode = cc.EmailCode!.Trim(), LogLUDTimeUTC = now, LogLUBy = actor });
            foreach (var bcc in (rq.Lst_Email_BatchSendEmailBCC ?? new()).Where(x => !string.IsNullOrWhiteSpace(x.EmailCode)))
                Db.EmailBatchSendEmailDtls.Add(new EmailBatchSendEmailDtl { BatchNo = batchNo, RecipientType = "BCC", EmailCode = bcc.EmailCode!.Trim(), LogLUDTimeUTC = now, LogLUBy = actor });
            foreach (var att in (rq.Lst_Email_BatchSendEmailFileAttach ?? new()).Where(x => !string.IsNullOrWhiteSpace(x.FilePath)))
                Db.EmailBatchSendEmailDtls.Add(new EmailBatchSendEmailDtl { BatchNo = batchNo, RecipientType = "ATTACH", FilePath = att.FilePath!.Trim(), LogLUDTimeUTC = now, LogLUBy = actor });

            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Email_BatchSendEmail
            {
                c_K_DT_Sys = BuildSysInfo(tid, batchNo),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_Email_BatchSendEmail = new List<EmailBatchSendEmail> { batch }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Email_BatchSendEmail(), CtrlName, nameof(WA_Email_BatchSendEmail_SaveAndSend), tid); }
    }

    [HttpPost]
    public async Task<IActionResult> WA_Email_BatchSendEmail_MstSv_Inos_User_Send(MgRQ_Email_BatchSendEmail? objRQ_Email_BatchSendEmail)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Email_BatchSendEmail);
        var (token, netId, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckGatewayAuthentication(rq.GwUserCode, rq.GwPassword);
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var now = NowUtcStr();
            var today = DateTime.UtcNow.ToString("yyyy-MM-dd");

            var pendingUsers = await Db.MstSvInosUsers
                .Where(x => x.FlagActive == "1" && (x.FlagEmailActivate == "0" || x.FlagEmailSend == "0"))
                .Take(100)
                .ToListAsync();

            var batchNo = await NextSeqAsync("EMAILBATCH", "EMAIL");
            var batch = new EmailBatchSendEmail
            {
                BatchNo = batchNo,
                NetworkID = string.IsNullOrWhiteSpace(rq.NetworkID) ? netId : rq.NetworkID.Trim(),
                ConfigCode = "INOS_ACTIVATE",
                TEmailCode = "INOS_USER_ACTIVATE",
                Subject = string.IsNullOrWhiteSpace(rq.Email_BatchSendEmail?.Subject) ? "Kích hoạt tài khoản Inos" : rq.Email_BatchSendEmail.Subject.Trim(),
                BodyText = $"Đã gửi email kích hoạt cho {pendingUsers.Count} tài khoản MstSv_Inos_User.",
                BodyHTML = $"<p>Đã gửi email kích hoạt cho <b>{pendingUsers.Count}</b> tài khoản Inos.</p>",
                CreatedDate = today,
                EffectDate = today,
                SendBy = actor,
                DealerCode = "ROOT",
                BatchStatus = "SENT",
                LogLUDTimeUTC = now,
                LogLUBy = actor
            };
            Db.EmailBatchSendEmails.Add(batch);

            foreach (var u in pendingUsers)
            {
                u.FlagEmailSend = "1";
                u.LogLUDTimeUTC = now;
                u.LogLUBy = actor;
                if (!string.IsNullOrWhiteSpace(u.Email))
                {
                    Db.EmailBatchSendEmailDtls.Add(new EmailBatchSendEmailDtl
                    {
                        BatchNo = batchNo,
                        RecipientType = "TO",
                        EmailCode = u.Email,
                        LogLUDTimeUTC = now,
                        LogLUBy = actor
                    });
                }
            }

            await Db.SaveChangesAsync();

            return ServiceSuccess(new MgRT_Email_BatchSendEmail
            {
                c_K_DT_Sys = BuildSysInfo(tid, batchNo),
                MySummaryTable = new MgMySummaryTable { MyIdx = 0, MyCount = 1, MyTotal = 1 },
                Lst_Email_BatchSendEmail = new List<EmailBatchSendEmail> { batch }
            });
        }
        catch (Exception ex) { return ServiceError(ex, new MgRT_Email_BatchSendEmail(), CtrlName, nameof(WA_Email_BatchSendEmail_MstSv_Inos_User_Send), tid); }
    }
}
