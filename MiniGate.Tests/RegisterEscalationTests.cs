using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using MiniGate.Data;
using MiniGate.Services;
using Xunit;

namespace MiniGate.Tests;

/// <summary>Khách và người tự đăng ký MiniSSO (vai User) không lấy được quyền, mã băm hay mật khẩu của ai.</summary>
[Collection("VinaProcessEnvironment")] // đổi biến môi trường của cả tiến trình
public class RegisterEscalationTests : IAsyncLifetime
{
    private const string Issuer = "http://sso.invalid";
    private const string Core = "/api/v1/gateway/core/";
    private static readonly SymmetricSecurityKey Key = new(Encoding.UTF8.GetBytes("khoa-ky-chi-dung-trong-bai-kiem-tra-32"));
    private static readonly string[] Names = ["ASPNETCORE_ENVIRONMENT", "CONNECTION_STRING", "SSO_AUTHORITY"];
    private readonly string?[] _old = Names.Select(Environment.GetEnvironmentVariable).ToArray();
    private WebApplicationFactory<Program> _factory = null!;

    public Task InitializeAsync()
    {
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Production");
        Environment.SetEnvironmentVariable("CONNECTION_STRING", $"Data Source={Path.Combine(Path.GetTempPath(), $"minigate_dk_{Guid.NewGuid():N}.db")}");
        Environment.SetEnvironmentVariable("SSO_AUTHORITY", Issuer);
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseEnvironment("Production")
            .ConfigureServices(s => s.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, o =>
            {
                o.Authority = null;
                o.Configuration = null;
                o.ConfigurationManager = null;
                o.TokenValidationParameters = new TokenValidationParameters { ValidIssuer = Issuer, ValidateAudience = false, IssuerSigningKey = Key, NameClaimType = "name", RoleClaimType = "role" };
            })));
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
        for (var i = 0; i < Names.Length; i++) Environment.SetEnvironmentVariable(Names[i], _old[i]);
    }

    [Fact]
    public async Task Khach_DangKyTuDatMa_KhongTuKichHoatDuoc()
    {
        using var guest = _factory.CreateClient();
        var log = new List<string>();
        await Step("đăng ký", "Inos_RegisterMobile", new { UserCode = "nguoi.la@ngoai.vn", Password = "Mat-khau-la-9", VerificationCode = "111111" });
        await Step("kích hoạt bằng mã tự đặt", "Inos_ActivateMobile", new { Email = "nguoi.la@ngoai.vn", Code = "111111" });
        var token = await Step("lấy khóa phiên", "Inos_RequestToken", new { UserCode = "nguoi.la@ngoai.vn", Password = "Mat-khau-la-9" });
        await Step("đăng nhập ngoài tự tạo tài khoản", "Inos_RequestTokenExternal", new { provider = "zalo", identity = "nguoi.la2@ngoai.vn", authCode = "bịa", exPassword = "Mat-khau-la-9" });

        // khóa phiên vừa lấy có làm được gì trong app không
        if (JsonDocument.Parse(token).RootElement.ToString() is var raw && raw.Contains("inos_at_"))
        {
            using var session = _factory.CreateClient();
            session.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", raw[raw.IndexOf("inos_at_")..][..40]);
            foreach (var path in new[] { Core + "Inos_GetUserInfor", Core + "Inos_GetUserOrg" })
            {
                var res = await session.PostAsJsonAsync(path, new { });
                log.Add($"dùng khóa phiên gọi {path}: {(int)res.StatusCode} {Cut(await res.Content.ReadAsStringAsync())}");
            }
        }
        using var scope = _factory.Services.CreateScope();
        var made = await scope.ServiceProvider.GetRequiredService<AppDbContext>().InosUserProfiles.IgnoreQueryFilters().AsNoTracking().Where(x => x.UserCode.Contains("nguoi.la")).ToListAsync();
        Assert.True(made.All(x => x.FlagActive != "1"), "tài khoản tự bật: " + string.Join(", ", made.Where(x => x.FlagActive == "1").Select(x => x.UserCode)) + "\n" + string.Join("\n", log));

        async Task<string> Step(string name, string action, object body)
        {
            var res = await guest.PostAsJsonAsync(Core + action, body);
            var text = await res.Content.ReadAsStringAsync();
            log.Add($"{name}: {(int)res.StatusCode} {Cut(text)}");
            return text;
        }
    }

    [Fact]
    public async Task VaiUserVaKhach_KhongDoiDuocTaiKhoanNguoiKhac()
    {
        await SetPasswordsAsync("Mat-khau-goc-9");
        using var user = Client("User");
        using var guest = _factory.CreateClient();
        var before = await SnapshotAsync();
        string victim;
        using (var scope = _factory.Services.CreateScope())
            victim = (await scope.ServiceProvider.GetRequiredService<AppDbContext>().InosUserProfiles.IgnoreQueryFilters().AsNoTracking().FirstAsync(x => x.FlagActive == "1" && x.FlagDeleted != "1")).UserCode;

        var log = new List<string>();
        foreach (var (name, client) in new[] { ("khách", guest), ("User", user) })
        {
            await Step(name, client, Core + "Inos_EditProfile", new { UserCode = victim, ChangeName = true, Name = "Bị đổi bởi " + name });
            await Step(name, client, Core + "Inos_ResetPassword", new { UserCode = victim, Code = "000000", Password = "Ke-gian-99" });
            await Step(name, client, "/api/v1/accounts/reset-password", new { Store = "INOS", UserCode = victim, NewPassword = "Ke-gian-99" });
        }
        Assert.True(before == await SnapshotAsync(), "bảng tài khoản bị đổi\n" + string.Join("\n", log));

        async Task Step(string name, HttpClient client, string path, object body)
        {
            var res = await client.PostAsJsonAsync(path, body);
            log.Add($"{name} {path}: {(int)res.StatusCode} {Cut(await res.Content.ReadAsStringAsync())}");
        }
    }

    [Fact]
    public async Task VaiUserVaKhach_KhongDocDuocMaBam()
    {
        await SetPasswordsAsync("Mat-khau-goc-9");
        var secrets = await SecretsAsync();
        Assert.NotEmpty(secrets);
        using var user = Client("User");
        using var guest = _factory.CreateClient();
        // Mọi đường GET không tham số và mọi đường POST chỉ đọc (…_Get, …_GetForCurrentUser) của tài khoản.
        var routes = _factory.Services.GetServices<Microsoft.AspNetCore.Routing.EndpointDataSource>().SelectMany(d => d.Endpoints).OfType<Microsoft.AspNetCore.Routing.RouteEndpoint>()
            .SelectMany(e => (e.Metadata.GetMetadata<Microsoft.AspNetCore.Routing.HttpMethodMetadata>()?.HttpMethods ?? []).Select(m => (Method: m, Path: PathOf(e))))
            .Where(r => r.Path.StartsWith("/api/") && !r.Path.Contains('{') && (r.Method == "GET" || (r.Method == "POST" && r.Path.Contains("User", StringComparison.OrdinalIgnoreCase) && r.Path.Contains("Get", StringComparison.OrdinalIgnoreCase)))).Distinct().ToList();
        Assert.Contains(routes, r => r.Method == "POST");
        var leaks = new List<string>();
        foreach (var (name, client) in new[] { ("khách", guest), ("User", user) })
            foreach (var (method, path) in routes)
            {
                using var res = method == "GET" ? await client.GetAsync(path) : await client.PostAsJsonAsync(path, new { Ft_RecordStart = "0", Ft_RecordCount = "500", WAUserCode = "kien" });
                var body = await res.Content.ReadAsStringAsync();
                if (secrets.Any(body.Contains)) leaks.Add($"{name} {method} {path} ({(int)res.StatusCode})");
            }
        Assert.True(leaks.Count == 0, $"đã quét {routes.Count} đường. Lộ:\n" + string.Join("\n", leaks));

        static string PathOf(Microsoft.AspNetCore.Routing.RouteEndpoint e)
        {
            var path = "/" + e.RoutePattern.RawText!.TrimStart('/');
            foreach (var (k, v) in e.RoutePattern.RequiredValues) path = path.Replace("{" + k + "}", v?.ToString()).Replace("[" + k + "]", v?.ToString());
            return path;
        }
    }

    [Fact]
    public async Task NhapSaiNhieuLan_ChiChanDungDiaChiDo()
    {
        await SetPasswordsAsync("Mat-khau-goc-9");
        string code;
        using (var scope = _factory.Services.CreateScope())
            code = (await scope.ServiceProvider.GetRequiredService<AppDbContext>().InosUserProfiles.IgnoreQueryFilters().AsNoTracking().FirstAsync(x => x.FlagActive == "1" && x.FlagDeleted != "1")).UserCode;
        async Task<bool> Login(string ip, string password)
        {
            using var c = _factory.CreateClient();
            c.DefaultRequestHeaders.Add("CF-Connecting-IP", ip);
            var res = await c.PostAsJsonAsync(Core + "Inos_RequestToken", new { UserCode = code, Password = password });
            return (await res.Content.ReadAsStringAsync()).Contains("inos_at_");
        }
        for (var i = 0; i < 5; i++) Assert.False(await Login("203.0.113.7", "sai-" + i));
        Assert.False(await Login("203.0.113.7", "Mat-khau-goc-9"), "sai 5 lần rồi vẫn thử tiếp được");
        Assert.True(await Login("203.0.113.8", "Mat-khau-goc-9"));
    }

    private static string Cut(string s) => s.Length > 260 ? s[..260] : s;

    private async Task SetPasswordsAsync(string password)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hash = MgPasswordHelper.Hash(password);
        foreach (var x in await db.SysUserAccounts.IgnoreQueryFilters().ToListAsync()) x.UserPassword = hash;
        foreach (var x in await db.InosUserProfiles.IgnoreQueryFilters().ToListAsync()) x.Password = hash;
        await db.SaveChangesAsync();
    }

    private async Task<List<string>> SecretsAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var all = await db.SysUserAccounts.IgnoreQueryFilters().Select(x => x.UserPassword).ToListAsync();
        all.AddRange(await db.InosUserProfiles.IgnoreQueryFilters().Select(x => x.Password).ToListAsync());
        all.AddRange(await db.RptSvSysUsers.IgnoreQueryFilters().Select(x => x.UserPassword).ToListAsync());
        all.AddRange(await db.MstSvSysUsers.IgnoreQueryFilters().Select(x => x.UserPassword).ToListAsync());
        return all.Where(x => !string.IsNullOrEmpty(x) && x.Length > 12).Distinct().ToList();
    }

    private async Task<string> SnapshotAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return string.Join("\n", (await db.SysUserAccounts.IgnoreQueryFilters().AsNoTracking().OrderBy(x => x.UserCode).ToListAsync()).Select(x => $"{x.UserCode}|{x.UserPassword}|{x.FlagActive}")
            .Concat((await db.InosUserProfiles.IgnoreQueryFilters().AsNoTracking().OrderBy(x => x.UserCode).ToListAsync()).Select(x => $"{x.UserCode}|{x.Name}|{x.Phone}|{x.Password}|{x.FlagActive}")));
    }

    private HttpClient Client(string role)
    {
        var token = new JwtSecurityToken(Issuer, claims: [new Claim("sub", "sso-" + role), new Claim("name", "Người dùng SSO"), new Claim("role", role)],
            expires: DateTime.UtcNow.AddHours(1), signingCredentials: new SigningCredentials(Key, SecurityAlgorithms.HmacSha256));
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
        return client;
    }
}
