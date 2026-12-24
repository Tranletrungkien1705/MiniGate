using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniGate.Data;
using MiniGate.Services;
using Xunit;

namespace MiniGate.Tests;

[Collection("VinaProcessEnvironment")] // đổi biến môi trường của cả tiến trình
public class CorsAndRestartTests : IAsyncLifetime
{
    private static readonly string[] Names = ["ASPNETCORE_ENVIRONMENT", "CONNECTION_STRING", "SSO_AUTHORITY"];
    private readonly string?[] _old = Names.Select(Environment.GetEnvironmentVariable).ToArray();
    private WebApplicationFactory<Program> _factory = null!;

    public Task InitializeAsync()
    {
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Production");
        Environment.SetEnvironmentVariable("CONNECTION_STRING", $"Data Source={Path.Combine(Path.GetTempPath(), $"minigate_cors_{Guid.NewGuid():N}.db")}");
        Environment.SetEnvironmentVariable("SSO_AUTHORITY", "http://127.0.0.1:9");
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseEnvironment("Production"));
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
        for (var i = 0; i < Names.Length; i++) Environment.SetEnvironmentVariable(Names[i], _old[i]);
    }

    [Theory]
    [InlineData("https://minigate-iskv.onrender.com", true)]
    [InlineData("https://minidms-v2.onrender.com", true)]
    [InlineData("https://vinacore-miniwms.vercel.app", true)]
    [InlineData("https://ke-gian.onrender.com", false)]
    [InlineData("https://miniwms.onrender.com", false)] // tên cũ không còn máy chủ, ai cũng đăng ký được
    [InlineData("http://localhost:5173", false)]
    public async Task ChiNhanDiaChiCuaHe(string origin, bool allowed)
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", origin);
        using var res = await client.GetAsync("/api/v1/app-access/allowed-apps?roles=User");
        Assert.Equal(allowed, res.Headers.TryGetValues("Access-Control-Allow-Origin", out var got) && got.Single() == origin);
    }

    [Fact]
    public void DanhSachDiaChi_KhopVoiThanhUngDung()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "clientapp", "src"))) dir = dir.Parent;
        var js = File.ReadAllText(Path.Combine(dir!.FullName, "clientapp", "src", "vinacore-ui", "config", "appEdgeRouter.js"));
        var hosts = Regex.Matches(js, @"\w+: 'https://([a-z0-9-]+\.onrender\.com)'").Select(m => m.Groups[1].Value).ToList();
        Assert.True(hosts.Count > 30);
        Assert.All(hosts, h => Assert.True(FleetOrigins.Contains(h), h));
    }

    [Fact]
    public async Task KhoiDongLai_GiuTaiKhoan_ChiDoiDiaChiConDungGiaTriCu()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        foreach (var x in await db.SysUserAccounts.IgnoreQueryFilters().Where(x => x.UserCode.Contains("@")).ToListAsync()) { x.UserPassword = "da-doi"; x.FlagActive = x.FlagSysAdmin = "0"; }
        foreach (var x in await db.MstSvSysUsers.IgnoreQueryFilters().Where(x => x.UserCode.Contains("@")).ToListAsync()) { x.UserPassword = "da-doi"; x.FlagActive = "0"; }
        foreach (var x in await db.RptSvSysUsers.IgnoreQueryFilters().Where(x => x.UserCode.Contains("@")).ToListAsync()) { x.UserPassword = "da-doi"; x.FlagActive = x.FlagSysAdmin = "0"; }
        foreach (var x in await db.InosUserProfiles.IgnoreQueryFilters().Where(x => x.UserCode.Contains("@")).ToListAsync()) { x.Password = "da-doi"; x.FlagActive = "0"; }
        var networks = await db.MstSvNetworks.IgnoreQueryFilters().OrderBy(x => x.NetworkID).ToListAsync();
        networks[0].WSUrlAddr = "https://miniwms.onrender.com"; // cơ sở dữ liệu cũ
        networks[1].WSUrlAddr = "https://kho-rieng.example.vn"; // quản trị đã đổi
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var before = await SnapshotAsync(db);
        Assert.Contains("da-doi", before);

        await Seeder.SeedAsync(db); // khởi động lại
        db.ChangeTracker.Clear();
        Assert.Equal(before, await SnapshotAsync(db));
        Assert.Equal(["https://miniwms-iegk.onrender.com", "https://kho-rieng.example.vn"],
            await db.MstSvNetworks.IgnoreQueryFilters().OrderBy(x => x.NetworkID).Select(x => x.WSUrlAddr).Take(2).ToListAsync());

        static async Task<string> SnapshotAsync(AppDbContext db) => string.Join("\n",
            (await db.SysUserAccounts.IgnoreQueryFilters().AsNoTracking().OrderBy(x => x.UserCode).ToListAsync()).Select(x => $"S {x.UserCode}|{x.UserPassword}|{x.FlagActive}|{x.FlagSysAdmin}|{x.FlagNNTAdmin}")
            .Concat((await db.MstSvSysUsers.IgnoreQueryFilters().AsNoTracking().OrderBy(x => x.UserCode).ToListAsync()).Select(x => $"M {x.UserCode}|{x.UserPassword}|{x.FlagActive}"))
            .Concat((await db.RptSvSysUsers.IgnoreQueryFilters().AsNoTracking().OrderBy(x => x.UserCode).ToListAsync()).Select(x => $"R {x.UserCode}|{x.UserPassword}|{x.FlagActive}|{x.FlagSysAdmin}"))
            .Concat((await db.InosUserProfiles.IgnoreQueryFilters().AsNoTracking().OrderBy(x => x.UserCode).ToListAsync()).Select(x => $"I {x.UserCode}|{x.Password}|{x.FlagActive}")));
    }
}
