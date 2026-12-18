using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Controllers;

/// <summary>
/// Control Plane phân quyền truy cập Ứng dụng &amp; App Switcher tập trung cho toàn bộ hệ sinh thái VinaCore (40 apps).
/// Đánh giá theo thứ tự ưu tiên nghiêm ngặt: USER (email) -&gt; ROLE (hợp vai trò) -&gt; PUBLIC (ẩn danh/công khai).
/// </summary>
[ApiController]
[Route("api/v1/app-access")]
[Produces("application/json")]
[Authorize(Policy = "PlatformAdmin")]
public class AppAccessPolicyController(AppDbContext db) : ControllerBase
{
    private static readonly HashSet<string> ValidPrincipalTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "PUBLIC", "ROLE", "USER"
    };

    private static readonly HashSet<string> PublicOnlyRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "public", "guest", "anonymous"
    };

    /// <summary>
    /// Đánh giá danh sách ứng dụng được phép và quyền hiển thị nút App Switcher cho người dùng/phiên hiện tại.
    /// Mở ẩn danh ([AllowAnonymous]) với CORS *.onrender.com / localhost để mọi app trong fleet gọi trực tiếp.
    /// </summary>
    [HttpGet("allowed-apps")]
    [AllowAnonymous]
    public async Task<IActionResult> GetAllowedApps(
        [FromQuery] string? email = null,
        [FromQuery] string? roles = null,
        [FromQuery] string? currentApp = null)
    {
        var policies = await LoadActivePoliciesSafeAsync();
        var cleanEmail = (email ?? string.Empty).Trim();
        var parsedRoles = (roles ?? string.Empty)
            .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        // 1. Ưu tiên cao nhất: chính sách USER khớp theo email (không phân biệt hoa/thường)
        if (!string.IsNullOrEmpty(cleanEmail))
        {
            var userPolicy = policies.FirstOrDefault(p =>
                string.Equals(p.PrincipalType, "USER", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(p.PrincipalKey.Trim(), cleanEmail, StringComparison.OrdinalIgnoreCase));

            if (userPolicy != null)
            {
                return Ok(BuildEvalResult([userPolicy], currentApp));
            }
        }

        // 2. Nếu không có email & không có role, hoặc chỉ chứa role public/guest -> dùng chính sách PUBLIC
        var isPublicOnly = parsedRoles.Length == 0 || parsedRoles.All(r => PublicOnlyRoles.Contains(r));
        if (isPublicOnly)
        {
            var publicPolicy = policies.FirstOrDefault(p =>
                string.Equals(p.PrincipalType, "PUBLIC", StringComparison.OrdinalIgnoreCase));
            return Ok(publicPolicy != null
                ? BuildEvalResult([publicPolicy], currentApp)
                : FailClosedResult(currentApp));
        }

        // 3. Ưu tiên thứ 2: hợp (union) tất cả chính sách ROLE đang active khớp với bất kỳ role nào được gửi lên
        var roleSet = new HashSet<string>(parsedRoles, StringComparer.OrdinalIgnoreCase);
        var matchedRoles = policies.Where(p =>
            string.Equals(p.PrincipalType, "ROLE", StringComparison.OrdinalIgnoreCase) &&
            roleSet.Contains(p.PrincipalKey.Trim())).ToList();

        if (matchedRoles.Count > 0)
        {
            return Ok(BuildEvalResult(matchedRoles, currentApp));
        }

        // 4. Fallback cuối cùng: chính sách PUBLIC (fail-closed nếu chưa có)
        var fallbackPublic = policies.FirstOrDefault(p =>
            string.Equals(p.PrincipalType, "PUBLIC", StringComparison.OrdinalIgnoreCase));
        return Ok(fallbackPublic != null
            ? BuildEvalResult([fallbackPublic], currentApp)
            : FailClosedResult(currentApp));
    }

    [HttpGet("policies")]
    public async Task<IActionResult> ListPolicies([FromQuery] string? q = null, [FromQuery] string? principalType = null)
    {
        var all = await LoadAllPoliciesSafeAsync();
        IEnumerable<AppAccessPolicy> query = all;

        if (!string.IsNullOrWhiteSpace(principalType))
        {
            var pt = principalType.Trim();
            query = query.Where(p => string.Equals(p.PrincipalType, pt, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim();
            query = query.Where(p =>
                p.PrincipalKey.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                p.DisplayName.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                p.AllowedAppsCsv.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                p.Note.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        var ordered = query
            .OrderBy(p => PrincipalSortRank(p.PrincipalType))
            .ThenBy(p => p.PrincipalKey, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return Ok(ordered);
    }

    [HttpPost("policies")]
    public async Task<IActionResult> CreatePolicy([FromBody] AppAccessPolicyRequest req)
    {
        var validation = ValidateAndNormalize(req);
        if (validation.Error != null) return BadRequest(new { error = validation.Error });

        await EnsureTableReadyAsync();
        var exists = await db.AppAccessPolicies.AsNoTracking()
            .AnyAsync(p => p.PrincipalType.ToUpper() == validation.PrincipalType
                        && p.PrincipalKey.ToLower() == validation.PrincipalKey.ToLower());
        if (exists)
            return Conflict(new { error = $"Đã tồn tại chính sách cho {validation.PrincipalType}:{validation.PrincipalKey}." });

        var entity = new AppAccessPolicy
        {
            PrincipalType = validation.PrincipalType,
            PrincipalKey = validation.PrincipalKey,
            DisplayName = validation.DisplayName,
            AllowedAppsCsv = validation.AllowedAppsCsv,
            AllowCrossAppSwitcher = req.AllowCrossAppSwitcher,
            IsActive = req.IsActive,
            Note = validation.Note,
            UpdatedBy = ResolveActor(req.UpdatedBy),
            UpdatedAtUtc = DateTime.UtcNow
        };

        db.AppAccessPolicies.Add(entity);
        await db.SaveChangesAsync();
        return Ok(entity);
    }

    [HttpPut("policies/{id:int}")]
    public async Task<IActionResult> UpdatePolicy(int id, [FromBody] AppAccessPolicyRequest req)
    {
        var validation = ValidateAndNormalize(req);
        if (validation.Error != null) return BadRequest(new { error = validation.Error });

        await EnsureTableReadyAsync();
        var entity = await db.AppAccessPolicies.FirstOrDefaultAsync(p => p.Id == id);
        if (entity == null) return NotFound(new { error = $"Không tìm thấy chính sách #{id}." });

        var duplicate = await db.AppAccessPolicies.AsNoTracking()
            .AnyAsync(p => p.Id != id
                        && p.PrincipalType.ToUpper() == validation.PrincipalType
                        && p.PrincipalKey.ToLower() == validation.PrincipalKey.ToLower());
        if (duplicate)
            return Conflict(new { error = $"Đã tồn tại chính sách khác cho {validation.PrincipalType}:{validation.PrincipalKey}." });

        entity.PrincipalType = validation.PrincipalType;
        entity.PrincipalKey = validation.PrincipalKey;
        entity.DisplayName = validation.DisplayName;
        entity.AllowedAppsCsv = validation.AllowedAppsCsv;
        entity.AllowCrossAppSwitcher = req.AllowCrossAppSwitcher;
        entity.IsActive = req.IsActive;
        entity.Note = validation.Note;
        entity.UpdatedBy = ResolveActor(req.UpdatedBy);
        entity.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return Ok(entity);
    }

    [HttpDelete("policies/{id:int}")]
    public async Task<IActionResult> DeletePolicy(int id)
    {
        await EnsureTableReadyAsync();
        var entity = await db.AppAccessPolicies.FirstOrDefaultAsync(p => p.Id == id);
        if (entity == null) return NotFound(new { error = $"Không tìm thấy chính sách #{id}." });

        db.AppAccessPolicies.Remove(entity);
        await db.SaveChangesAsync();
        return Ok(new { ok = true, id });
    }

    private async Task EnsureTableReadyAsync()
    {
        try
        {
            _ = await db.AppAccessPolicies.AsNoTracking().AnyAsync();
        }
        catch
        {
            await Seeder.EnsureAppAccessPoliciesAsync(db);
        }
    }

    private async Task<List<AppAccessPolicy>> LoadAllPoliciesSafeAsync()
    {
        try
        {
            var list = await db.AppAccessPolicies.AsNoTracking().ToListAsync();
            if (list.Count == 0)
            {
                await Seeder.EnsureAppAccessPoliciesAsync(db);
                list = await db.AppAccessPolicies.AsNoTracking().ToListAsync();
            }
            return list;
        }
        catch
        {
            await Seeder.EnsureAppAccessPoliciesAsync(db);
            return await db.AppAccessPolicies.AsNoTracking().ToListAsync();
        }
    }

    private async Task<List<AppAccessPolicy>> LoadActivePoliciesSafeAsync()
    {
        var all = await LoadAllPoliciesSafeAsync();
        return all.Where(p => p.IsActive).ToList();
    }

    private string ResolveActor(string? fallback)
    {
        var user = HttpContext?.User?.Identity?.Name;
        if (!string.IsNullOrWhiteSpace(user)) return user.Trim();
        var emailClaim = HttpContext?.User?.FindFirst("email")?.Value;
        if (!string.IsNullOrWhiteSpace(emailClaim)) return emailClaim.Trim();
        return string.IsNullOrWhiteSpace(fallback) ? "admin" : fallback.Trim();
    }

    private static int PrincipalSortRank(string? t) => (t ?? "").ToUpperInvariant() switch
    {
        "PUBLIC" => 0,
        "ROLE" => 1,
        "USER" => 2,
        _ => 3
    };

    private static (string? Error, string PrincipalType, string PrincipalKey, string DisplayName, string AllowedAppsCsv, string Note)
        ValidateAndNormalize(AppAccessPolicyRequest req)
    {
        var type = (req.PrincipalType ?? "").Trim().ToUpperInvariant();
        if (!ValidPrincipalTypes.Contains(type))
            return ("PrincipalType phải là PUBLIC, ROLE hoặc USER.", "", "", "", "", "");

        var key = (req.PrincipalKey ?? "").Trim();
        if (type == "PUBLIC" && string.IsNullOrEmpty(key)) key = "public";
        if (string.IsNullOrEmpty(key))
            return ("Cần nhập PrincipalKey (tên vai trò hoặc email người dùng).", "", "", "", "", "");
        if (type == "USER") key = key.ToLowerInvariant();

        var csvTokens = ParseCsvTokens(req.AllowedAppsCsv);
        var normalizedCsv = csvTokens.Contains("*")
            ? "*"
            : string.Join(",", csvTokens);

        var display = string.IsNullOrWhiteSpace(req.DisplayName) ? key : req.DisplayName.Trim();
        var note = (req.Note ?? string.Empty).Trim();
        return (null, type, key, display, normalizedCsv, note);
    }

    private static string[] ParseCsvTokens(string? csv)
    {
        if (string.IsNullOrWhiteSpace(csv)) return [];
        return csv.Split([',', ';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => s == "*" ? "*" : s.ToLowerInvariant())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static AppAccessEvalResponse BuildEvalResult(List<AppAccessPolicy> matched, string? currentApp)
    {
        var allowSwitcher = matched.Any(p => p.AllowCrossAppSwitcher);
        var tokens = matched.SelectMany(p => ParseCsvTokens(p.AllowedAppsCsv))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var allowedAll = tokens.Contains("*", StringComparer.OrdinalIgnoreCase);
        var allowedSlugs = allowedAll
            ? new[] { "*" }
            : tokens.Where(t => t != "*").OrderBy(t => t, StringComparer.OrdinalIgnoreCase).ToArray();

        return new AppAccessEvalResponse(
            AllowSwitcher: allowSwitcher,
            AllowedAll: allowedAll,
            AllowedAppSlugs: allowedSlugs,
            MatchedPolicies: matched.Select(p => $"{p.PrincipalType}:{p.PrincipalKey}").ToArray(),
            CurrentApp: (currentApp ?? string.Empty).Trim().ToLowerInvariant(),
            GovernedBy: "MiniGate");
    }

    private static AppAccessEvalResponse FailClosedResult(string? currentApp) => new(
        AllowSwitcher: false,
        AllowedAll: false,
        AllowedAppSlugs: [],
        MatchedPolicies: ["FALLBACK:fail-closed"],
        CurrentApp: (currentApp ?? string.Empty).Trim().ToLowerInvariant(),
        GovernedBy: "MiniGate");
}

public sealed record AppAccessEvalResponse(
    bool AllowSwitcher,
    bool AllowedAll,
    string[] AllowedAppSlugs,
    string[] MatchedPolicies,
    string CurrentApp,
    string GovernedBy);

public sealed class AppAccessPolicyRequest
{
    public string PrincipalType { get; set; } = "ROLE";
    public string PrincipalKey { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string AllowedAppsCsv { get; set; } = "";
    public bool AllowCrossAppSwitcher { get; set; }
    public bool IsActive { get; set; } = true;
    public string Note { get; set; } = "";
    public string? UpdatedBy { get; set; }
}
