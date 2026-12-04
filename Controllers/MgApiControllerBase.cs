using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>Lỗi nghiệp vụ có mã lỗi canonical MobileGate.</summary>
public class MgBizException : Exception
{
    public string ErrorCode { get; }
    public List<MgFieldError> Params { get; }

    public MgBizException(string errorCode, string message, params (string Key, string Val)[] details)
        : base(message)
    {
        ErrorCode = errorCode;
        Params = details.Select(d => new MgFieldError { FieldName = d.Key, ErrorMessage = d.Val }).ToList();
    }
}

/// <summary>
/// Port 1:1 ApiControllerBase.cs (D:\idocNet\2019.9.MobileGate\Dev\V10\idN.MobileGate.Biz.Web\Controllers\ApiControllerBase.cs).
/// Đường ống chung: Tid, Header Authorization/networkId/orgId/AppVer, CheckAuthorize, CheckGatewayAuthentication,
/// phong bì JsonResultEntry PascalCase, sinh Sequence tự động.
/// </summary>
public abstract class MgApiControllerBase(AppDbContext db, IConfiguration cfg) : Controller
{
    protected readonly AppDbContext Db = db;
    protected readonly IConfiguration Cfg = cfg;
    private int _tidSeq;

    protected static readonly JsonSerializerOptions PascalJsonOptions = new()
    {
        PropertyNamingPolicy = null,
        PropertyNameCaseInsensitive = true
    };

    protected string NowUtcStr() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

    /// <summary>Port 1:1 ApiControllerBase.GetNextTId() (dòng 326-331).</summary>
    protected string GetNextTId()
    {
        var dt = DateTime.Now.ToString("yyyyMMdd.HHmmss.ffffff");
        return $"{dt}.{_tidSeq++}";
    }

    protected (string? Token, string NetworkId, string OrgId, string AppVer) ExtractHeaders()
    {
        string? token = null;
        var auth = Request.Headers["Authorization"].FirstOrDefault();
        if (!string.IsNullOrEmpty(auth) && auth.StartsWith("Bearer ", StringComparison.Ordinal))
            token = auth.Substring(7).Trim();

        var netId = Request.Headers["networkId"].FirstOrDefault() ?? "DEMO";
        var orgId = Request.Headers["orgId"].FirstOrDefault() ?? "1001";
        var appVer = Request.Headers["AppVer"].FirstOrDefault() ?? "";
        return (token, netId, orgId, appVer);
    }

    /// <summary>
    /// Port 1:1 ApiControllerBase.CheckAuthorize (dòng 179-210).
    /// Hỗ trợ 3 nguồn token hợp lệ:
    /// 1) MbGAccessToken shortcut (phân biệt hoa/thường theo nguồn)
    /// 2) ApiClient.ApiKey đang hoạt động trong DB (vd gk_demo_mobile)
    /// 3) JWT Bearer token từ MiniSSO (3 phần hợp lệ, có claim sub)
    /// </summary>
    protected async Task<(bool Ok, string UserCode)> CheckAuthorizeAsync(string? token, string? orgId)
    {
        if (string.IsNullOrWhiteSpace(token)) return (false, "");

        // 1. Đường tắt MbGAccessToken (so sánh phân biệt hoa/thường theo ApiControllerBase.cs:189)
        var shortcut = Cfg["MbGAccessToken"];
        if (!string.IsNullOrEmpty(shortcut) && string.Equals(token, shortcut, StringComparison.Ordinal))
        {
            var bgUser = Cfg["WAUserCodeBG"] ?? "WAUSERBG";
            return (true, bgUser);
        }

        // 2. Tra ApiClient trong DB
        var client = await Db.Clients.IgnoreQueryFilters()
            .FirstOrDefaultAsync(c => c.ApiKey == token && c.IsActive);
        if (client != null)
            return (true, client.Name);

        // 3. JWT Bearer từ MiniSSO (hỗ trợ test với http://127.0.0.1:8140/token)
        var parts = token.Split('.');
        if (parts.Length == 3 && !string.IsNullOrWhiteSpace(parts[1]))
        {
            try
            {
                var payload = parts[1].Replace('-', '+').Replace('_', '/');
                switch (payload.Length % 4)
                {
                    case 2: payload += "=="; break;
                    case 3: payload += "="; break;
                }
                var bytes = Convert.FromBase64String(payload);
                using var doc = JsonDocument.Parse(bytes);
                if (doc.RootElement.TryGetProperty("sub", out var subEl) && !string.IsNullOrWhiteSpace(subEl.GetString()))
                {
                    var name = doc.RootElement.TryGetProperty("name", out var nEl) ? nEl.GetString() : subEl.GetString();
                    return (true, name ?? subEl.GetString() ?? "sso-user");
                }
            }
            catch { }
        }

        return (false, "");
    }

    /// <summary>
    /// Port 1:1 Utils.CheckGatewayAuthentication (Utils.cs:3040-3057).
    /// Bất đối xứng: GwUserCode KHÔNG phân biệt hoa/thường, GwPassword CÓ phân biệt hoa/thường.
    /// </summary>
    protected void CheckGatewayAuthentication(string? reqUser, string? reqPass)
    {
        var cfgUser = Cfg["Biz_GwUserCode"] ?? Cfg["GwUserCode"] ?? "";
        var cfgPass = Cfg["Biz_GwPassword"] ?? Cfg["GwPassword"] ?? "";
        if (string.IsNullOrEmpty(cfgUser) && string.IsNullOrEmpty(cfgPass)) return;

        var u = reqUser ?? "";
        var p = reqPass ?? "";
        var userOk = string.Equals(u, cfgUser, StringComparison.OrdinalIgnoreCase);
        var passOk = string.Equals(p, cfgPass, StringComparison.Ordinal);
        if (!userOk || !passOk)
        {
            throw new MgBizException(
                MgErr.CmSys_GatewayAuthenticateFailed,
                "Lỗi Hệ thống, khi truy nhập trái phép vào Cổng giao dịch.",
                ("GwUserCode", u));
        }
    }

