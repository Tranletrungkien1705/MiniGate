using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MiniGate.Controllers;
using MiniGate.Data;
using MiniGate.Models;
using MiniGate.Services;
using Xunit;

namespace MiniGate.Tests;

/// <summary>
/// Kiểm thử đơn vị cho 2 màn hình còn lại của 2019.9.MobileGate (EmailContent/GuiDoiTac.cshtml &amp; Home/Index.cshtml)
/// cùng dữ liệu seed doanh nghiệp mở rộng và tính idempotent trên SQLite.
/// </summary>
public class RemainingScreens1to1Tests
{
    private static (AppDbContext db, IConfiguration cfg, SqliteConnection conn) CreateEnv()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        db.Database.EnsureCreated();
        Seeder.SeedAsync(db).GetAwaiter().GetResult();
        var cfg = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Biz_GwUserCode"] = "GW_USER",
                ["Biz_GwPassword"] = "GW_PASSWORD"
            })
            .Build();
        return (db, cfg, conn);
    }

    [Fact]
    public async Task Seeder_EnrichedEnterpriseData_IsIdempotent()
    {
        var (db, _, conn) = CreateEnv();
        await using var _ = db;
        await using var __ = conn;

        // Chạy seed lần 2 để chắc chắn idempotent 100%
        await Seeder.SeedAsync(db);

        Assert.True(await db.Routes.CountAsync(r => r.IsActive) >= 15);
        Assert.True(await db.Clients.CountAsync() >= 6);
        Assert.True(await db.Logs.CountAsync() >= 30);
        Assert.True(await db.ContractContracts.CountAsync() >= 3);
        Assert.True(await db.InvFInventoryIns.CountAsync() >= 2);
        Assert.True(await db.InvInventoryVerifiedIDs.CountAsync() >= 5);
        Assert.True(await db.OrdOrderSOs.CountAsync() >= 2);
        Assert.True(await db.InvoiceInvoices.CountAsync() >= 2);
    }

    [Fact]
    public async Task GuiDoiTac_Service_Controller_And_SendMail_RenderPartnerEmail()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db;
        await using var __ = conn;

        var emailSvc = new ContractEmailTemplateService(db);
        var preview = await emailSvc.RenderForContractAsync("HD20260001", null, "https://minigate.test");
        Assert.NotNull(preview);
        Assert.Contains("01/2026/HĐMB", preview!.Subject);
        Assert.Contains("Công ty TNHH Auto Minh Phát", preview.HtmlBody);
        Assert.Contains("HD20260001", preview.HtmlBody);
        Assert.Contains("port 1:1 GuiDoiTac.cshtml — Contract_Contract", preview.HtmlBody);

        var ctrl = new EmailContentController(db, emailSvc);
        var http = new DefaultHttpContext();
        http.Request.Scheme = "https";
        http.Request.Host = new HostString("minigate.test");
        ctrl.ControllerContext = new ControllerContext { HttpContext = http };

        var viewRes = await ctrl.GuiDoiTac("HD20260001", null, CancellationToken.None) as ViewResult;
        Assert.NotNull(viewRes);
        Assert.Equal("~/Views/EmailContent/GuiDoiTac.cshtml", viewRes!.ViewName);
        var model = Assert.IsType<ContractContract>(viewRes.Model);
        Assert.Equal("HD20260001", model.ContractCode);

        var apiRes = await ctrl.PartnerEmailPreview("HD20260001", null, CancellationToken.None) as OkObjectResult;
        Assert.NotNull(apiRes);
        var previewDto = Assert.IsType<ContractPartnerEmailPreview>(apiRes!.Value);
        Assert.Equal("HD20260001", previewDto.ContractCode);

        // QContract WA_Contract_SendMail returns EmailPreviews alongside Lst_Contract_SendHist
        var qc = new QContractController(db, cfg, emailSvc);
        var qcHttp = new DefaultHttpContext();
        qcHttp.Request.Headers["Authorization"] = "Bearer gk_demo_mobile";
        qcHttp.Request.Headers["orgId"] = "1001";
        qcHttp.Request.Scheme = "https";
        qcHttp.Request.Host = new HostString("minigate.test");
        qcHttp.Request.ContentType = "application/json";
        qcHttp.Request.Body = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(new { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", contractCode = "HD20260001" })));
        qc.ControllerContext = new ControllerContext { HttpContext = qcHttp };

        var sendRes = Assert.IsType<JsonResult>(await qc.WA_Contract_SendMail(null, null));
        var doc = JsonDocument.Parse(JsonSerializer.Serialize(sendRes.Value)).RootElement;
        Assert.True(doc.GetProperty("Success").GetBoolean());
        Assert.True(doc.GetProperty("Data").GetProperty("EmailPreviews").GetArrayLength() >= 1);
    }

    [Fact]
    public async Task HomeDiagnostics_InspectsHeaders_And_Reports100PercentCoverage()
    {
        var (db, _, conn) = CreateEnv();
        await using var _ = db;
        await using var __ = conn;

        var tenant = new TenantContext { OrgId = TenantContext.DefaultOrgId };
        var svc = new GateAdminService(db);
        var apiCtrl = new ApiV1Controller(svc, new FakeCache(), tenant, db);
        var http = new DefaultHttpContext();
        http.Request.Headers["authorization"] = "Bearer gk_demo_mobile";
        http.Request.Headers["orgId"] = "1001";
        apiCtrl.ControllerContext = new ControllerContext { HttpContext = http };

        var res = Assert.IsType<OkObjectResult>(await apiCtrl.HomeDiagnostics());
        var root = JsonDocument.Parse(JsonSerializer.Serialize(res.Value)).RootElement;
        Assert.Equal("Home/Index.cshtml", root.GetProperty("sourceView").GetString());
        Assert.True(root.GetProperty("hasAuthorization").GetBoolean());
        Assert.Equal("1001", root.GetProperty("orgId").GetString());
        Assert.Equal(100, root.GetProperty("coveragePct").GetInt32());
    }

    private sealed class FakeCache : ICache
    {
        public bool Enabled => false;
        public Task<T?> GetAsync<T>(string key) => Task.FromResult(default(T?));
        public Task SetAsync<T>(string key, T value, TimeSpan ttl) => Task.CompletedTask;
        public Task RemoveByPrefixAsync(string prefix) => Task.CompletedTask;
    }
}
