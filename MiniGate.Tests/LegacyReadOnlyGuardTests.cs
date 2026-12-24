using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using MiniGate.Services;
using Xunit;

namespace MiniGate.Tests;

public class LegacyReadOnlyGuardTests
{
    // Vai trống = chưa đăng nhập: để bước kiểm đăng nhập trả 401.
    [Theory]
    [InlineData("Viewer", "POST", "/SysUser/WA_Sys_User_Create", false)]
    [InlineData("Viewer", "POST", "/Seq/WA_Seq_Common_Get", false)]
    [InlineData("Viewer", "POST", "/QRBrand/WA_ELTS_eTEM_Search", false)]
    [InlineData("Viewer", "POST", "/MstNNT/WA_RptSv_Mst_NNT_Update", false)]
    [InlineData("Viewer", "POST", "/iGoss/iGoss_UploadFile", false)]
    [InlineData("Viewer", "PUT", "/SysUser/WA_Sys_User_Get", false)]
    [InlineData("Viewer", "POST", "/SysUser/WA_Sys_User_Get", true)]
    [InlineData("Viewer", "POST", "/sysuser/wa_sys_user_login/", true)]
    [InlineData("Viewer", "POST", "/SysUser/WA_Sys_User_RefreshToken", true)]
    [InlineData("Sales", "POST", "/SysUser/WA_Sys_User_Create", true)]
    [InlineData("Admin", "POST", "/SysUser/WA_Sys_User_Create", true)]
    [InlineData("", "POST", "/SysUser/WA_Sys_User_Create", true)]
    [InlineData("Viewer", "GET", "/", true)]
    [InlineData("Viewer", "POST", "/api/auth/logout", true)]
    [InlineData("Viewer", "POST", "/api/auth/refresh", true)]
    [InlineData("Viewer", "POST", "/api/v1/i18n/language", true)]
    public async Task VaiChiXem_BiChanLenhGhi_ODuongCu(string role, string method, string path, bool allowed)
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.Method = method;
        ctx.Request.Path = path;
        if (role != "") ctx.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("role", role), new Claim("email", "a@b.vn")], "test", "name", "role"));

        var reached = false;
        var app = new ApplicationBuilder(new ServiceCollection().AddLogging().BuildServiceProvider());
        app.UseLegacyReadOnlyGuard();
        app.Run(_ => { reached = true; return Task.CompletedTask; });
        ctx.RequestServices = app.ApplicationServices;
        await app.Build()(ctx);

        Assert.Equal(allowed, reached);
        Assert.Equal(allowed ? 200 : 403, ctx.Response.StatusCode);
    }
}