    /// <summary>Object 3 field chuẩn MobileGate khi Authorize fail (CommonController.cs:85-91).</summary>
    protected IActionResult AuthorizeFailedJson()
        => new JsonResult(new { Success = false, Message = "Authorize is false", Detail = "Authorize is false" }, PascalJsonOptions);

    protected IActionResult PascalJson(object payload)
        => new JsonResult(payload, PascalJsonOptions);

    protected MgJsonResultEntry BuildOkEntry(object data)
        => new() { Success = true, Data = data };

    protected MgJsonResultEntry BuildErrorEntry(Exception ex, string controllerName, string actionName, string tid)
    {
        var entry = new MgJsonResultEntry().SetFailed();
        var errCode = ex is MgBizException mb ? mb.ErrorCode : $"{controllerName}.{actionName}";
        var fieldErrors = new List<MgFieldError>
        {
            new() { FieldName = "strControllerName", ErrorMessage = controllerName },
            new() { FieldName = "strFunctionName", ErrorMessage = actionName },
            new() { FieldName = "Tid", ErrorMessage = tid },
            new() { FieldName = "Exc", ErrorMessage = ex.Message }
        };
        if (ex is MgBizException mb2)
            fieldErrors.AddRange(mb2.Params);

        entry.ErrorData = new MgErrorData
        {
            ErrorCode = errCode,
            Message = ex.Message,
            FieldError = fieldErrors,
            Trace = ex.GetType().Name + ": " + ex.Message
        };
        entry.FieldErrors = fieldErrors.ToArray();
        entry.Detail = ex.Message;
        return entry;
    }

    protected Mg_c_K_DT_Sys BuildSysInfo(string tid, string? remark = null)
    {
        return new Mg_c_K_DT_Sys
        {
            Lst_c_K_DT_SysInfo = new List<Mg_c_K_DT_SysInfo>
            {
                new() { Tid = tid, ErrorCode = "0", FlagWarning = "0", Remark = remark ?? "" }
            }
        };
    }

    protected static T? TryDeserialize<T>(string? json) where T : class
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<T>(json, PascalJsonOptions); }
        catch { return null; }
    }

    /// <summary>Hỗ trợ cả form-urlencoded lẫn JSON body (nếu client gửi Content-Type: application/json).</summary>
    protected async Task<T> ReadRequestOrBoundAsync<T>(T? bound) where T : class, new()
    {
        if (Request.ContentType != null && Request.ContentType.Contains("application/json", StringComparison.OrdinalIgnoreCase))
        {
            Request.EnableBuffering();
            Request.Body.Position = 0;
            using var reader = new StreamReader(Request.Body, Encoding.UTF8, leaveOpen: true);
            var raw = await reader.ReadToEndAsync();
            Request.Body.Position = 0;
            if (!string.IsNullOrWhiteSpace(raw))
            {
                var parsed = TryDeserialize<T>(raw);
                if (parsed != null) return parsed;
            }
        }
        return bound ?? new T();
    }

    /// <summary>Sinh mã Sequence tăng dần lưu DB (IFInvInNo, IFInvOutNo, IFMONo, ...).</summary>
    protected async Task<string> NextSeqAsync(string seqType, string defaultPrefix, string? paramPrefix = null, string? paramPostfix = null)
    {
        var key = string.IsNullOrWhiteSpace(seqType) ? "COMMON" : seqType.Trim().ToUpperInvariant();
        var counter = await Db.SeqCounters.FirstOrDefaultAsync(x => x.SequenceType == key);
        if (counter == null)
        {
            counter = new SeqCounter { SequenceType = key, Prefix = defaultPrefix, CurrentVal = 1000, LogLUDTimeUTC = NowUtcStr() };
            Db.SeqCounters.Add(counter);
        }
        counter.CurrentVal++;
        counter.LogLUDTimeUTC = NowUtcStr();
        await Db.SaveChangesAsync();

        var prefix = !string.IsNullOrWhiteSpace(paramPrefix) ? paramPrefix : defaultPrefix;
        var postfix = paramPostfix ?? "";
        return $"{prefix}{DateTime.UtcNow:yyyyMMdd}{counter.CurrentVal:D4}{postfix}";
    }

    protected static (int Start, int Count) ParsePaging(MgWARQBase rq)
    {
        var startStr = !string.IsNullOrWhiteSpace(rq.Ft_RecordStart) ? rq.Ft_RecordStart : rq.pageIndex;
        var countStr = !string.IsNullOrWhiteSpace(rq.Ft_RecordCount) ? rq.Ft_RecordCount : rq.pageSize;
        int.TryParse(startStr, out var start);
        if (!int.TryParse(countStr, out var count) || count <= 0) count = 200;
        if (start < 0) start = 0;
        if (count > 1000) count = 1000;
        return (start, count);
    }

    /// <summary>Tách các trạng thái kiểu "PENDING,APPROVE" hoặc "'PENDING','APPROVE'".</summary>
    protected static List<string> SplitStatusList(string? statusCsv)
    {
        if (string.IsNullOrWhiteSpace(statusCsv)) return new();
        return statusCsv
            .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim().Trim('\'', '"').ToUpperInvariant())
            .Where(s => s.Length > 0)
            .ToList();
    }
}
