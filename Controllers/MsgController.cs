using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;
using System.Text.Json;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 MsgController.cs (11 POST actions) — Phiên chat Messenger, Tin nhắn, Ghim &amp; Tệp đính kèm.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/MsgController.cs &amp; Msg.cs
/// </summary>
public class MsgController : MgApiControllerBase
{
    private const string CtrlName = "Msg";
    private readonly IWebHostEnvironment _env;

    public MsgController(AppDbContext db, IConfiguration cfg, IWebHostEnvironment env) : base(db, cfg)
    {
        _env = env;
    }

    private void CheckMsgGateway(MgRQ_Msg rq)
    {
        var gwU = !string.IsNullOrEmpty(rq.GwUserCode) ? rq.GwUserCode : Request?.Headers["GwUserCode"].FirstOrDefault();
        var gwP = !string.IsNullOrEmpty(rq.GwPassword) ? rq.GwPassword : Request?.Headers["GwPassword"].FirstOrDefault();
        if (!string.IsNullOrEmpty(gwU) || !string.IsNullOrEmpty(gwP))
            CheckGatewayAuthentication(gwU, gwP);
    }

    private static object ToMsgDto(MsgMessage m) => new
    {
        m.SessionId,
        m.Idx,
        m.Detail,
        File = string.IsNullOrWhiteSpace(m.FileUrl) && string.IsNullOrWhiteSpace(m.FileName)
            ? null
            : new { Url = m.FileUrl, FileName = m.FileName, Name = m.FileName, FileSize = m.FileSize },
        m.Activ,
        m.Status,
        m.IsPinned,
        User = new { Id = m.UserId, FullName = m.UserFullName, Email = m.UserEmail },
        m.Date,
        m.Time,
        m.CreateDTime,
        QuoteMessage = m.QuoteIdx > 0 ? new { Idx = m.QuoteIdx } : null
    };

    [HttpGet]
    public async Task<IActionResult> Index(long? sessionId, string? q)
    {
        var sessions = await Db.MsgSessions.AsNoTracking().OrderByDescending(x => x.SessionId).Take(50).ToListAsync();
        var activeSid = sessionId ?? sessions.FirstOrDefault()?.SessionId ?? 0;

        var qMsg = Db.MsgMessages.AsNoTracking().AsQueryable();
        if (activeSid > 0) qMsg = qMsg.Where(x => x.SessionId == activeSid);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qMsg = qMsg.Where(x => EF.Functions.Like(x.Detail, kw) || EF.Functions.Like(x.UserFullName, kw));
        }

