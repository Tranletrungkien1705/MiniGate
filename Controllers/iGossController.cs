using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 100% iGossController.cs (53 POST actions) — Hội thoại CSKH, Công việc, Chat, KB, Khách hàng & Menu.
/// Nguồn canonical: idN.MobileGate.Biz.Web/Controllers/iGossController.cs
/// </summary>
public class iGossController : MgApiControllerBase
{
    private const string CtrlName = "iGoss";

    public iGossController(AppDbContext db, IConfiguration cfg) : base(db, cfg) { }

    private async Task<(bool Ok, string User, string NetId, string OrgId, MgRQ_Conversation Rq, IActionResult? Deny)> PrepareAsync(MgRQ_Conversation? bound)
    {
        var rq = await ReadRequestOrBoundAsync(bound);
        var (token, netId, orgId, _) = ExtractHeaders();
        // Theo nguồn iGossController.cs, CheckAuthorize được tắt để hỗ trợ AppID/AppSecret;
        // tuy nhiên nếu client gửi Bearer token thì vẫn phải verify chuẩn RS256/HS256 + exp/nbf.
        if (!string.IsNullOrWhiteSpace(token))
        {
            var (ok, authUser) = await CheckAuthorizeAsync(token, orgId);
            if (!ok) return (false, "", netId, orgId, rq, AuthorizeFailedJson());
            return (true, authUser, netId, orgId, rq, null);
        }
        var actor = string.IsNullOrWhiteSpace(rq.WAUserCode) ? "guest" : rq.WAUserCode.Trim();
        return (true, actor, netId, orgId, rq, null);
    }

    private IActionResult OkIgoss<T>(T data, string tid)
        => PascalJson(BuildOkEntry(data!));

    private static MgPageData<T> Paginate<T>(IReadOnlyList<T> all, int pageIndex, int pageSize)
    {
        var size = pageSize <= 0 ? 20 : Math.Min(pageSize, 500);
        var idx = Math.Max(0, pageIndex);
        var items = all.Skip(idx * size).Take(size).ToList();
        var total = all.Count;
        var pageCount = total == 0 ? 0 : (int)Math.Ceiling(total / (double)size);
        return new MgPageData<T> { PageIndex = idx, PageSize = size, PageCount = pageCount, ItemCount = total, DataList = items };
    }

    // ========================================================================
    // Razor Admin UI (/iGoss)
    // ========================================================================
    [HttpGet]
    public async Task<IActionResult> Index(string? q, int? statusId, string? workStatus)
    {
        var qConv = Db.IgossConversations.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qConv = qConv.Where(x => EF.Functions.Like(x.Title, kw) || EF.Functions.Like(x.LastMessageSumary, kw) || EF.Functions.Like(x.Tags, kw));
        }
        if (statusId.HasValue && statusId.Value > 0)
            qConv = qConv.Where(x => x.StatusId == statusId.Value);

