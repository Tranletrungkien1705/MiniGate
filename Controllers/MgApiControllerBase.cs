using System.Collections.Concurrent;
using System.Security.Cryptography;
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
/// Đường ống chung: Tid, Header Authorization/networkId/orgId/AppVer, CheckAuthorize, CheckGatewayAuthentication,
/// phong bì JsonResultEntry PascalCase, sinh Sequence tự động.
/// </summary>
[Route("[controller]/[action]")]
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
        if (Request == null) return (null, "DEMO", "1001", "");
        string? token = null;
        var auth = Request.Headers["Authorization"].FirstOrDefault();
        if (!string.IsNullOrEmpty(auth) && auth.StartsWith("Bearer ", StringComparison.Ordinal))
            token = auth.Substring(7).Trim();

        var netId = Request.Headers["networkId"].FirstOrDefault() ?? "DEMO";
        var orgId = Request.Headers["orgId"].FirstOrDefault() ?? "1001";
        var appVer = Request.Headers["AppVer"].FirstOrDefault() ?? "";
        return (token, netId, orgId, appVer);
    }

    private static readonly HttpClient JwksHttp = new() { Timeout = TimeSpan.FromSeconds(5) };
    private static readonly ConcurrentDictionary<string, (DateTime FetchedAt, List<(string Kid, RSAParameters Params)> Keys)> JwksCache = new();

    /// <summary>
    /// Port 1:1 ApiControllerBase.CheckAuthorize (dòng 179-210).
    /// Hỗ trợ 3 nguồn token hợp lệ:
    /// 1) MbGAccessToken shortcut (phân biệt hoa/thường theo nguồn)
    /// 2) ApiClient.ApiKey đang hoạt động trong DB (vd gk_demo_mobile)
    /// 3) JWT Bearer token từ MiniSSO: BẮT BUỘC verify chữ ký (RS256 JWKS / HS256 secret) &amp; exp/nbf.
    /// </summary>
    protected async Task<(bool Ok, string UserCode)> CheckAuthorizeAsync(string? token, string? orgId)
    {
        // Màn hình web không gửi token: dùng phiên đăng nhập SSO (không tính X-Api-Key của tổ chức).
        if (string.IsNullOrWhiteSpace(token))
        {
            var signedIn = HttpContext?.User?.Identities.FirstOrDefault(i => i.IsAuthenticated && i.AuthenticationType != "ApiKey");
            return signedIn == null ? (false, "") : (true, signedIn.Name ?? signedIn.FindFirst("sub")?.Value ?? "sso-user");
        }
        if (TenantContext.IsBlockedSampleKey(token)) return (false, "");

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

        // 3. JWT Bearer từ MiniSSO — verify chữ ký & exp/nbf nghiêm ngặt
        var parts = token.Split('.');
        if (parts.Length == 3 && !string.IsNullOrWhiteSpace(parts[0]) && !string.IsNullOrWhiteSpace(parts[1]) && !string.IsNullOrWhiteSpace(parts[2]))
        {
            try
            {
                var headerBytes = Base64UrlDecode(parts[0]);
                var payloadBytes = Base64UrlDecode(parts[1]);
                var sigBytes = Base64UrlDecode(parts[2]);

                using var hdrDoc = JsonDocument.Parse(headerBytes);
                var alg = hdrDoc.RootElement.TryGetProperty("alg", out var algEl) ? algEl.GetString() : null;
                var kid = hdrDoc.RootElement.TryGetProperty("kid", out var kidEl) ? kidEl.GetString() : null;
                if (string.IsNullOrWhiteSpace(alg) || string.Equals(alg, "none", StringComparison.OrdinalIgnoreCase))
                    return (false, "");

                var signingInput = Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}");
                var sigValid = false;

                if (string.Equals(alg, "HS256", StringComparison.OrdinalIgnoreCase))
                {
                    var hmacSecret = Cfg["Jwt:HmacSecret"] ?? Environment.GetEnvironmentVariable("SSO_HMAC_SECRET");
                    if (!string.IsNullOrWhiteSpace(hmacSecret))
                    {
                        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(hmacSecret));
                        var expected = hmac.ComputeHash(signingInput);
                        sigValid = expected.Length == sigBytes.Length && CryptographicOperations.FixedTimeEquals(expected, sigBytes);
                    }
                }
                else if (string.Equals(alg, "RS256", StringComparison.OrdinalIgnoreCase))
                {
                    var keys = await GetRsaKeysAsync();
                    foreach (var k in keys)
                    {
                        if (!string.IsNullOrEmpty(kid) && !string.IsNullOrEmpty(k.Kid) && !string.Equals(kid, k.Kid, StringComparison.Ordinal))
                            continue;
                        using var rsa = RSA.Create();
                        rsa.ImportParameters(k.Params);
                        if (rsa.VerifyData(signingInput, sigBytes, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
                        {
                            sigValid = true;
                            break;
                        }
                    }
                }

                if (!sigValid) return (false, "");

                using var doc = JsonDocument.Parse(payloadBytes);
                var root = doc.RootElement;
                var nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                if (!root.TryGetProperty("exp", out var expEl) || !expEl.TryGetInt64(out var exp) || exp <= nowUnix - 30)
                    return (false, "");
                if (root.TryGetProperty("nbf", out var nbfEl) && nbfEl.TryGetInt64(out var nbf) && nbf > nowUnix + 30)
                    return (false, "");

                if (root.TryGetProperty("sub", out var subEl) && !string.IsNullOrWhiteSpace(subEl.GetString()))
                {
                    var name = root.TryGetProperty("name", out var nEl) ? nEl.GetString() : subEl.GetString();
                    return (true, name ?? subEl.GetString() ?? "sso-user");
                }
            }
            catch { return (false, ""); }
        }

        return (false, "");
    }

    private static byte[] Base64UrlDecode(string input)
    {
        var s = input.Replace('-', '+').Replace('_', '/');
        switch (s.Length % 4)
        {
            case 2: s += "=="; break;
            case 3: s += "="; break;
        }
        return Convert.FromBase64String(s);
    }

    private async Task<List<(string Kid, RSAParameters Params)>> GetRsaKeysAsync()
    {
        var jwksJsonCfg = Cfg["Jwt:JwksJson"] ?? Environment.GetEnvironmentVariable("SSO_JWKS_JSON");
        if (!string.IsNullOrWhiteSpace(jwksJsonCfg))
            return ParseJwks(jwksJsonCfg);

        var authority = (Environment.GetEnvironmentVariable("SSO_AUTHORITY") ?? Cfg["SSO_AUTHORITY"] ?? "http://127.0.0.1:8140").TrimEnd('/');
        if (JwksCache.TryGetValue(authority, out var cached) && (DateTime.UtcNow - cached.FetchedAt).TotalMinutes < 5 && cached.Keys.Count > 0)
            return cached.Keys;

        try
        {
            var json = await JwksHttp.GetStringAsync($"{authority}/.well-known/jwks.json");
            var keys = ParseJwks(json);
            if (keys.Count > 0)
                JwksCache[authority] = (DateTime.UtcNow, keys);
            return keys;
        }
        catch
        {
            return cached.Keys ?? new();
        }
    }

    private static List<(string Kid, RSAParameters Params)> ParseJwks(string jwksJson)
    {
        var list = new List<(string Kid, RSAParameters Params)>();
        using var doc = JsonDocument.Parse(jwksJson);
        if (!doc.RootElement.TryGetProperty("keys", out var keysEl) || keysEl.ValueKind != JsonValueKind.Array)
            return list;
        foreach (var k in keysEl.EnumerateArray())
        {
            var kty = k.TryGetProperty("kty", out var ktyEl) ? ktyEl.GetString() : null;
            if (!string.Equals(kty, "RSA", StringComparison.OrdinalIgnoreCase)) continue;
            if (!k.TryGetProperty("n", out var nEl) || !k.TryGetProperty("e", out var eEl)) continue;
            var nStr = nEl.GetString();
            var eStr = eEl.GetString();
            if (string.IsNullOrEmpty(nStr) || string.IsNullOrEmpty(eStr)) continue;
            var kid = k.TryGetProperty("kid", out var kidEl) ? (kidEl.GetString() ?? "") : "";
            list.Add((kid, new RSAParameters { Modulus = Base64UrlDecode(nStr), Exponent = Base64UrlDecode(eStr) }));
        }
        return list;
    }

    /// <summary>Deserialize chuỗi JSON lồng nhưng giữ nguyên các trường điều khiển từ outer request (WAUserCode, FlagIsDelete, GwUserCode, GwPassword, Tid).</summary>
    protected static T DeserializePreservingOuter<T>(string? json, T outer) where T : MgWARQBase
    {
        if (string.IsNullOrWhiteSpace(json)) return outer;
        var inner = TryDeserialize<T>(json);
        if (inner == null) return outer;
        if (string.IsNullOrWhiteSpace(inner.WAUserCode)) inner.WAUserCode = outer.WAUserCode;
        if (string.IsNullOrWhiteSpace(inner.FlagIsDelete)) inner.FlagIsDelete = outer.FlagIsDelete;
        if (string.IsNullOrWhiteSpace(inner.GwUserCode)) inner.GwUserCode = outer.GwUserCode;
        if (string.IsNullOrWhiteSpace(inner.GwPassword)) inner.GwPassword = outer.GwPassword;
        if (string.IsNullOrWhiteSpace(inner.Tid)) inner.Tid = outer.Tid;
        if (string.IsNullOrWhiteSpace(inner.NetworkID)) inner.NetworkID = outer.NetworkID;
        if (string.IsNullOrWhiteSpace(inner.OrgID)) inner.OrgID = outer.OrgID;
        return inner;
    }

    /// <summary>Kiểm mật khẩu khi đăng nhập, có giới hạn lượt sai theo cặp tài khoản + địa chỉ.</summary>
    protected bool VerifyLogin(string? stored, string? input, string account)
    {
        if (Services.LoginThrottle.IsLocked(HttpContext, account))
            throw new MgBizException(MgErr.GatewayCore_Inos_RequestToken, Services.LoginThrottle.LockedMessage);
        var ok = Services.MgPasswordHelper.Verify(stored, input);
        if (ok) Services.LoginThrottle.Success(HttpContext, account); else Services.LoginThrottle.Fail(HttpContext, account);
        return ok;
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

    protected Mg_c_K_DT_Sys BuildErrorSysInfo(Exception ex, string controllerName, string actionName, string tid)
    {
        var errCode = ex is MgBizException mb ? mb.ErrorCode : $"{controllerName}.{actionName}";
        var errs = new List<Mg_c_K_DT_SysError>
        {
            new() { PCode = "strControllerName", PVal = controllerName },
            new() { PCode = "strFunctionName", PVal = actionName },
            new() { PCode = "Tid", PVal = tid },
            new() { PCode = "ErrorCode", PVal = errCode },
            new() { PCode = "Exc", PVal = ex.Message }
        };
        if (ex is MgBizException mb2)
            errs.AddRange(mb2.Params.Select(p => new Mg_c_K_DT_SysError { PCode = p.FieldName?.ToString(), PVal = p.ErrorMessage?.ToString() }));
        return new Mg_c_K_DT_Sys
        {
            Lst_c_K_DT_SysInfo = new List<Mg_c_K_DT_SysInfo>
            {
                new() { Tid = tid, ErrorCode = errCode, FlagWarning = "0", Remark = ex.Message }
            },
            Lst_c_K_DT_SysError = errs
        };
    }

    protected IActionResult ServiceSuccess<T>(T data)
        => PascalJson(new MgServiceResult<T> { Success = true, Data = data, Exception = null });

    protected IActionResult ServiceError<T>(Exception ex, T data, string controllerName, string actionName, string tid) where T : MgWARTBase, new()
    {
        data ??= new T();
        data.c_K_DT_Sys = BuildErrorSysInfo(ex, controllerName, actionName, tid);
        return PascalJson(new MgServiceResult<T> { Success = false, Data = data, Exception = null });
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
        if (Request?.ContentType != null && Request.ContentType.Contains("application/json", StringComparison.OrdinalIgnoreCase))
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