        ViewBag.Sessions = sessions;
        ViewBag.ActiveSessionId = activeSid;
        ViewBag.Q = q ?? "";
        ViewBag.Messages = await qMsg.OrderByDescending(x => x.Idx).Take(100).ToListAsync();
        ViewBag.Attachments = await Db.MsgAttachments.AsNoTracking().OrderByDescending(x => x.Id).Take(50).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Msg_CreateSession(MgRQ_Msg? objRQ_Msg, string? strUserIdList)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Msg);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckMsgGateway(rq);
            if (!string.IsNullOrWhiteSpace(strUserIdList))
                rq.UserIdList = TryDeserialize<List<long>>(strUserIdList) ?? rq.UserIdList;
            if (string.IsNullOrWhiteSpace(rq.Name))
                throw new MgBizException(MgErr.CmSys_InvalidOutSite, "Thiếu tên phiên chat Name.");

            var nextSid = (await Db.MsgSessions.MaxAsync(x => (long?)x.SessionId) ?? 2000) + 1;
            var now = NowUtcStr();
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var session = new MsgSession
            {
                SessionId = nextSid,
                ContactId = rq.UserIdList?.FirstOrDefault() ?? 0,
                Title = rq.Name.Trim(),
                Summary = "",
                UserListJson = JsonSerializer.Serialize(rq.UserIdList ?? new List<long>()),
                Type = (rq.UserIdList?.Count ?? 0) > 2 ? "Group" : "Direct",
                ViewStatus = "Normal",
                IsHost = true,
                OrgID = string.IsNullOrWhiteSpace(rq.OrgID) ? orgId : rq.OrgID.Trim(),
                CreateDTime = now,
                LastMessageTime = now,
                Time = DateTime.UtcNow.ToString("HH:mm"),
                CreateBy = actor
            };
            Db.MsgSessions.Add(session);
            await Db.SaveChangesAsync();

            return PascalJson(BuildOkEntry(session));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Msg_CreateSession), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> Msg_GetChatMessages(MgRQ_Msg? objRQ_Msg)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Msg);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckMsgGateway(rq);
            if (rq.sessionId <= 0)
                throw new MgBizException(MgErr.CmSys_InvalidOutSite, "Thiếu sessionId.");

            var q = Db.MsgMessages.AsNoTracking().Where(x => x.SessionId == rq.sessionId && x.Status != "Deleted");
            if (rq.minIdx > 0) q = q.Where(x => x.Idx >= rq.minIdx);
            if (rq.maxIdx > 0) q = q.Where(x => x.Idx <= rq.maxIdx);
            var take = rq.MsgPageSize > 0 ? Math.Min(rq.MsgPageSize, 200) : 50;

            var list = await q.OrderByDescending(x => x.Idx).Take(take).ToListAsync();
            return PascalJson(BuildOkEntry(list.OrderBy(x => x.Idx).Select(ToMsgDto).ToList()));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Msg_GetChatMessages), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> Msg_SendMessage(MgRQ_Msg? objRQ_Msg)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Msg);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckMsgGateway(rq);
            var sess = await Db.MsgSessions.FirstOrDefaultAsync(x => x.SessionId == rq.sessionId)
                ?? throw new MgBizException(MgErr.CmSys_InvalidOutSite, $"Không tìm thấy phiên chat {rq.sessionId}.");
            if (string.IsNullOrWhiteSpace(rq.detail))
                throw new MgBizException(MgErr.CmSys_InvalidOutSite, "Nội dung tin nhắn detail không được để trống.");

            var nextIdx = (await Db.MsgMessages.Where(x => x.SessionId == rq.sessionId).MaxAsync(x => (int?)x.Idx) ?? 0) + 1;
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var utc = DateTime.UtcNow;
            var msg = new MsgMessage
            {
                SessionId = rq.sessionId,
                Idx = nextIdx,
                Detail = rq.detail.Trim(),
                Activ = "Normal",
                Status = "Normal",
                UserFullName = actor,
                Date = utc.ToString("yyyy-MM-dd"),
                Time = utc.ToString("HH:mm"),
                CreateDTime = utc.ToString("yyyy-MM-dd HH:mm:ss"),
                QuoteIdx = rq.quote,
                OrgID = string.IsNullOrWhiteSpace(rq.OrgID) ? orgId : rq.OrgID.Trim()
            };
            Db.MsgMessages.Add(msg);
            sess.Summary = msg.Detail.Length > 80 ? msg.Detail[..80] : msg.Detail;
            sess.LastMessageTime = msg.CreateDTime;
            sess.Time = msg.Time;
            sess.UnreadCount++;
            await Db.SaveChangesAsync();

            return PascalJson(BuildOkEntry(ToMsgDto(msg)));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Msg_SendMessage), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> Msg_EditMessage(MgRQ_Msg? objRQ_Msg)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Msg);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckMsgGateway(rq);
            var msg = await Db.MsgMessages.FirstOrDefaultAsync(x => x.SessionId == rq.sessionId && x.Idx == (int)rq.idx)
                ?? throw new MgBizException(MgErr.CmSys_InvalidOutSite, $"Không tìm thấy tin nhắn #{rq.idx} trong phiên {rq.sessionId}.");

            if (!string.IsNullOrWhiteSpace(rq.detail)) msg.Detail = rq.detail.Trim();
            if (rq.quote > 0) msg.QuoteIdx = rq.quote;
            msg.Status = "Edited";
            await Db.SaveChangesAsync();

            return PascalJson(BuildOkEntry(ToMsgDto(msg)));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Msg_EditMessage), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> Msg_SendFile(MgRQ_Msg? objRQ_Msg)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Msg);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckMsgGateway(rq);
            var sess = await Db.MsgSessions.FirstOrDefaultAsync(x => x.SessionId == rq.sessionId)
                ?? throw new MgBizException(MgErr.CmSys_InvalidOutSite, $"Không tìm thấy phiên chat {rq.sessionId}.");
            if (string.IsNullOrWhiteSpace(rq.fileName) && string.IsNullOrWhiteSpace(rq.url))
                throw new MgBizException(MgErr.CmSys_InvalidOutSite, "Thiếu thông tin fileName hoặc url.");

            var nextIdx = (await Db.MsgMessages.Where(x => x.SessionId == rq.sessionId).MaxAsync(x => (int?)x.Idx) ?? 0) + 1;
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var utc = DateTime.UtcNow;
            var msg = new MsgMessage
            {
                SessionId = rq.sessionId,
                Idx = nextIdx,
                Detail = rq.detail ?? "",
                FileName = (rq.fileName ?? "").Trim(),
                FileUrl = (rq.url ?? "").Trim(),
                Activ = "SendFile",
                Status = "Normal",
                UserFullName = actor,
                Date = utc.ToString("yyyy-MM-dd"),
                Time = utc.ToString("HH:mm"),
                CreateDTime = utc.ToString("yyyy-MM-dd HH:mm:ss"),
                QuoteIdx = rq.quote,
                OrgID = string.IsNullOrWhiteSpace(rq.OrgID) ? orgId : rq.OrgID.Trim()
            };
            Db.MsgMessages.Add(msg);
            sess.Summary = $"[File] {msg.FileName}";
            sess.LastMessageTime = msg.CreateDTime;
            sess.Time = msg.Time;
            await Db.SaveChangesAsync();

            return PascalJson(BuildOkEntry(ToMsgDto(msg)));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Msg_SendFile), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> Msg_PinMessage(MgRQ_Msg? objRQ_Msg)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Msg);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckMsgGateway(rq);
            var msg = await Db.MsgMessages.FirstOrDefaultAsync(x => x.SessionId == rq.sessionId && x.Idx == (int)rq.idx)
                ?? throw new MgBizException(MgErr.CmSys_InvalidOutSite, $"Không tìm thấy tin nhắn #{rq.idx}.");
            msg.IsPinned = true;
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(ToMsgDto(msg)));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Msg_PinMessage), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> Msg_UnpinMessage(MgRQ_Msg? objRQ_Msg)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Msg);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckMsgGateway(rq);
            var msg = await Db.MsgMessages.FirstOrDefaultAsync(x => x.SessionId == rq.sessionId && x.Idx == (int)rq.idx)
                ?? throw new MgBizException(MgErr.CmSys_InvalidOutSite, $"Không tìm thấy tin nhắn #{rq.idx}.");
            msg.IsPinned = false;
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(ToMsgDto(msg)));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Msg_UnpinMessage), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> Msg_MarkAsRead(MgRQ_Msg? objRQ_Msg)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Msg);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckMsgGateway(rq);
            var sess = await Db.MsgSessions.FirstOrDefaultAsync(x => x.SessionId == rq.sessionId)
                ?? throw new MgBizException(MgErr.CmSys_InvalidOutSite, $"Không tìm thấy phiên chat {rq.sessionId}.");
            var maxIdx = await Db.MsgMessages.Where(x => x.SessionId == rq.sessionId).MaxAsync(x => (int?)x.Idx) ?? 0;
            sess.ReadIdx = maxIdx;
            sess.UnreadCount = 0;
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(sess));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Msg_MarkAsRead), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> Msg_DeleteMessage(MgRQ_Msg? objRQ_Msg)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Msg);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckMsgGateway(rq);
            var msg = await Db.MsgMessages.FirstOrDefaultAsync(x => x.SessionId == rq.sessionId && x.Idx == (int)rq.idx)
                ?? throw new MgBizException(MgErr.CmSys_InvalidOutSite, $"Không tìm thấy tin nhắn #{rq.idx}.");
            msg.Status = "Deleted";
            msg.IsPinned = false;
            await Db.SaveChangesAsync();
            return PascalJson(BuildOkEntry(ToMsgDto(msg)));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Msg_DeleteMessage), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> Msg_LoadPinMessage(MgRQ_Msg? objRQ_Msg)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Msg);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, _) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckMsgGateway(rq);
            var pinned = await Db.MsgMessages.AsNoTracking()
                .Where(x => x.SessionId == rq.sessionId && x.IsPinned && x.Status != "Deleted")
                .OrderByDescending(x => x.Idx)
                .FirstOrDefaultAsync();
            return PascalJson(BuildOkEntry(pinned != null ? ToMsgDto(pinned) : (object?)null!));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Msg_LoadPinMessage), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> Msg_UploadFile(MgRQ_Msg? objRQ_Msg)
    {
        var rq = await ReadRequestOrBoundAsync(objRQ_Msg);
        var (token, _, orgId, _) = ExtractHeaders();
        var tid = GetNextTId();
        var (ok, user) = await CheckAuthorizeAsync(token, orgId);
        if (!ok) return AuthorizeFailedJson();

        try
        {
            CheckMsgGateway(rq);
            byte[]? bytes = rq.fileByteArray;
            var rawName = rq.fileName;

            if ((bytes == null || bytes.Length == 0) && !string.IsNullOrWhiteSpace(rq.fileBase64))
                bytes = Convert.FromBase64String(rq.fileBase64);

            if ((bytes == null || bytes.Length == 0) && Request?.HasFormContentType == true && Request.Form.Files.Count > 0)
            {
                var formFile = Request.Form.Files[0];
                if (string.IsNullOrWhiteSpace(rawName)) rawName = formFile.FileName;
                using var ms = new MemoryStream();
                await formFile.CopyToAsync(ms);
                bytes = ms.ToArray();
            }

            if (bytes == null || bytes.Length == 0)
                throw new MgBizException(MgErr.CmSys_InvalidOutSite, "Thiếu dữ liệu tệp tải lên.");

            var safeName = Path.GetFileName((rawName ?? "msg_upload.bin").Trim());
            if (string.IsNullOrWhiteSpace(safeName) || safeName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                throw new MgBizException(MgErr.CmSys_InvalidOutSite, "Tên tệp không hợp lệ.");

            var sub = Path.Combine("UploadedFiles", "Msg", DateTime.UtcNow.ToString("yyyy-MM-dd"));
            var dirFull = Path.GetFullPath(Path.Combine(_env.ContentRootPath, sub));
            Directory.CreateDirectory(dirFull);
            var storedName = $"{Guid.NewGuid():N}_{safeName}";
            var fullPath = Path.GetFullPath(Path.Combine(dirFull, storedName));
            if (!fullPath.StartsWith(dirFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new MgBizException(MgErr.CmSys_InvalidOutSite, "Đường dẫn tệp không hợp lệ.");

            await System.IO.File.WriteAllBytesAsync(fullPath, bytes);
            var url = "/" + sub.Replace('\\', '/') + "/" + storedName;
            var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            var att = new MsgAttachment
            {
                AttachmentId = "ATT_" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant(),
                SessionId = rq.sessionId,
                Url = url,
                FileName = storedName,
                Name = safeName,
                FileSize = bytes.LongLength,
                OrgID = string.IsNullOrWhiteSpace(rq.OrgID) ? orgId : rq.OrgID.Trim(),
                CreateDTime = NowUtcStr(),
                CreateBy = actor
            };
            Db.MsgAttachments.Add(att);
            await Db.SaveChangesAsync();

            return PascalJson(BuildOkEntry(new { att.Url, att.FileName, att.Name, att.FileSize, att.AttachmentId }));
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(Msg_UploadFile), tid)); }
    }
}
