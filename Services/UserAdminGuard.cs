using System.Security.Claims;
using System.Text.RegularExpressions;

namespace MiniGate.Services;

/// <summary>Tạo, sửa, khóa tài khoản và đổi nhóm quyền ở các đường cũ: phiên đăng nhập phải là quản trị viên. Khóa API của tổ chức vẫn dùng như trước.</summary>
public static partial class UserAdminGuard
{
    [GeneratedRegex(@"WA_(RptSv_)?Sys_(User|Group|Access|UserInGroup|UserLicense)_(Create|Update|Delete|Save|Activate)/?$", RegexOptions.IgnoreCase)]
    private static partial Regex AccountWrite();

    public static bool IsBlocked(string? path, ClaimsPrincipal user) =>
        AccountWrite().IsMatch(path ?? "") && user.Identity?.IsAuthenticated == true
        && user.Identity.AuthenticationType != ApiKeyAuthHandler.SchemeName
        && !user.Claims.Any(c => (c.Type is "role" or ClaimTypes.Role) && (c.Value is "Admin" or "SuperAdmin"));

    public static async Task Run(HttpContext ctx, Func<Task> next)
    {
        if (IsBlocked(ctx.Request.Path.Value, ctx.User))
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            await ctx.Response.WriteAsJsonAsync(new { error = "Chỉ quản trị viên được quản lý tài khoản và nhóm quyền.", message = "Chỉ quản trị viên được quản lý tài khoản và nhóm quyền." });
            return;
        }
        await next();
    }
}
