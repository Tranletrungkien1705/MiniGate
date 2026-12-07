using ClosedXML.Excel;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniGate.Controllers;
using MiniGate.Data;
using MiniGate.Models;
using MiniGate.Services;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace MiniGate.Tests;

public class ExportServiceTests
{
    private static (AppDbContext db, GatewayExportService svc, SqliteConnection conn) CreateFixture()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var tenant = new TenantContext { OrgId = TenantContext.DefaultOrgId };
        var db = new AppDbContext(opt, tenant);
        db.Database.EnsureCreated();

        db.Orgs.Add(new Org { Id = TenantContext.DefaultOrgId, Name = "Demo Gate", ApiKey = "demo-gate-secret-1234" });
        db.Routes.Add(new GwRoute { OrgId = TenantContext.DefaultOrgId, Name = "Product Center", Prefix = "pim", UpstreamBaseUrl = "https://minipim.onrender.com", RequireAuth = true, IsActive = true, TimeoutSeconds = 30 });
        db.Clients.Add(new ApiClient { OrgId = TenantContext.DefaultOrgId, Name = "Mobile App", ApiKey = "gk_super_secret_key_9876", RateLimitPerMin = 120, IsActive = true });
        db.Logs.Add(new RequestLog { OrgId = TenantContext.DefaultOrgId, RouteName = "Product Center", Method = "GET", Path = "/gw/pim/items", StatusCode = 200, LatencyMs = 45, At = DateTime.Now });
        db.SaveChanges();

        return (db, new GatewayExportService(db, tenant), conn);
    }

    [Fact]
    public async Task ExportExcel_ProducesValidXlsx_AndMasksApiKeys()
    {
        var (db, svc, conn) = CreateFixture();
        using (conn)
        {
            await using (db)
            {
                var bytes = await svc.ExportExcelAsync();
                Assert.True(bytes.Length > 4);
                Assert.Equal((byte)'P', bytes[0]);
                Assert.Equal((byte)'K', bytes[1]);
                Assert.Equal(0x03, bytes[2]);
                Assert.Equal(0x04, bytes[3]);

                using var ms = new MemoryStream(bytes);
                using var wb = new XLWorkbook(ms);
                Assert.True(wb.Worksheets.Count >= 3);

                var clientsWs = wb.Worksheet("API Clients");
                var maskedVal = clientsWs.Cell(2, 3).GetString();
                Assert.Contains("****", maskedVal);
                Assert.DoesNotContain("gk_super_secret_key_9876", maskedVal);
            }
        }
    }

    [Fact]
    public async Task ExportPdf_ProducesValidPdfHeader_ViaController()
    {
        var (db, svc, conn) = CreateFixture();
        using (conn)
        {
            await using (db)
            {
                var ctrl = new ExportController(svc);
                var result = await ctrl.ExportPdf(CancellationToken.None) as FileContentResult;
                Assert.NotNull(result);
                Assert.Equal("application/pdf", result!.ContentType);
                var bytes = result.FileContents;
                Assert.True(bytes.Length > 100);
                var header = System.Text.Encoding.ASCII.GetString(bytes, 0, 5);
                Assert.Equal("%PDF-", header);
            }
        }
    }
}
