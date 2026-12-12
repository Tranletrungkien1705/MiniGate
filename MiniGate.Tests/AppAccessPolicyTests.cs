using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniGate.Controllers;
using MiniGate.Data;
using MiniGate.Models;
using Xunit;

namespace MiniGate.Tests;

/// <summary>
/// Kiểm thử Control Plane phân quyền Ứng dụng &amp; App Switcher tập trung tại MiniGate (AppAccessPolicy).
/// </summary>
public class AppAccessPolicyTests
{
    private static (ServiceProvider sp, AppDbContext db, SqliteConnection conn) CreateHost()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();

        var services = new ServiceCollection();
        services.AddScoped<ITenantContext>(_ => new TenantContext { OrgId = TenantContext.DefaultOrgId });
        services.AddDbContext<AppDbContext>(o => o.UseSqlite(conn));

        var sp = services.BuildServiceProvider();
        using (var scope = sp.CreateScope())
        {
            var seedDb = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Seeder.SeedAsync(seedDb).GetAwaiter().GetResult();
        }

        var db = sp.CreateScope().ServiceProvider.GetRequiredService<AppDbContext>();
        return (sp, db, conn);
    }

    private static AppAccessPolicyController CreateController(AppDbContext db) => new(db)
    {
        ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
    };

    [Fact]
    public async Task Public_EmptyEmailAndRoles_HidesSwitcherAndReturnsEmptyApps()
    {
        var (sp, db, conn) = CreateHost();
        await using var spDisp = sp;
        await using var connDisp = conn;

        var ctrl = CreateController(db);

        var anonOk = Assert.IsType<OkObjectResult>(await ctrl.GetAllowedApps(email: null, roles: null, currentApp: "dropshipopsvn"));
        var anonEval = Assert.IsType<AppAccessEvalResponse>(anonOk.Value);
        Assert.False(anonEval.AllowSwitcher);
        Assert.False(anonEval.AllowedAll);
        Assert.Empty(anonEval.AllowedAppSlugs);
        Assert.Equal("MiniGate", anonEval.GovernedBy);
        Assert.Contains("PUBLIC:public", anonEval.MatchedPolicies);

        // Role chỉ gồm Public / Guest cũng đi theo chính sách PUBLIC
        var guestOk = Assert.IsType<OkObjectResult>(await ctrl.GetAllowedApps(email: "", roles: "Public,Guest", currentApp: "dropshipopsvn"));
        var guestEval = Assert.IsType<AppAccessEvalResponse>(guestOk.Value);
        Assert.False(guestEval.AllowSwitcher);
        Assert.False(guestEval.AllowedAll);
        Assert.Empty(guestEval.AllowedAppSlugs);
    }

    [Theory]
    [InlineData("DropshipPublic")]
    [InlineData("KOC")]
    [InlineData("dropshippublic")]
    public async Task DropshipPublicAndKoc_HideSwitcherAndAllowOnlyDropshipOpsVn(string role)
    {
        var (sp, db, conn) = CreateHost();
        await using var spDisp = sp;
        await using var connDisp = conn;

        var ctrl = CreateController(db);
        var ok = Assert.IsType<OkObjectResult>(await ctrl.GetAllowedApps(email: "koc@partner.vn", roles: role, currentApp: "dropshipopsvn"));
        var res = Assert.IsType<AppAccessEvalResponse>(ok.Value);

        Assert.False(res.AllowSwitcher);
        Assert.False(res.AllowedAll);
        Assert.Equal(new[] { "dropshipopsvn" }, res.AllowedAppSlugs);
        Assert.Equal("MiniGate", res.GovernedBy);
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("SuperAdmin")]
    [InlineData("Manager")]
    public async Task PrivilegedRoles_AllowSwitcherAndAllApps(string role)
    {
        var (sp, db, conn) = CreateHost();
        await using var spDisp = sp;
        await using var connDisp = conn;

        var ctrl = CreateController(db);
        var ok = Assert.IsType<OkObjectResult>(await ctrl.GetAllowedApps(email: "admin@vinacore.vn", roles: role, currentApp: "minigate"));
        var res = Assert.IsType<AppAccessEvalResponse>(ok.Value);

        Assert.True(res.AllowSwitcher);
        Assert.True(res.AllowedAll);
        Assert.Equal("MiniGate", res.GovernedBy);
    }

    [Fact]
    public async Task StaffRole_AllowsSwitcherWithScopedApps()
    {
        var (sp, db, conn) = CreateHost();
        await using var spDisp = sp;
        await using var connDisp = conn;

        var ctrl = CreateController(db);
        var ok = Assert.IsType<OkObjectResult>(await ctrl.GetAllowedApps(email: "staff@vinacore.vn", roles: "Staff", currentApp: "miniwms"));
        var res = Assert.IsType<AppAccessEvalResponse>(ok.Value);

        Assert.True(res.AllowSwitcher);
        Assert.False(res.AllowedAll);
        Assert.Contains("dropshipopsvn", res.AllowedAppSlugs);
        Assert.Contains("miniwms", res.AllowedAppSlugs);
        Assert.Contains("qinvoice", res.AllowedAppSlugs);
        Assert.Equal(9, res.AllowedAppSlugs.Length);
    }

    [Fact]
    public async Task CustomUserPolicy_OverridesRoleDefaults()
    {
        var (sp, db, conn) = CreateHost();
        await using var spDisp = sp;
        await using var connDisp = conn;

        var ctrl = CreateController(db);

        // Tạo chính sách USER riêng cho custom@vinacore.vn (chỉ cho 2 app dù mang role Admin)
        var created = Assert.IsType<OkObjectResult>(await ctrl.CreatePolicy(new AppAccessPolicyRequest
        {
            PrincipalType = "USER",
            PrincipalKey = "custom@vinacore.vn",
            DisplayName = "Custom Override User",
            AllowedAppsCsv = "dropshipopsvn,miniwms",
            AllowCrossAppSwitcher = true,
            IsActive = true,
            Note = "Giới hạn riêng cho tài khoản custom"
        }));
        var policy = Assert.IsType<AppAccessPolicy>(created.Value);
        Assert.True(policy.Id > 0);

        // Kiểm tra USER policy ghi đè role Admin (case-insensitive theo email)
        var evalOk = Assert.IsType<OkObjectResult>(await ctrl.GetAllowedApps(
            email: "CUSTOM@VINACORE.VN",
            roles: "Admin,SuperAdmin",
            currentApp: "dropshipopsvn"));
        var res = Assert.IsType<AppAccessEvalResponse>(evalOk.Value);

        Assert.True(res.AllowSwitcher);
        Assert.False(res.AllowedAll);
        Assert.Equal(new[] { "dropshipopsvn", "miniwms" }, res.AllowedAppSlugs);
        Assert.Contains("USER:custom@vinacore.vn", res.MatchedPolicies);
    }

    [Fact]
    public async Task Crud_CreateUpdateDelete_WorksCleanly()
    {
        var (sp, db, conn) = CreateHost();
        await using var spDisp = sp;
        await using var connDisp = conn;

        var ctrl = CreateController(db);

        // List mặc định phải có đủ 9 policy seeded
        var listRes = Assert.IsType<OkObjectResult>(await ctrl.ListPolicies());
        var seeded = Assert.IsAssignableFrom<List<AppAccessPolicy>>(listRes.Value);
        Assert.Equal(9, seeded.Count);

        // Create
        var createRes = Assert.IsType<OkObjectResult>(await ctrl.CreatePolicy(new AppAccessPolicyRequest
        {
            PrincipalType = "ROLE",
            PrincipalKey = "Auditor",
            DisplayName = "Kiểm toán viên",
            AllowedAppsCsv = "qinvoice,minigate",
            AllowCrossAppSwitcher = true,
            IsActive = true,
            Note = "Chỉ xem báo cáo hóa đơn và gateway"
        }));
        var created = Assert.IsType<AppAccessPolicy>(createRes.Value);
        Assert.Equal("ROLE", created.PrincipalType);
        Assert.Equal("Auditor", created.PrincipalKey);

        // Duplicate key -> Conflict 409
        var dupRes = await ctrl.CreatePolicy(new AppAccessPolicyRequest
        {
            PrincipalType = "ROLE",
            PrincipalKey = "auditor",
            AllowedAppsCsv = "minigate"
        });
        Assert.IsType<ConflictObjectResult>(dupRes);

        // Update
        var updateRes = Assert.IsType<OkObjectResult>(await ctrl.UpdatePolicy(created.Id, new AppAccessPolicyRequest
        {
            PrincipalType = "ROLE",
            PrincipalKey = "Auditor",
            DisplayName = "Kiểm toán nội bộ",
            AllowedAppsCsv = "qinvoice,minigate,minireconcile",
            AllowCrossAppSwitcher = false,
            IsActive = true,
            Note = "Đã khóa switcher"
        }));
        var updated = Assert.IsType<AppAccessPolicy>(updateRes.Value);
        Assert.False(updated.AllowCrossAppSwitcher);
        Assert.Equal("qinvoice,minigate,minireconcile", updated.AllowedAppsCsv);

        // Delete
        var delRes = Assert.IsType<OkObjectResult>(await ctrl.DeletePolicy(created.Id));
        Assert.NotNull(delRes.Value);
        Assert.Null(await db.AppAccessPolicies.FindAsync(created.Id));
    }
}
