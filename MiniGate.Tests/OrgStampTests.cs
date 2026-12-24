using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;
using Xunit;

namespace MiniGate.Tests;

/// <summary>Người gọi tự khai mã tổ chức trong thân yêu cầu thì bản ghi vẫn phải nằm ở tổ chức của phiên.</summary>
public class OrgStampTests
{
    [Fact]
    public async Task OrgId_FromBody_IsIgnored_OnAddAndUpdate()
    {
        using var conn = new SqliteConnection("DataSource=:memory:"); conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        AppDbContext New() => new(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        var other = Guid.NewGuid();
        await using (var db = New())
        {
            await db.Database.EnsureCreatedAsync();
            db.Add(new GwRoute { OrgId = other, Name = "x", Prefix = "x", UpstreamBaseUrl = "http://x" });
            await db.SaveChangesAsync();
        }
        int id;
        await using (var db = New())
        {
            var row = await db.Set<GwRoute>().SingleAsync(); // bộ lọc tổ chức vẫn thấy: đã về đúng phiên
            id = row.Id;
            row.OrgId = other;
            await db.SaveChangesAsync();
        }
        await using (var db = New())
        {
            Assert.Equal(TenantContext.DefaultOrgId, (await db.Set<GwRoute>().AsNoTracking().SingleAsync()).OrgId);
            db.Update(new GwRoute { Id = id, OrgId = other, Name = "x", Prefix = "x", UpstreamBaseUrl = "http://x" }); // đối tượng rời lấy thẳng từ thân yêu cầu
            await db.SaveChangesAsync();
        }
        await using (var db = New())
            Assert.Equal(TenantContext.DefaultOrgId, (await db.Set<GwRoute>().SingleAsync()).OrgId);
    }
}
