using Microsoft.EntityFrameworkCore;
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
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using MiniGate.Data;
using Xunit;

namespace MiniGate.Tests;

/// <summary>
/// Kiểm thử E2E nghiệp vụ MiniGate qua HTTP pipeline thực (WebApplicationFactory):
/// Guest 401 + Public Health, Gate Pass / Check-in, License Inspection, QR Verify, Violation Hold, và Export Binary.
/// </summary>
public class DomainWorkflowE2ETests
{
    private const string TestJwtIssuer = "https://minisso-test.local";
    private static readonly SymmetricSecurityKey TestSigningKey =
        new(Encoding.UTF8.GetBytes("MiniGate-E2E-Test-Signing-Key-32Bytes!!"));

    private static string CreateAdminJwt(string role = "Admin")
    {
        var creds = new SigningCredentials(TestSigningKey, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: TestJwtIssuer,
            claims: new[] { new Claim("sub", "e2e-admin"), new Claim("name", "admin"), new Claim("role", role) },
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static WebApplicationFactory<Program> CreateFactory(string dbPath, string environment = "Development") =>
        new WebApplicationFactory<Program>()
            .WithWebHostBuilder(b => b
                .UseEnvironment(environment)
                .UseSetting("Biz_GwUserCode", "GW_USER")
                .UseSetting("Biz_GwPassword", "GW_PASSWORD")
                .ConfigureServices(services =>
                {
                    services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, o =>
                    {
                        o.Authority = null;
                        o.Configuration = null;
                        o.RequireHttpsMetadata = false;
                        o.TokenValidationParameters = new TokenValidationParameters
                        {
                            ValidateIssuer = true,
                            ValidIssuer = TestJwtIssuer,
                            ValidateAudience = false,
                            ValidateLifetime = true,
                            ValidateIssuerSigningKey = true,
                            IssuerSigningKey = TestSigningKey,
                            NameClaimType = "name",
                            RoleClaimType = "role"
                        };
                    });
                }));

    // Các test dưới gọi thẳng controller, không có máy chủ: chạy như trên máy phát triển.
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void UseDevelopment() => Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");

    [Fact]
    public async Task KhoaMau_OProduction_Nhan401_KhoaThatVaPhienDangNhapVanChay()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"minigate_key_{Guid.NewGuid():N}.db");
        var prevConn = Environment.GetEnvironmentVariable("CONNECTION_STRING");
        Environment.SetEnvironmentVariable("CONNECTION_STRING", $"Data Source={dbPath}");
        try
        {
            await using var factory = CreateFactory(dbPath, "Production");
            using var http = factory.CreateClient();
            const string orgKey = "khoa-that-cua-to-chuc", clientKey = "khoa-that-cua-doi-tac";
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.Orgs.Add(new MiniGate.Models.Org { Id = Guid.NewGuid(), Name = "Tổ chức thật", ApiKey = orgKey });
                db.Clients.Add(new MiniGate.Models.ApiClient { Name = "Đối tác thật", ApiKey = clientKey, IsActive = true, Status = "ACTIVE" });
                await db.SaveChangesAsync();
            }