        var qWork = Db.IgossWorks.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = $"%{q.Trim()}%";
            qWork = qWork.Where(x => EF.Functions.Like(x.Name, kw) || EF.Functions.Like(x.Description, kw));
        }
        if (!string.IsNullOrWhiteSpace(workStatus))
            qWork = qWork.Where(x => x.Status == workStatus.Trim());

        ViewBag.Q = q ?? "";
        ViewBag.StatusId = statusId;
        ViewBag.WorkStatus = workStatus ?? "";
        ViewBag.Conversations = await qConv.OrderByDescending(x => x.ConvId).Take(100).ToListAsync();
        ViewBag.Works = await qWork.OrderByDescending(x => x.WorkId).Take(100).ToListAsync();
        ViewBag.KBs = await Db.IgossKBs.AsNoTracking().OrderByDescending(x => x.KBId).Take(50).ToListAsync();
        ViewBag.ConvStatuses = await Db.IgossConvStatuses.AsNoTracking().OrderBy(x => x.StatusId).ToListAsync();
        ViewBag.ConvTypes = await Db.IgossConvTypes.AsNoTracking().OrderBy(x => x.TypeId).ToListAsync();
        ViewBag.Customers = await Db.IgossCustomers.AsNoTracking().OrderBy(x => x.CustomerId).ToListAsync();
        return View();
    }

    // ========================================================================
    // 1–17. Hội thoại (Conversation) & Tin nhắn (ConvMessage)
    // ========================================================================

    [HttpPost]
    public async Task<IActionResult> iGoss_ConvSearchGroupByCustomer(MgRQ_Conversation? objRQ_Conversation, string? strConvFilterModel)
    {
        var (ok, _, _, _, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        if (!string.IsNullOrWhiteSpace(strConvFilterModel)) rq.ConvFilterModel = TryDeserialize<MgConvFilterModel>(strConvFilterModel);
        var tid = GetNextTId();
        try
        {
            var f = rq.ConvFilterModel ?? new MgConvFilterModel();
            var q = FilterConversations(f);
            var convs = await q.OrderByDescending(x => x.Id).ToListAsync();
            var custIds = convs.Select(c => c.CustomerId).Distinct().ToList();
            var custs = await Db.IgossCustomers.AsNoTracking().Where(c => custIds.Contains(c.CustomerId)).ToListAsync();
            var grouped = custs.Select(cu => new
            {
                Customer = cu,
                Conversations = convs.Where(c => c.CustomerId == cu.CustomerId).ToList(),
                ConversationCount = convs.Count(c => c.CustomerId == cu.CustomerId)
            }).ToList();
            return OkIgoss(Paginate(grouped, f.PageIndex, f.PageSize), tid);
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(iGoss_ConvSearchGroupByCustomer), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_ConvDelete(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        try
        {
            var convId = rq.ConvId > 0 ? rq.ConvId : rq.Conversation?.ConvId ?? 0;
            var conv = await Db.IgossConversations.FirstOrDefaultAsync(x => x.ConvId == convId);
            if (conv == null) return OkIgoss(0, tid);
            Db.IgossConvMessages.RemoveRange(Db.IgossConvMessages.Where(m => m.ConvId == convId));
            Db.IgossConversations.Remove(conv);
            await Db.SaveChangesAsync();
            return OkIgoss(1, tid);
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(iGoss_ConvDelete), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> IGoss_ConvTypeGetAll(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, _, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        try { return OkIgoss(await Db.IgossConvTypes.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.TypeId).ToListAsync(), tid); }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(IGoss_ConvTypeGetAll), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_OrgUserGetAll(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, _, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        try { return OkIgoss(await Db.IgossUsers.AsNoTracking().OrderBy(x => x.UserId).ToListAsync(), tid); }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(iGoss_OrgUserGetAll), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_ConvStatusGetAll(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, _, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        try { return OkIgoss(await Db.IgossConvStatuses.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.StatusId).ToListAsync(), tid); }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(iGoss_ConvStatusGetAll), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_ConvPriorityGetAll(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, _, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        try { return OkIgoss(await Db.IgossConvPriorities.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.PriorityId).ToListAsync(), tid); }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(iGoss_ConvPriorityGetAll), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_ConvChannelGetAll(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, _, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        try { return OkIgoss(await Db.IgossConvChannels.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.ChannelId).ToListAsync(), tid); }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(iGoss_ConvChannelGetAll), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_ConvQuickSearch(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        try
        {
            var q = Db.IgossConversations.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.Keyword))
            {
                var kw = $"%{rq.Keyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.Title, kw) || EF.Functions.Like(x.LastMessageSumary, kw) || EF.Functions.Like(x.Tags, kw));
            }
            var (start, count) = ParsePaging(rq);
            var pageSize = count > 0 ? count : 20;
            var all = await q.OrderByDescending(x => x.Id).ToListAsync();
            return OkIgoss(Paginate(all, start / pageSize, pageSize), tid);
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(iGoss_ConvQuickSearch), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_CustomerQuickSearch(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        try
        {
            var q = Db.IgossCustomers.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(rq.Keyword))
            {
                var kw = $"%{rq.Keyword.Trim()}%";
                q = q.Where(x => EF.Functions.Like(x.Code, kw) || EF.Functions.Like(x.Name, kw) || EF.Functions.Like(x.PhoneNo, kw) || EF.Functions.Like(x.Email, kw));
            }
            var (start, count) = ParsePaging(rq);
            var pageSize = count > 0 ? count : 20;
            var all = await q.OrderByDescending(x => x.Id).ToListAsync();
            return OkIgoss(Paginate(all, start / pageSize, pageSize), tid);
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(iGoss_CustomerQuickSearch), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_ConvSave(MgRQ_Conversation? objRQ_Conversation, string? strConversation)
    {
        var (ok, _, _, orgId, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        if (!string.IsNullOrWhiteSpace(strConversation)) rq.Conversation = TryDeserialize<IgossConversation>(strConversation);
        var tid = GetNextTId();
        try
        {
            var src = rq.Conversation ?? new IgossConversation { Title = rq.Detail ?? "Hội thoại mới" };
            var now = NowUtcStr();
            var existing = src.ConvId > 0 ? await Db.IgossConversations.FirstOrDefaultAsync(x => x.ConvId == src.ConvId) : null;
            if (existing != null)
            {
                if (!string.IsNullOrWhiteSpace(src.Title)) existing.Title = src.Title;
                if (src.StatusId > 0) existing.StatusId = src.StatusId;
                if (src.TypeId > 0) existing.TypeId = src.TypeId;
                if (src.PriorityId > 0) existing.PriorityId = src.PriorityId;
                if (src.ChannelId > 0) existing.ChannelId = src.ChannelId;
                if (src.SourceId > 0) existing.SourceId = src.SourceId;
                if (src.CustomerId > 0) existing.CustomerId = src.CustomerId;
                if (src.ProductId > 0) existing.ProductId = src.ProductId;
                if (src.PicId > 0) existing.PicId = src.PicId;
                if (src.TeamId > 0) existing.TeamId = src.TeamId;
                if (!string.IsNullOrWhiteSpace(src.Tags)) existing.Tags = src.Tags;
                if (!string.IsNullOrWhiteSpace(src.Deadline)) existing.Deadline = src.Deadline;
                existing.UpdateDTime = now;
                await Db.SaveChangesAsync();
                return OkIgoss(existing, tid);
            }

            var nextId = (await Db.IgossConversations.MaxAsync(x => (long?)x.ConvId) ?? 1000) + 1;
            src.Id = 0;
            src.ConvId = src.ConvId > 0 ? src.ConvId : nextId;
            src.IgossOrgId = src.IgossOrgId > 0 ? src.IgossOrgId : 1001;
            src.OrgID = orgId;
            if (src.StatusId <= 0) src.StatusId = 1;
            if (src.TypeId <= 0) src.TypeId = 1;
            if (src.PriorityId <= 0) src.PriorityId = 1;
            if (src.ChannelId <= 0) src.ChannelId = 1;
            src.CreateDTime = string.IsNullOrWhiteSpace(src.CreateDTime) ? now : src.CreateDTime;
            src.UpdateDTime = now;
            Db.IgossConversations.Add(src);
            await Db.SaveChangesAsync();
            return OkIgoss(src, tid);
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(iGoss_ConvSave), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_ConvChangeStatus(MgRQ_Conversation? objRQ_Conversation, string? strConversation)
    {
        var (ok, _, _, _, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        if (!string.IsNullOrWhiteSpace(strConversation)) rq.Conversation = TryDeserialize<IgossConversation>(strConversation);
        var tid = GetNextTId();
        try
        {
            var convId = rq.ConvId > 0 ? rq.ConvId : rq.Conversation?.ConvId ?? 0;
            var conv = await Db.IgossConversations.FirstOrDefaultAsync(x => x.ConvId == convId)
                ?? throw new MgBizException(MgErr.IGoss_Common, $"Không tìm thấy hội thoại ConvId={convId}.");
            if (rq.Conversation is { StatusId: > 0 }) conv.StatusId = rq.Conversation.StatusId;
            conv.UpdateDTime = NowUtcStr();
            await Db.SaveChangesAsync();
            return OkIgoss(conv, tid);
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(iGoss_ConvChangeStatus), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_ConvSearch(MgRQ_Conversation? objRQ_Conversation, string? strConvFilterModel)
    {
        var (ok, _, _, _, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        if (!string.IsNullOrWhiteSpace(strConvFilterModel)) rq.ConvFilterModel = TryDeserialize<MgConvFilterModel>(strConvFilterModel);
        var tid = GetNextTId();
        try
        {
            var f = rq.ConvFilterModel ?? new MgConvFilterModel();
            var all = await FilterConversations(f).OrderByDescending(x => x.Id).ToListAsync();
            return OkIgoss(Paginate(all, f.PageIndex, f.PageSize), tid);
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(iGoss_ConvSearch), tid)); }
    }

    private IQueryable<IgossConversation> FilterConversations(MgConvFilterModel f)
    {
        var q = Db.IgossConversations.AsNoTracking().AsQueryable();
        if (f.ConvIds is { Count: > 0 }) q = q.Where(x => f.ConvIds.Contains(x.ConvId));
        if (f.CustomerIds is { Count: > 0 }) q = q.Where(x => f.CustomerIds.Contains(x.CustomerId));
        if (f.ProductIds is { Count: > 0 }) q = q.Where(x => f.ProductIds.Contains(x.ProductId));
        if (f.TypeIds is { Count: > 0 }) q = q.Where(x => f.TypeIds.Contains(x.TypeId));
        if (f.SourceIds is { Count: > 0 }) q = q.Where(x => f.SourceIds.Contains(x.SourceId));
        if (f.ChannelIds is { Count: > 0 }) q = q.Where(x => f.ChannelIds.Contains(x.ChannelId));
        if (f.PriorityIds is { Count: > 0 }) q = q.Where(x => f.PriorityIds.Contains(x.PriorityId));
        if (f.StatusIds is { Count: > 0 }) q = q.Where(x => f.StatusIds.Contains(x.StatusId));
        if (f.PicIds is { Count: > 0 }) q = q.Where(x => f.PicIds.Contains(x.PicId));
        return q;
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_ConvMessageGetPinned(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        try
        {
            var q = Db.IgossConvMessages.AsNoTracking().Where(x => x.IsPin);
            if (rq.ConvId > 0) q = q.Where(x => x.ConvId == rq.ConvId);
            return OkIgoss(await q.OrderByDescending(x => x.MsgId).ToListAsync(), tid);
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(iGoss_ConvMessageGetPinned), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_ConvMessageGetByConversation(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        try
        {
            var q = Db.IgossConvMessages.AsNoTracking().Where(x => x.ConvId == rq.ConvId);
            if (rq.preMsgId > 0) q = q.Where(x => x.MsgId > rq.preMsgId);
            if (rq.toMsgId > 0) q = q.Where(x => x.MsgId <= rq.toMsgId);
            return OkIgoss(await q.OrderBy(x => x.MsgId).ToListAsync(), tid);
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(iGoss_ConvMessageGetByConversation), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_ConvReply(MgRQ_Conversation? objRQ_Conversation, string? strLst_Attachment)
    {
        var (ok, user, _, orgId, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        if (!string.IsNullOrWhiteSpace(strLst_Attachment)) rq.Lst_Attachment = TryDeserialize<List<MgIgossAttachment>>(strLst_Attachment);
        var tid = GetNextTId();
        try
        {
            var now = NowUtcStr();
            var nextMsgId = (await Db.IgossConvMessages.MaxAsync(x => (long?)x.MsgId) ?? 0) + 1;
            var msg = new IgossConvMessage
            {
                MsgId = nextMsgId,
                ConvId = rq.ConvId,
                MsgType = string.IsNullOrWhiteSpace(rq.ConvReplyTypes) ? "Msg" : rq.ConvReplyTypes.Trim(),
                IgossOrgId = 1001,
                Detail = rq.Detail ?? rq.TextMessage ?? "",
                Description = rq.Detail ?? "",
                MsgDTime = now,
                ObjectSenderId = user,
                Status = "Sent",
                AttachmentsJson = JsonSerializer.Serialize(rq.Lst_Attachment ?? new List<MgIgossAttachment>()),
                CreateDTime = now,
                UpdateDTime = now,
                OrgID = orgId
            };
            Db.IgossConvMessages.Add(msg);
            var conv = await Db.IgossConversations.FirstOrDefaultAsync(x => x.ConvId == rq.ConvId);
            if (conv != null)
            {
                conv.LastMessageId = nextMsgId;
                conv.LastMessageSumary = msg.Detail.Length > 120 ? msg.Detail[..120] : msg.Detail;
                conv.UpdateDTime = now;
            }
            await Db.SaveChangesAsync();
            return OkIgoss(msg, tid);
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(iGoss_ConvReply), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_UploadFile(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        var fileName = string.IsNullOrWhiteSpace(rq.FileName) ? $"upload_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}.bin" : rq.FileName.Trim();
        var size = rq.FileUpload?.Length ?? (!string.IsNullOrEmpty(rq.FileBase64) ? rq.FileBase64.Length * 3L / 4L : 0);
        return OkIgoss(new MgIgossAttachment { FileName = fileName, Name = fileName, FileSize = size, Url = $"/uploads/igoss/{fileName}" }, tid);
    }

    [HttpPost]
    public Task<IActionResult> iGoss_UploadFile_Large(MgRQ_Conversation? objRQ_Conversation)
        => iGoss_UploadFile(objRQ_Conversation);

    // ========================================================================
    // 18–33. Công việc (Work), Luồng việc (WorkFlow) & Trao đổi công việc (WorkMsg)
    // ========================================================================

    [HttpPost]
    public async Task<IActionResult> iGoss_WorkSearch(MgRQ_Conversation? objRQ_Conversation, string? strWorkFilterModel)
    {
        var (ok, _, _, _, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        if (!string.IsNullOrWhiteSpace(strWorkFilterModel)) rq.WorkFilterModel = TryDeserialize<MgWorkFilterModel>(strWorkFilterModel);
        var tid = GetNextTId();
        try
        {
            var f = rq.WorkFilterModel ?? new MgWorkFilterModel();
            var q = Db.IgossWorks.AsNoTracking().AsQueryable();
            if (f.Id > 0) q = q.Where(x => x.WorkId == f.Id);
            if (f.UserId > 0) q = q.Where(x => x.UserId == f.UserId);
            if (f.ConvIds is { Count: > 0 }) q = q.Where(x => f.ConvIds.Contains(x.ConvId));
            if (f.TypeIds is { Count: > 0 }) q = q.Where(x => f.TypeIds.Contains((int)x.TypeId));
            if (f.Statuses is { Count: > 0 })
            {
                var stNames = f.Statuses.Select(s => s switch
                {
                    0 => "Pending", 1 => "Open", 2 => "Processing", 3 => "Finished", 4 => "Cancelled", _ => s.ToString()
                }).Concat(f.Statuses.Select(s => s.ToString())).ToList();
                q = q.Where(x => stNames.Contains(x.Status));
            }
            if (f.Priorities is { Count: > 0 })
            {
                var prNames = f.Priorities.Select(p => p switch
                {
                    0 => "Low", 1 => "Normal", 2 => "High", 3 => "Urgent", _ => p.ToString()
                }).Concat(f.Priorities.Select(p => p.ToString())).ToList();
                q = q.Where(x => prNames.Contains(x.Priority));
            }
            if (!string.IsNullOrWhiteSpace(f.DeadlineFrom)) q = q.Where(x => string.Compare(x.Deadline, f.DeadlineFrom.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(f.DeadlineTo)) q = q.Where(x => string.Compare(x.Deadline, f.DeadlineTo.Trim()) <= 0);
            if (!string.IsNullOrWhiteSpace(f.CreateFrom)) q = q.Where(x => string.Compare(x.CreateDTime, f.CreateFrom.Trim()) >= 0);
            if (!string.IsNullOrWhiteSpace(f.CreateTo)) q = q.Where(x => string.Compare(x.CreateDTime, f.CreateTo.Trim()) <= 0);
            var kw = !string.IsNullOrWhiteSpace(f.Keyword) ? f.Keyword.Trim() : rq.Keyword?.Trim();
            if (!string.IsNullOrWhiteSpace(kw))
            {
                var p = $"%{kw}%";
                q = q.Where(x => EF.Functions.Like(x.Name, p) || EF.Functions.Like(x.Description, p));
            }
            var all = await q.OrderByDescending(x => x.WorkId).ToListAsync();
            return OkIgoss(Paginate(all, f.PageIndex, f.PageSize), tid);
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(iGoss_WorkSearch), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_WorkEdit(MgRQ_Conversation? objRQ_Conversation, string? strWork)
    {
        var (ok, _, _, _, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        if (!string.IsNullOrWhiteSpace(strWork)) rq.Work = TryDeserialize<IgossWork>(strWork);
        var tid = GetNextTId();
        try
        {
            var src = rq.Work ?? throw new MgBizException(MgErr.IGoss_Common, "Thiếu thông tin Work.");
            var w = await Db.IgossWorks.FirstOrDefaultAsync(x => x.WorkId == src.WorkId)
                ?? throw new MgBizException(MgErr.IGoss_Common, $"Không tìm thấy công việc WorkId={src.WorkId}.");
            if (!string.IsNullOrWhiteSpace(src.Name)) w.Name = src.Name;
            if (!string.IsNullOrWhiteSpace(src.Description)) w.Description = src.Description;
            if (!string.IsNullOrWhiteSpace(src.Remark)) w.Remark = src.Remark;
            if (!string.IsNullOrWhiteSpace(src.Status)) w.Status = src.Status;
            if (!string.IsNullOrWhiteSpace(src.Priority)) w.Priority = src.Priority;
            if (!string.IsNullOrWhiteSpace(src.Deadline)) w.Deadline = src.Deadline;
            if (src.UserId > 0) w.UserId = src.UserId;
            if (src.TeamId > 0) w.TeamId = src.TeamId;
            w.UpdateDTime = NowUtcStr();
            await Db.SaveChangesAsync();
            return OkIgoss(w, tid);
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(iGoss_WorkEdit), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_WorkAdd(MgRQ_Conversation? objRQ_Conversation, string? strWork)
    {
        var (ok, _, _, orgId, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        if (!string.IsNullOrWhiteSpace(strWork)) rq.Work = TryDeserialize<IgossWork>(strWork);
        var tid = GetNextTId();
        try
        {
            var src = rq.Work ?? new IgossWork { Name = rq.Detail ?? "Công việc mới", ConvId = rq.ConvId };
            var now = NowUtcStr();
            var nextId = (await Db.IgossWorks.MaxAsync(x => (long?)x.WorkId) ?? 5000) + 1;
            src.Id = 0;
            src.WorkId = src.WorkId > 0 ? src.WorkId : nextId;
            src.IgossOrgId = src.IgossOrgId > 0 ? src.IgossOrgId : 1001;
            src.OrgID = orgId;
            if (src.ConvId <= 0 && rq.ConvId > 0) src.ConvId = rq.ConvId;
            if (string.IsNullOrWhiteSpace(src.Status)) src.Status = "Open";
            if (string.IsNullOrWhiteSpace(src.Priority)) src.Priority = "Normal";
            src.CreateDTime = string.IsNullOrWhiteSpace(src.CreateDTime) ? now : src.CreateDTime;
            src.UpdateDTime = now;
            Db.IgossWorks.Add(src);
            await Db.SaveChangesAsync();
            return OkIgoss(src, tid);
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(iGoss_WorkAdd), tid)); }
    }

    [HttpPost]
    public Task<IActionResult> iGoss_WorkProcess(MgRQ_Conversation? objRQ_Conversation)
        => ChangeWorkStatusAsync(objRQ_Conversation, null, nameof(iGoss_WorkProcess));

    [HttpPost]
    public Task<IActionResult> iGoss_WorkCancel(MgRQ_Conversation? objRQ_Conversation)
        => ChangeWorkStatusAsync(objRQ_Conversation, "Cancelled", nameof(iGoss_WorkCancel));

    private async Task<IActionResult> ChangeWorkStatusAsync(MgRQ_Conversation? bound, string? fixedStatus, string actionName)
    {
        var (ok, _, _, _, rq, deny) = await PrepareAsync(bound);
        if (!ok) return deny!;
        var tid = GetNextTId();
        try
        {
            var id = rq.Id > 0 ? rq.Id : (rq.WorkId > 0 ? rq.WorkId : rq.Work?.WorkId ?? 0);
            var w = await Db.IgossWorks.FirstOrDefaultAsync(x => x.WorkId == id)
                ?? throw new MgBizException(MgErr.IGoss_Common, $"Không tìm thấy công việc Id={id}.");
            w.Status = fixedStatus ?? (string.IsNullOrWhiteSpace(rq.WorkStatuses) ? "Processing" : rq.WorkStatuses.Trim());
            var now = NowUtcStr();
            if (w.Status == "Processing" && string.IsNullOrWhiteSpace(w.StartActual)) w.StartActual = now;
            if (w.Status == "Finished" && string.IsNullOrWhiteSpace(w.EndActual)) w.EndActual = now;
            w.UpdateDTime = now;
            await Db.SaveChangesAsync();
            return OkIgoss(w, tid);
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, actionName, tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_WorkDelete(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        try
        {
            var id = rq.Id > 0 ? rq.Id : (rq.WorkId > 0 ? rq.WorkId : rq.Work?.WorkId ?? 0);
            var w = await Db.IgossWorks.FirstOrDefaultAsync(x => x.WorkId == id);
            if (w == null) return OkIgoss(0, tid);
            Db.IgossWorkMsgs.RemoveRange(Db.IgossWorkMsgs.Where(m => m.WorkId == id));
            Db.IgossWorks.Remove(w);
            await Db.SaveChangesAsync();
            return OkIgoss(1, tid);
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(iGoss_WorkDelete), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_WorkTypeGetAll(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, _, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        return OkIgoss(await Db.IgossWorkTypes.AsNoTracking().OrderBy(x => x.WorkTypeId).ToListAsync(), tid);
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_WorkUnitGetAll(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, _, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        return OkIgoss(await Db.IgossWorkUnits.AsNoTracking().OrderBy(x => x.WorkUnitId).ToListAsync(), tid);
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_WorkFlowGetAll(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, _, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        return OkIgoss(await Db.IgossWorkFlows.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.WorkflowId).ToListAsync(), tid);
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_WorkGenListByWorkflow(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, orgId, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        try
        {
            var wf = await Db.IgossWorkFlows.AsNoTracking().FirstOrDefaultAsync(x => x.WorkflowId == rq.WorkflowId);
            var units = await Db.IgossWorkUnits.AsNoTracking().OrderBy(x => x.WorkUnitId).ToListAsync();
            var now = NowUtcStr();
            var generated = units.Select((u, idx) => new IgossWork
            {
                WorkId = 0,
                IgossOrgId = 1001,
                ConvId = rq.ConvId,
                TypeId = u.TypeId,
                GroupId = u.GroupId,
                WUId = u.WorkUnitId,
                Idx = idx + 1,
                Name = wf != null ? $"{wf.Name} - {u.Name}" : u.Name,
                StdTime = u.StdTime,
                Status = "Pending",
                Priority = "Normal",
                CreateDTime = now,
                UpdateDTime = now,
                OrgID = orgId
            }).ToList();
            return OkIgoss(generated, tid);
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(iGoss_WorkGenListByWorkflow), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_WorkConvSaveListByConv(MgRQ_Conversation? objRQ_Conversation, string? strLst_Work)
    {
        var (ok, _, _, orgId, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        if (!string.IsNullOrWhiteSpace(strLst_Work)) rq.Lst_Work = TryDeserialize<List<IgossWork>>(strLst_Work);
        var tid = GetNextTId();
        try
        {
            var list = rq.Lst_Work ?? new();
            var now = NowUtcStr();
            var maxId = await Db.IgossWorks.MaxAsync(x => (long?)x.WorkId) ?? 5000;
            foreach (var w in list)
            {
                var ex = w.WorkId > 0 ? await Db.IgossWorks.FirstOrDefaultAsync(x => x.WorkId == w.WorkId) : null;
                if (ex != null)
                {
                    if (!string.IsNullOrWhiteSpace(w.Name)) ex.Name = w.Name;
                    if (!string.IsNullOrWhiteSpace(w.Status)) ex.Status = w.Status;
                    ex.UpdateDTime = now;
                }
                else
                {
                    w.Id = 0;
                    w.WorkId = w.WorkId > 0 ? w.WorkId : ++maxId;
                    if (w.ConvId <= 0) w.ConvId = rq.ConvId;
                    w.IgossOrgId = 1001;
                    w.OrgID = orgId;
                    w.CreateDTime = now;
                    w.UpdateDTime = now;
                    Db.IgossWorks.Add(w);
                }
            }
            await Db.SaveChangesAsync();
            var res = await Db.IgossWorks.AsNoTracking().Where(x => x.ConvId == rq.ConvId).OrderBy(x => x.Idx).ToListAsync();
            return OkIgoss(res, tid);
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(iGoss_WorkConvSaveListByConv), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_TeamGetAll(MgRQ_Conversation? objRQ_Conversation, string? strLst_Work)
    {
        var (ok, _, _, _, _, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        return OkIgoss(await Db.IgossTeams.AsNoTracking().OrderBy(x => x.TeamId).ToListAsync(), tid);
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_WorkMsgGetAll(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        var q = Db.IgossWorkMsgs.AsNoTracking().AsQueryable();
        if (rq.WorkId > 0) q = q.Where(x => x.WorkId == rq.WorkId);
        return OkIgoss(await q.OrderBy(x => x.Idx).ToListAsync(), tid);
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_WorkMsgCreateThread(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, user, _, orgId, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        var now = NowUtcStr();
        var nextSession = (await Db.IgossWorkMsgs.MaxAsync(x => (long?)x.SessionId) ?? 100) + 1;
        var msg = new IgossWorkMsg
        {
            SessionId = nextSession, WorkId = rq.WorkId, Idx = 1,
            Detail = string.IsNullOrWhiteSpace(rq.TextMessage) ? "Khởi tạo luồng trao đổi công việc" : rq.TextMessage,
            Activ = "CreateThread", Status = "Normal", UserFullName = user, UserEmail = user,
            Date = now[..10], Time = now[11..], CreateDTime = now, OrgID = orgId
        };
        Db.IgossWorkMsgs.Add(msg);
        await Db.SaveChangesAsync();
        return OkIgoss(msg, tid);
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_WorkMsgSendText(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, user, _, orgId, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        var now = NowUtcStr();
        var maxIdx = await Db.IgossWorkMsgs.Where(x => x.WorkId == rq.WorkId).MaxAsync(x => (int?)x.Idx) ?? 0;
        var work = await Db.IgossWorks.AsNoTracking().FirstOrDefaultAsync(x => x.WorkId == rq.WorkId);
        var sessionId = work is { MessengerId: > 0 } ? work.MessengerId : (rq.WorkId > 0 ? rq.WorkId : 1);
        var msg = new IgossWorkMsg
        {
            SessionId = sessionId, WorkId = rq.WorkId, Idx = maxIdx + 1,
            Detail = rq.TextMessage ?? rq.Detail ?? "", QuoteIdx = rq.QuoteIdx,
            Activ = "Normal", Status = "Normal", UserFullName = user, UserEmail = user,
            Date = now[..10], Time = now[11..], CreateDTime = now, OrgID = orgId
        };
        Db.IgossWorkMsgs.Add(msg);
        await Db.SaveChangesAsync();
        return OkIgoss(msg, tid);
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_WorkMsgSendFile(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, user, _, orgId, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        var now = NowUtcStr();
        var maxIdx = await Db.IgossWorkMsgs.Where(x => x.WorkId == rq.WorkId).MaxAsync(x => (int?)x.Idx) ?? 0;
        var work = await Db.IgossWorks.AsNoTracking().FirstOrDefaultAsync(x => x.WorkId == rq.WorkId);
        var sessionId = work is { MessengerId: > 0 } ? work.MessengerId : (rq.WorkId > 0 ? rq.WorkId : 1);
        var fileName = string.IsNullOrWhiteSpace(rq.FileName) ? "attachment.bin" : rq.FileName.Trim();
        var msg = new IgossWorkMsg
        {
            SessionId = sessionId, WorkId = rq.WorkId, Idx = maxIdx + 1,
            Detail = rq.TextMessage ?? fileName,
            FileJson = JsonSerializer.Serialize(new { FileName = fileName, Url = $"/uploads/igoss/{fileName}" }),
            Activ = "SendFile", Status = "Normal", UserFullName = user, UserEmail = user,
            Date = now[..10], Time = now[11..], CreateDTime = now, OrgID = orgId
        };
        Db.IgossWorkMsgs.Add(msg);
        await Db.SaveChangesAsync();
        return OkIgoss(msg, tid);
    }

    // ========================================================================
    // 34–53. KB, Master Data (WorkflowType/ConvSource/Product), Company/Customer, Menu/Shortcut
    // ========================================================================

    [HttpPost]
    public async Task<IActionResult> iGoss_KBSearch(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        var q = Db.IgossKBs.AsNoTracking().AsQueryable();
        if (rq.CategoryId > 0) q = q.Where(x => x.CategoryId == rq.CategoryId);
        if (!string.IsNullOrWhiteSpace(rq.Keyword))
        {
            var kw = $"%{rq.Keyword.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.Title, kw) || EF.Functions.Like(x.Detail, kw) || EF.Functions.Like(x.Tag, kw));
        }
        var (start, count) = ParsePaging(rq);
        var pageSize = count > 0 ? count : 20;
        var all = await q.OrderByDescending(x => x.KBId).ToListAsync();
        return OkIgoss(Paginate(all, start / pageSize, pageSize), tid);
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_KBCategoryGetAll(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, _, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        return OkIgoss(await Db.IgossKBCategories.AsNoTracking().Where(x => x.Enabled).OrderBy(x => x.CategoryId).ToListAsync(), tid);
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_KBSave(MgRQ_Conversation? objRQ_Conversation, string? strKB)
    {
        var (ok, _, _, orgId, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        if (!string.IsNullOrWhiteSpace(strKB)) rq.KB = TryDeserialize<IgossKB>(strKB);
        var tid = GetNextTId();
        var src = rq.KB ?? new IgossKB { Title = rq.Keyword ?? "Bài viết KB" };
        var now = NowUtcStr();
        var existing = src.KBId > 0 ? await Db.IgossKBs.FirstOrDefaultAsync(x => x.KBId == src.KBId) : null;
        if (existing != null)
        {
            if (!string.IsNullOrWhiteSpace(src.Title)) existing.Title = src.Title;
            if (!string.IsNullOrWhiteSpace(src.Detail)) existing.Detail = src.Detail;
            if (!string.IsNullOrWhiteSpace(src.Tag)) existing.Tag = src.Tag;
            if (src.CategoryId > 0) existing.CategoryId = src.CategoryId;
            existing.UpdateDTime = now;
            await Db.SaveChangesAsync();
            return OkIgoss(existing, tid);
        }
        src.Id = 0;
        src.KBId = src.KBId > 0 ? src.KBId : (await Db.IgossKBs.MaxAsync(x => (long?)x.KBId) ?? 0) + 1;
        src.OrgID = orgId;
        src.CreateDTime = now;
        src.UpdateDTime = now;
        Db.IgossKBs.Add(src);
        await Db.SaveChangesAsync();
        return OkIgoss(src, tid);
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_WorkflowTypeGetAll(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, _, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        return OkIgoss(await Db.IgossWorkflowTypes.AsNoTracking().OrderBy(x => x.WorkflowTypeId).ToListAsync(), tid);
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_ConvSourceGetAll(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, _, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        return OkIgoss(await Db.IgossConvSources.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.SourceId).ToListAsync(), tid);
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_ProductQuickSearch(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        var q = Db.IgossProducts.AsNoTracking().Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(rq.Keyword))
        {
            var kw = $"%{rq.Keyword.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.Code, kw) || EF.Functions.Like(x.Name, kw));
        }
        var (start, count) = ParsePaging(rq);
        var pageSize = count > 0 ? count : 20;
        var all = await q.OrderBy(x => x.Code).ToListAsync();
        return OkIgoss(Paginate(all, start / pageSize, pageSize), tid);
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_CompanySave(MgRQ_Conversation? objRQ_Conversation, string? strCompany)
    {
        var (ok, _, _, orgId, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        if (!string.IsNullOrWhiteSpace(strCompany)) rq.Company = TryDeserialize<IgossCompany>(strCompany);
        var tid = GetNextTId();
        var src = rq.Company ?? new IgossCompany();
        var existing = src.CompanyId > 0 ? await Db.IgossCompanies.FirstOrDefaultAsync(x => x.CompanyId == src.CompanyId) : null;
        if (existing != null)
        {
            if (!string.IsNullOrWhiteSpace(src.Name)) existing.Name = src.Name;
            if (!string.IsNullOrWhiteSpace(src.TaxCode)) existing.TaxCode = src.TaxCode;
            await Db.SaveChangesAsync();
            return OkIgoss(existing, tid);
        }
        src.Id = 0;
        src.CompanyId = src.CompanyId > 0 ? src.CompanyId : (await Db.IgossCompanies.MaxAsync(x => (long?)x.CompanyId) ?? 0) + 1;
        src.IgossOrgId = src.IgossOrgId > 0 ? src.IgossOrgId : 1001;
        src.OrgID = orgId;
        Db.IgossCompanies.Add(src);
        await Db.SaveChangesAsync();
        return OkIgoss(src, tid);
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_CustomerSave(MgRQ_Conversation? objRQ_Conversation, string? strCustomer)
    {
        var (ok, _, _, orgId, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        if (!string.IsNullOrWhiteSpace(strCustomer)) rq.Customer = TryDeserialize<IgossCustomer>(strCustomer);
        var tid = GetNextTId();
        var src = rq.Customer ?? new IgossCustomer();
        var now = NowUtcStr();
        var existing = src.CustomerId > 0 ? await Db.IgossCustomers.FirstOrDefaultAsync(x => x.CustomerId == src.CustomerId) : null;
        if (existing != null)
        {
            if (!string.IsNullOrWhiteSpace(src.Code)) existing.Code = src.Code;
            if (!string.IsNullOrWhiteSpace(src.Name)) existing.Name = src.Name;
            if (!string.IsNullOrWhiteSpace(src.PhoneNo)) existing.PhoneNo = src.PhoneNo;
            if (!string.IsNullOrWhiteSpace(src.Address)) existing.Address = src.Address;
            if (!string.IsNullOrWhiteSpace(src.Email)) existing.Email = src.Email;
            if (src.CompanyId > 0) existing.CompanyId = src.CompanyId;
            existing.UpdateDTime = now;
            await Db.SaveChangesAsync();
            return OkIgoss(existing, tid);
        }
        src.Id = 0;
        src.CustomerId = src.CustomerId > 0 ? src.CustomerId : (await Db.IgossCustomers.MaxAsync(x => (long?)x.CustomerId) ?? 0) + 1;
        src.IgossOrgId = src.IgossOrgId > 0 ? src.IgossOrgId : 1001;
        src.OrgID = orgId;
        src.CreateDTime = now;
        src.UpdateDTime = now;
        Db.IgossCustomers.Add(src);
        await Db.SaveChangesAsync();
        return OkIgoss(src, tid);
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_CompanyQuickSearch(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        var q = Db.IgossCompanies.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(rq.Keyword))
        {
            var kw = $"%{rq.Keyword.Trim()}%";
            q = q.Where(x => EF.Functions.Like(x.Name, kw) || EF.Functions.Like(x.TaxCode, kw));
        }
        var (start, count) = ParsePaging(rq);
        var pageSize = count > 0 ? count : 20;
        var all = await q.OrderBy(x => x.CompanyId).ToListAsync();
        return OkIgoss(Paginate(all, start / pageSize, pageSize), tid);
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_CustomerGet(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        try
        {
            var cid = rq.Customer?.CustomerId ?? rq.Id;
            var cust = await Db.IgossCustomers.AsNoTracking().FirstOrDefaultAsync(x => x.CustomerId == cid)
                ?? throw new MgBizException(MgErr.IGoss_CustomerGet, $"Không tìm thấy khách hàng CustomerId={cid}.");
            return OkIgoss(cust, tid);
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(iGoss_CustomerGet), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_CompanyGet(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        try
        {
            var id = rq.Company?.CompanyId ?? rq.Id;
            var cmp = await Db.IgossCompanies.AsNoTracking().FirstOrDefaultAsync(x => x.CompanyId == id)
                ?? throw new MgBizException(MgErr.IGoss_CompanyGet, $"Không tìm thấy công ty CompanyId={id}.");
            return OkIgoss(cmp, tid);
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(iGoss_CompanyGet), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_AssistantMenuIconGet(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, user, _, _, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        var uid = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
        var cfg = await Db.IgossAssistantConfigs.AsNoTracking().FirstOrDefaultAsync(x => x.UserCode == uid)
            ?? await Db.IgossAssistantConfigs.AsNoTracking().FirstOrDefaultAsync();
        return OkIgoss(cfg?.IconUrl ?? "/assets/igoss-assistant.png", tid);
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_AssistantMenuIconSave(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, user, _, orgId, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        try
        {
            var uid = string.IsNullOrWhiteSpace(rq.WAUserCode) ? user : rq.WAUserCode.Trim();
            if (string.IsNullOrWhiteSpace(rq.url))
                throw new MgBizException(MgErr.IGoss_AssistantMenuIconSave, "Thiếu đường dẫn url biểu tượng.");
            var cfg = await Db.IgossAssistantConfigs.FirstOrDefaultAsync(x => x.UserCode == uid);
            var now = NowUtcStr();
            if (cfg == null)
            {
                cfg = new IgossAssistantConfig { OrgID = orgId, UserCode = uid, IconUrl = rq.url.Trim(), UpdateDTime = now };
                Db.IgossAssistantConfigs.Add(cfg);
            }
            else
            {
                cfg.IconUrl = rq.url.Trim();
                cfg.UpdateDTime = now;
            }
            await Db.SaveChangesAsync();
            return OkIgoss(cfg.IconUrl, tid);
        }
        catch (Exception ex) { return PascalJson(BuildErrorEntry(ex, CtrlName, nameof(iGoss_AssistantMenuIconSave), tid)); }
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_MenuItemDelete(MgRQ_Conversation? objRQ_Conversation, string? lst_MenuItem)
    {
        var (ok, _, _, _, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        if (!string.IsNullOrWhiteSpace(lst_MenuItem)) rq.Lst_MenuItem = TryDeserialize<List<IgossMenuItem>>(lst_MenuItem);
        var tid = GetNextTId();
        var codes = (rq.Lst_MenuItem ?? new()).Select(m => m.Code).Where(c => !string.IsNullOrWhiteSpace(c)).ToList();
        var rows = await Db.IgossMenuItems.Where(m => codes.Contains(m.Code)).ToListAsync();
        Db.IgossMenuItems.RemoveRange(rows);
        await Db.SaveChangesAsync();
        return OkIgoss(rows.Count, tid);
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_MenuItemGet(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, _, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        return OkIgoss(await Db.IgossMenuItems.AsNoTracking().OrderBy(x => x.Idx).ToListAsync(), tid);
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_MenuItemSave(MgRQ_Conversation? objRQ_Conversation, string? lst_MenuItem)
    {
        var (ok, _, _, orgId, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var raw = lst_MenuItem ?? rq.strMenu;
        if (!string.IsNullOrWhiteSpace(raw)) rq.Lst_MenuItem = TryDeserialize<List<IgossMenuItem>>(raw);
        var tid = GetNextTId();
        var items = rq.Lst_MenuItem ?? new();
        foreach (var it in items)
        {
            var ex = !string.IsNullOrWhiteSpace(it.Code) ? await Db.IgossMenuItems.FirstOrDefaultAsync(x => x.Code == it.Code) : null;
            if (ex != null)
            {
                if (!string.IsNullOrWhiteSpace(it.Title)) ex.Title = it.Title;
                if (!string.IsNullOrWhiteSpace(it.Url)) ex.Url = it.Url;
                if (!string.IsNullOrWhiteSpace(it.ImageUrl)) ex.ImageUrl = it.ImageUrl;
                if (it.Idx > 0) ex.Idx = it.Idx;
                if (!string.IsNullOrWhiteSpace(it.Menu)) ex.Menu = it.Menu;
            }
            else
            {
                it.Id = 0; it.OrgID = orgId;
                if (string.IsNullOrWhiteSpace(it.Code)) it.Code = $"MNU_{Guid.NewGuid():N}"[..10];
                Db.IgossMenuItems.Add(it);
            }
        }
        await Db.SaveChangesAsync();
        return OkIgoss(items.Count, tid);
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_ShortcutAdd(MgRQ_Conversation? objRQ_Conversation, string? strUserShortcut)
    {
        var (ok, _, _, orgId, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        if (!string.IsNullOrWhiteSpace(strUserShortcut)) rq.UserShortcut = TryDeserialize<IgossUserShortcut>(strUserShortcut);
        var tid = GetNextTId();
        var src = rq.UserShortcut ?? new IgossUserShortcut { Title = "Lối tắt mới" };
        src.Id = 0;
        src.ShortcutId = src.ShortcutId > 0 ? src.ShortcutId : (await Db.IgossUserShortcuts.MaxAsync(x => (long?)x.ShortcutId) ?? 0) + 1;
        src.OrgID = orgId;
        Db.IgossUserShortcuts.Add(src);
        await Db.SaveChangesAsync();
        return OkIgoss(src, tid);
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_ShortcutDelete(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        var id = rq.UserShortcut?.ShortcutId ?? rq.Id;
        var row = await Db.IgossUserShortcuts.FirstOrDefaultAsync(x => x.ShortcutId == id);
        if (row == null) return OkIgoss(0, tid);
        Db.IgossUserShortcuts.Remove(row);
        await Db.SaveChangesAsync();
        return OkIgoss(1, tid);
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_ShortcutGet(MgRQ_Conversation? objRQ_Conversation)
    {
        var (ok, _, _, _, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        var id = rq.UserShortcut?.ShortcutId ?? rq.Id;
        return OkIgoss(await Db.IgossUserShortcuts.AsNoTracking().FirstOrDefaultAsync(x => x.ShortcutId == id), tid);
    }

    [HttpPost]
    public async Task<IActionResult> iGoss_ShortcutGetAll(MgRQ_Conversation? objRQ_Conversation, string? strShortcutTypes)
    {
        var (ok, _, _, _, rq, deny) = await PrepareAsync(objRQ_Conversation);
        if (!ok) return deny!;
        var tid = GetNextTId();
        var typeFilter = (strShortcutTypes ?? rq.ShortcutTypes ?? "").Trim();
        var q = Db.IgossUserShortcuts.AsNoTracking().AsQueryable();
        if (!string.IsNullOrEmpty(typeFilter) && !string.Equals(typeFilter, "All", StringComparison.OrdinalIgnoreCase) && !string.Equals(typeFilter, "None", StringComparison.OrdinalIgnoreCase))
            q = q.Where(x => x.Type == typeFilter);
        return OkIgoss(await q.OrderBy(x => x.ShortcutId).ToListAsync(), tid);
    }
}