            async Task<HttpResponseMessage> Send(HttpMethod method, string url, string header, string value)
            {
                using var req = new HttpRequestMessage(method, url);
                req.Headers.TryAddWithoutValidation(header, value);
                if (method == HttpMethod.Post) req.Content = JsonContent.Create(new { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" });
                return await http.SendAsync(req);
            }

            foreach (var sample in new[] { TenantContext.DefaultApiKey, "gk_demo_mobile", "gk_erp_bravo_sync" })
            {
                Assert.Equal(HttpStatusCode.Unauthorized, (await Send(HttpMethod.Get, "/api/v1/export/gateway.xlsx", "X-Api-Key", sample)).StatusCode);
                Assert.Equal(HttpStatusCode.Unauthorized, (await Send(HttpMethod.Get, "/api/v1/export/gateway.xlsx", "Authorization", "Bearer " + sample)).StatusCode);
            }
            Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Get, "/api/v1/export/gateway.xlsx", "X-Api-Key", orgKey)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Get, "/api/v1/export/gateway.xlsx", "X-Api-Key", clientKey)).StatusCode);

            // Màn hình web chỉ gửi cookie phiên đăng nhập, không gửi khóa nào.
            var bySession = await Send(HttpMethod.Post, "/MstProvince/WA_Mst_Province_Get", "Cookie", "vc_access_token=" + CreateAdminJwt());
            Assert.Contains("\"Success\":true", await bySession.Content.ReadAsStringAsync());
        }
        finally { Environment.SetEnvironmentVariable("CONNECTION_STRING", prevConn); }
    }

    [Fact]
    public async Task QuanTri_DatLaiMatKhau_OProduction_VaiThuongBiChan()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"minigate_pw_{Guid.NewGuid():N}.db");
        var prevConn = Environment.GetEnvironmentVariable("CONNECTION_STRING");
        Environment.SetEnvironmentVariable("CONNECTION_STRING", $"Data Source={dbPath}");
        try
        {
            await using var factory = CreateFactory(dbPath, "Production");
            using var http = factory.CreateClient();
            async Task<HttpResponseMessage> Post(string role, string url, object body)
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body) };
                req.Headers.Authorization = new("Bearer", CreateAdminJwt(role));
                return await http.SendAsync(req);
            }

            foreach (var store in new[] { "SYS", "RPT", "MASTER", "INOS" })
            {
                var user = store == "RPT" ? "rptadmin" : "kien";
                using (var scope = factory.Services.CreateScope())
                {
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    if (store == "RPT") user = db.RptSvSysUsers.IgnoreQueryFilters().First().UserCode;
                }
                var body = new { store, userCode = user, newPassword = "MatKhauMoi#" + store };
                Assert.Equal(HttpStatusCode.Forbidden, (await Post("Sales", "/api/v1/accounts/reset-password", body)).StatusCode);
                Assert.Equal(HttpStatusCode.OK, (await Post("Admin", "/api/v1/accounts/reset-password", body)).StatusCode);
                using var check = factory.Services.CreateScope();
                var d = check.ServiceProvider.GetRequiredService<AppDbContext>();
                var stored = store switch
                {
                    "SYS" => d.SysUserAccounts.IgnoreQueryFilters().First(x => x.UserCode == user).UserPassword,
                    "RPT" => d.RptSvSysUsers.IgnoreQueryFilters().First(x => x.UserCode == user).UserPassword,
                    "MASTER" => d.MstSvSysUsers.IgnoreQueryFilters().First(x => x.UserCode == user).UserPassword,
                    _ => d.InosUserProfiles.IgnoreQueryFilters().First(x => x.UserCode == user).Password
                };
                Assert.True(MiniGate.Services.MgPasswordHelper.Verify(stored, body.newPassword, "Production"));
            }

            object raise = new { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Sys_User = new { UserCode = "kien", FlagSysAdmin = "1" } };
            Assert.Equal(HttpStatusCode.Forbidden, (await Post("Sales", "/SysUser/WA_Sys_User_Update", raise)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await Post("Admin", "/SysUser/WA_Sys_User_Update", raise)).StatusCode);
        }
        finally { Environment.SetEnvironmentVariable("CONNECTION_STRING", prevConn); }
    }

    [Fact]
    public void TaiKhoanMau_MatKhau123_ChiDungDuocOMayPhatTrien()
    {
        Assert.True(MiniGate.Services.MgPasswordHelper.Verify("123", "123", "Development"));
        Assert.False(MiniGate.Services.MgPasswordHelper.Verify("123", "123", "Production"));
        Assert.True(MiniGate.Services.MgPasswordHelper.Verify("mat-khau-that-7", "mat-khau-that-7", "Production"));
        Assert.True(TenantContext.IsBlockedSampleKey("rt_demo_kien", "Production"));
        Assert.NotEqual("123", TenantContext.SeedKey("123", "Production"));
    }

    [Fact]
    public async Task GatePass_CheckIn_LicenseInspection_QrVerify_ViolationHold_And_Export_E2E()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"minigate_e2e_{Guid.NewGuid():N}.db");
        var prevConn = Environment.GetEnvironmentVariable("CONNECTION_STRING");
        Environment.SetEnvironmentVariable("CONNECTION_STRING", $"Data Source={dbPath}");
        try
        {
            await using var factory = CreateFactory(dbPath);
            using var guest = factory.CreateClient();
            using var apiKeyClient = factory.CreateClient();
            apiKeyClient.DefaultRequestHeaders.Add("X-Api-Key", TenantContext.DefaultApiKey);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateAdminJwt());

            // 1. Public health stays 200 OK; unauthenticated guests and API-key-only clients get 401 on PlatformAdmin endpoints
            var healthResp = await guest.GetAsync("/healthz");
            Assert.Equal(HttpStatusCode.OK, healthResp.StatusCode);

            // Đăng nhập nhưng không phải Admin: xem được, không tạo/lộ khóa hay đổi chính sách truy cập
            using var staff = factory.CreateClient();
            staff.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateAdminJwt("Sales"));
            Assert.Equal(HttpStatusCode.OK, (await staff.GetAsync("/api/v1/dashboard")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await staff.PostAsJsonAsync("/api/v1/clients", new { name = "x" })).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await staff.PostAsync("/api/v1/clients/1/reveal", null)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync("/api/v1/app-access/policies")).StatusCode);

            var guestClientCreate = await guest.PostAsJsonAsync("/api/v1/clients", new { name = "Guest Blocked" });
            Assert.Equal(HttpStatusCode.Unauthorized, guestClientCreate.StatusCode);

            var apiKeyClientCreate = await apiKeyClient.PostAsJsonAsync("/api/v1/clients", new { name = "ApiKey Blocked" });
            Assert.Equal(HttpStatusCode.Unauthorized, apiKeyClientCreate.StatusCode);

            var guestExportTable = await guest.PostAsJsonAsync("/api/v1/export/table.xlsx", new { title = "Blocked", columns = new[] { "A" }, rows = new[] { new[] { "1" } } });
            Assert.Equal(HttpStatusCode.Unauthorized, guestExportTable.StatusCode);

            var guestLicenseMut = await guest.PostAsJsonAsync("/Invoicelicense/WA_Invoice_license_IncreaseQty", new
            {
                GwUserCode = "GW_USER",
                GwPassword = "GW_PASSWORD",
                Invoice_license = new { MST = "0109999999", Qty = 10 }
            });
            Assert.Equal(HttpStatusCode.Unauthorized, guestLicenseMut.StatusCode);

            // 2. Gate Pass & Check-in (register API client + inventory check-in document)
            var createClientResp = await client.PostAsJsonAsync("/api/v1/clients", new
            {
                name = "Cổng Kiểm Soát Kho Gate-A",
                rateLimitPerMin = 120,
                partnerName = "VinaCore Gate Ops",
                planCode = "ENTERPRISE",
                allowedScopes = "wms,stamp,invoice",
                dailyQuota = 50000
            });
            Assert.Equal(HttpStatusCode.OK, createClientResp.StatusCode);
            var clientJson = await createClientResp.Content.ReadFromJsonAsync<JsonElement>();
            var gateClientId = clientJson.GetProperty("id").GetInt32();
            var gateApiKey = clientJson.GetProperty("apiKey").GetString()!;
            Assert.False(string.IsNullOrWhiteSpace(gateApiKey));

            var invInNo = $"IFIN-E2E-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
            var checkInResp = await client.PostAsJsonAsync("/api/v1/inventory/in", new
            {
                iF_InvInNo = invInNo,
                invCodeIn = "KHO_TONG",
                invInType = "IN_BUY",
                userDeliver = "Tài xế Nguyễn Văn Gate",
                remark = "Check-in cổng kho E2E",
                details = new[]
                {
                    new { productCode = "PRD001", productName = "Lọc dầu chuẩn", qty = 5.0, uPIn = 120000.0, unitCode = "CAI" }
                }
            });
            Assert.Equal(HttpStatusCode.OK, checkInResp.StatusCode);
            var checkInJson = await checkInResp.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(invInNo, checkInJson.GetProperty("ifInvInNo").GetString());

            var checkInDetail = await client.GetAsync($"/api/v1/inventory/in/{invInNo}");
            Assert.Equal(HttpStatusCode.OK, checkInDetail.StatusCode);

            // 3. License Inspection (increase quota & verify via WA_Invoice_license_Get)
            using var mobileClient = factory.CreateClient();
            mobileClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "gk_demo_mobile");
            mobileClient.DefaultRequestHeaders.Add("orgId", "1001");
            mobileClient.DefaultRequestHeaders.Add("networkId", "DEMO");

            const string testMst = "0108887776";
            var incLicResp = await mobileClient.PostAsJsonAsync("/Invoicelicense/WA_Invoice_license_IncreaseQty", new
            {
                GwUserCode = "GW_USER",
                GwPassword = "GW_PASSWORD",
                WAUserCode = "kien",
                Invoice_license = new { MST = testMst, Qty = 250 }
            });
            Assert.Equal(HttpStatusCode.OK, incLicResp.StatusCode);
            var incLicJson = await incLicResp.Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(incLicJson.GetProperty("Success").GetBoolean());

            var inspectLicResp = await mobileClient.PostAsJsonAsync("/Invoicelicense/WA_Invoice_license_Get", new
            {
                GwUserCode = "GW_USER",
                GwPassword = "GW_PASSWORD",
                Invoice_license = new { MST = testMst }
            });
            Assert.Equal(HttpStatusCode.OK, inspectLicResp.StatusCode);
            var inspectLicJson = await inspectLicResp.Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(inspectLicJson.GetProperty("Success").GetBoolean());
            var licList = inspectLicJson.GetProperty("Data").GetProperty("Lst_Invoice_license");
            Assert.True(licList.GetArrayLength() >= 1);
            Assert.Equal(250, licList[0].GetProperty("Qty").GetInt32());

            // 4. QR Verify (fetch seeded stamp from REST API then verify status via QRBrand)
            var stampsList = await client.GetFromJsonAsync<JsonElement>("/api/v1/inbrand/stamps");
            Assert.True(stampsList.GetArrayLength() >= 1);
            var sampleIdNo = stampsList[0].GetProperty("idNo").GetString()!;

            var qrVerifyResp = await mobileClient.PostAsJsonAsync("/QRBrand/WA_Inv_InvVerifiedID_GetStatusQR", new
            {
                GwUserCode = "GW_USER",
                GwPassword = "GW_PASSWORD",
                IDNo = sampleIdNo
            });
            Assert.Equal(HttpStatusCode.OK, qrVerifyResp.StatusCode);
            var qrJson = await qrVerifyResp.Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(qrJson.GetProperty("Success").GetBoolean());
            var qrData = qrJson.GetProperty("Data").GetProperty("Lst_Inv_InvVerifiedID_GetStatusQR");
            Assert.True(qrData.GetArrayLength() >= 1);
            Assert.Equal(sampleIdNo, qrData[0].GetProperty("IDNo").GetString());

            // 5. Violation Hold (place user on blacklist + suspend offending API client)
            var blacklistResp = await mobileClient.PostAsJsonAsync("/MstUserBlackList/WA_Mst_UserBlackList_Save", new
            {
                GwUserCode = "GW_USER",
                GwPassword = "GW_PASSWORD",
                WAUserCode = "security_admin",
                Mst_UserBlackList = new
                {
                    UserCode = "violator_e2e",
                    UserName = "Tài khoản Vi phạm E2E",
                    EMail = "violator@vinacore.vn",
                    FlagActive = "1"
                }
            });
            Assert.Equal(HttpStatusCode.OK, blacklistResp.StatusCode);
            var blJson = await blacklistResp.Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(blJson.GetProperty("Success").GetBoolean());

            // Confirm blacklisted user cannot obtain token
            var blockedLoginResp = await guest.PostAsJsonAsync("/api/v1/gateway/core/Inos_RequestToken", new
            {
                GwUserCode = "GW_USER",
                GwPassword = "GW_PASSWORD",
                UserCode = "violator_e2e",
                Password = "any_password"
            });
            Assert.Equal(HttpStatusCode.OK, blockedLoginResp.StatusCode);
            var blockedLoginJson = await blockedLoginResp.Content.ReadFromJsonAsync<JsonElement>();
            Assert.False(blockedLoginJson.GetProperty("Success").GetBoolean());

            // Suspend gate client for violation hold
            var holdResp = await client.PostAsync($"/api/v1/clients/{gateClientId}/suspend", null);
            Assert.Equal(HttpStatusCode.OK, holdResp.StatusCode);
            var holdJson = await holdResp.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("SUSPENDED", holdJson.GetProperty("status").GetString());
            Assert.False(holdJson.GetProperty("isActive").GetBoolean());

            // 6. Export (GET gateway xlsx/pdf + POST table xlsx/pdf)
            var gwXlsx = await client.GetByteArrayAsync("/api/v1/export/gateway.xlsx");
            Assert.Equal(new byte[] { 0x50, 0x4B, 0x03, 0x04 }, gwXlsx[..4]);

            var gwPdf = await client.GetByteArrayAsync("/api/v1/export/gateway.pdf");
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(gwPdf, 0, 5));

            var tablePayload = new
            {
                title = "Báo cáo Kiểm soát Cổng E2E",
                columns = new[] { "Mã phiếu", "Mã số thuế", "Mã QR", "Trạng thái" },
                rows = new[] { new[] { invInNo, testMst, sampleIdNo, "SUSPENDED" } },
                sheetName = "GateAudit"
            };
            var tblXlsxResp = await client.PostAsJsonAsync("/api/v1/export/table.xlsx", tablePayload);
            Assert.Equal(HttpStatusCode.OK, tblXlsxResp.StatusCode);
            var tblXlsx = await tblXlsxResp.Content.ReadAsByteArrayAsync();
            Assert.Equal(new byte[] { 0x50, 0x4B, 0x03, 0x04 }, tblXlsx[..4]);

            var tblPdfResp = await client.PostAsJsonAsync("/api/v1/export/table.pdf", tablePayload);
            Assert.Equal(HttpStatusCode.OK, tblPdfResp.StatusCode);
            var tblPdf = await tblPdfResp.Content.ReadAsByteArrayAsync();
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(tblPdf, 0, 5));
        }
        finally
        {
            Environment.SetEnvironmentVariable("CONNECTION_STRING", prevConn);
            SqliteConnection.ClearAllPools();
            foreach (var f in new[] { dbPath, dbPath + "-shm", dbPath + "-wal" })
            {
                try { if (File.Exists(f)) File.Delete(f); } catch { /* ignore cleanup lock */ }
            }
        }
    }
}
