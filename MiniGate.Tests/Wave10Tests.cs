using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MiniGate.Controllers;
using MiniGate.Data;
using MiniGate.Models;
using Xunit;

namespace MiniGate.Tests;

/// <summary>
/// Kiểm thử đơn vị Wave 10 (8 controllers, 15 POST actions: SysObject, SysObjectInModules, SysSolution,
/// SysAccess, SysUserInGroup, SysUserLicense, Mst_InvInType, MstSvMstNetwork)
/// + Negative auth/gateway/validation/FK + Redaction + Multi-tenant isolation.
/// </summary>
public class Wave10Tests
{
    private static readonly JsonSerializerOptions PascalOpts = new() { PropertyNamingPolicy = null, PropertyNameCaseInsensitive = true };

    private static (AppDbContext db, IConfiguration cfg, SqliteConnection conn) CreateEnv(Guid? orgId = null, SqliteConnection? existingConn = null)
    {
        var conn = existingConn ?? new SqliteConnection("DataSource=:memory:");
        if (conn.State != System.Data.ConnectionState.Open) conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = orgId ?? TenantContext.DefaultOrgId });
        db.Database.EnsureCreated();
        if (existingConn == null)
            Seeder.SeedAsync(db).GetAwaiter().GetResult();

        var cfg = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Biz_GwUserCode"] = "GW_USER",
            ["Biz_GwPassword"] = "GW_PASSWORD",
            ["MbGAccessToken"] = ""
        }).Build();
        return (db, cfg, conn);
    }

    private static T AttachAuth<T>(T ctrl, string? bearerToken = "Bearer gk_demo_mobile", string orgId = "1001", string netId = "DEMO") where T : Controller
    {
        var ctx = new DefaultHttpContext();
        if (!string.IsNullOrEmpty(bearerToken))
            ctx.Request.Headers["Authorization"] = bearerToken;
        ctx.Request.Headers["orgId"] = orgId;
        ctx.Request.Headers["networkId"] = netId;
        ctrl.ControllerContext = new ControllerContext { HttpContext = ctx };
        return ctrl;
    }

    private static JsonElement ParseResult(IActionResult res)
    {
        var jr = Assert.IsType<JsonResult>(res);
        var json = JsonSerializer.Serialize(jr.Value, jr.SerializerSettings as JsonSerializerOptions ?? PascalOpts);
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.Clone();
    }

    private static string GetSysErrCode(JsonElement el)
        => el.GetProperty("Data").GetProperty("c_K_DT_Sys").GetProperty("Lst_c_K_DT_SysInfo")[0].GetProperty("ErrorCode").GetString() ?? "";

    [Fact]
    public async Task Wave10_HappyPaths_All8Controllers_15Actions_And_Redaction()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        // 1. SysObject (2 actions: Core + RptSv)
        var so = AttachAuth(new SysObjectController(db, cfg));
        var soCore = ParseResult(await so.WA_Sys_Object_Get(new MgRQ_Sys_Object
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", keyword = "Qinvoice"
        }));
        Assert.True(soCore.GetProperty("Success").GetBoolean());
        Assert.Equal(1, soCore.GetProperty("Data").GetProperty("Lst_Sys_Object").GetArrayLength());

        var soRpt = ParseResult(await so.WA_RptSv_Sys_Object_Get(new MgRQ_RptSv_Sys_Object
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD"
        }));
        Assert.True(soRpt.GetProperty("Success").GetBoolean());
        Assert.True(soRpt.GetProperty("Data").GetProperty("Lst_RptSv_Sys_Object").GetArrayLength() >= 2);

        // 2. SysObjectInModules (4 actions: Core Get/Save + RptSv Get/Save)
        var som = AttachAuth(new SysObjectInModulesController(db, cfg));
        var somSave = ParseResult(await som.WA_Sys_ObjectInModules_Save(new MgRQ_Sys_ObjectInModules
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_Modules = new SysModules { ModuleCode = "MOD_INV_CORE" },
            Lst_Sys_ObjectInModules = new List<SysObjectInModules>
            {
                new() { ObjectCode = "MNU_QINVOICE" },
                new() { ObjectCode = "MNU_QCONTRACT" }
            }
        }));
        Assert.True(somSave.GetProperty("Success").GetBoolean());
        Assert.Equal(2, somSave.GetProperty("Data").GetProperty("Lst_Sys_ObjectInModules").GetArrayLength());

        var somGet = ParseResult(await som.WA_Sys_ObjectInModules_Get(new MgRQ_Sys_ObjectInModules
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_Modules = new SysModules { ModuleCode = "MOD_INV_CORE" }
        }));
        Assert.True(somGet.GetProperty("Success").GetBoolean());
        Assert.Equal(2, somGet.GetProperty("Data").GetProperty("Lst_Sys_ObjectInModules").GetArrayLength());

        var somRptSave = ParseResult(await som.WA_RptSv_Sys_ObjectInModules_Save(new MgRQ_Sys_ObjectInModules
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_Modules = new SysModules { ModuleCode = "MOD_RPTSV_CORE" },
            Lst_Sys_ObjectInModules = new List<SysObjectInModules>
            {
                new() { ObjectCode = "RPT_SUMMARY_01" },
                new() { ObjectCode = "RPT_INVOICE_01" }
            }
        }));
        Assert.True(somRptSave.GetProperty("Success").GetBoolean());

        var somRptGet = ParseResult(await som.WA_RptSv_Sys_ObjectInModules_Get(new MgRQ_Sys_ObjectInModules
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_Modules = new SysModules { ModuleCode = "MOD_RPTSV_CORE" }
        }));
        Assert.True(somRptGet.GetProperty("Success").GetBoolean());
        Assert.Equal(2, somRptGet.GetProperty("Data").GetProperty("Lst_Sys_ObjectInModules").GetArrayLength());

        // 3. SysSolution (2 actions: Core + RptSv)
        var sol = AttachAuth(new SysSolutionController(db, cfg));
        var solGet = ParseResult(await sol.WA_Sys_Solution_Get(new MgRQ_Sys_Solution
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_Solution = new SysSolution { SolutionCode = "QINVOICE" }
        }));
        Assert.True(solGet.GetProperty("Success").GetBoolean());
        Assert.Equal(1, solGet.GetProperty("Data").GetProperty("Lst_Sys_Solution").GetArrayLength());
        Assert.True(ParseResult(await sol.WA_RptSv_Sys_Solution_Get(new MgRQ_Sys_Solution
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD"
        })).GetProperty("Success").GetBoolean());

        // 4. SysAccess (2 actions: Save + Get)
        var sa = AttachAuth(new SysAccessController(db, cfg));
        var saSave = ParseResult(await sa.WA_Sys_Access_Save(new MgRQ_Sys_Access
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_Group = new SysGroup { GroupCode = "GRP_ADMIN" },
            Lst_Sys_Access = new List<SysAccess>
            {
                new() { ObjectCode = "MNU_QCONTRACT" },
                new() { ObjectCode = "MNU_QINVOICE" }
            }
        }));
        Assert.True(saSave.GetProperty("Success").GetBoolean());
        Assert.Equal(2, saSave.GetProperty("Data").GetProperty("Lst_Sys_Access").GetArrayLength());

        var saGet = ParseResult(await sa.WA_Sys_Access_Get(new MgRQ_Sys_Access
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_Group = new SysGroup { GroupCode = "GRP_ADMIN" }
        }));
        Assert.True(saGet.GetProperty("Success").GetBoolean());
        Assert.Equal(2, saGet.GetProperty("Data").GetProperty("Lst_Sys_Access").GetArrayLength());
        Assert.Equal("Quản lý hóa đơn Qinvoice", saGet.GetProperty("Data").GetProperty("Lst_Sys_Access")[1].GetProperty("so_ObjectName").GetString());

        // 5. SysUserInGroup (1 action: Save)
        var suig = AttachAuth(new SysUserInGroupController(db, cfg));
        var suigSave = ParseResult(await suig.WA_Sys_UserInGroup_Save(new MgRQ_Sys_UserInGroup
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_Group = new SysGroup { GroupCode = "GRP_ADMIN" },
            Lst_Sys_UserInGroup = new List<SysUserInGroup> { new() { UserCode = "kien" } }
        }));
        Assert.True(suigSave.GetProperty("Success").GetBoolean());
        Assert.Equal("Kien Nguyen", suigSave.GetProperty("Data").GetProperty("Lst_Sys_UserInGroup")[0].GetProperty("su_UserName").GetString());

        // 6. SysUserLicense (1 action: Save + Redaction of UserPasswordEncode/Hash)
        var sul = AttachAuth(new SysUserLicenseController(db, cfg));
        var sulSave = ParseResult(await sul.WA_Sys_UserLicense_Save(new MgRQ_Sys_UserLicense
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            WAUserCode = "kien", WAUserPassword = "SuperSecretPassword!"
        }));
        Assert.True(sulSave.GetProperty("Success").GetBoolean());
        var licRow = sulSave.GetProperty("Data").GetProperty("Lst_Sys_UserLicense")[0];
        Assert.Equal("kien", licRow.GetProperty("UserCode").GetString());
        Assert.False(licRow.TryGetProperty("UserPasswordEncode", out var pe) && !string.IsNullOrEmpty(pe.GetString()));
        Assert.False(licRow.TryGetProperty("UserPasswordHash", out var ph) && !string.IsNullOrEmpty(ph.GetString()));
        var dbLic = await db.SysUserLicenses.AsNoTracking().FirstAsync(x => x.UserCode == "kien");
        Assert.False(string.IsNullOrEmpty(dbLic.UserPasswordHash));

        // 7. Mst_InvInType (1 action: Get -> JsonResultEntry)
        var iit = AttachAuth(new Mst_InvInTypeController(db, cfg));
        var iitGet = ParseResult(await iit.WA_Mst_InvInType_Get(new MgRQ_Mst_InvInType
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD"
        }));
        Assert.True(iitGet.GetProperty("Success").GetBoolean());
        Assert.True(iitGet.GetProperty("Data").GetProperty("Lst_Mst_InvInType").GetArrayLength() >= 3);

        // 8. MstSvMstNetwork (2 actions: GetByMST + Gen)
        var msn = AttachAuth(new MstSvMstNetworkController(db, cfg));
        var msnGet = ParseResult(await msn.WA_MstSv_Mst_Network_GetByMST(new MgRQ_MstSv_Mst_Network
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            MstSv_Mst_Network = new MstSvNetwork { MST = "0101234567" }
        }));
        Assert.True(msnGet.GetProperty("Success").GetBoolean());
        Assert.Equal(1, msnGet.GetProperty("Data").GetProperty("Lst_MstSv_Mst_Network").GetArrayLength());
        Assert.Equal("https://miniwms-iegk.onrender.com", msnGet.GetProperty("Data").GetProperty("c_K_DT_Sys").GetProperty("Lst_c_K_DT_SysInfo")[0].GetProperty("Remark").GetString());

        var msnGen = ParseResult(await msn.WA_MstSv_Mst_Network_Gen(new MgRQ_MstSv_Mst_Network
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            MstSv_Mst_Network = new MstSvNetwork { MST = "0101234567" }
        }));
        Assert.True(msnGen.GetProperty("Success").GetBoolean());
        var nntAfter = await db.MstNNTs.AsNoTracking().FirstAsync(x => x.MST == "0101234567");
        Assert.Equal("FINISH", nntAfter.RegisterStatus);
    }

    [Fact]
    public async Task Wave10_Negative_Auth_Gateway_Validation_FK_And_MultiTenant()
    {
        var orgA = TenantContext.DefaultOrgId;
        var orgB = Guid.NewGuid();
        var (dbA, cfg, conn) = CreateEnv(orgA);
        await using var _ = dbA; await using var __ = conn;

        dbA.SysObjects.Add(new SysObject { ObjectCode = "OBJ_OFF", ObjectName = "Inactive Obj", ServiceCode = "TEST", FlagActive = "0", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        dbA.SysUserAccounts.Add(new SysUserAccount { UserCode = "user_off", UserName = "Inactive User", FlagActive = "0", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        await dbA.SaveChangesAsync();

        // 1. Unauthorized -> Authorize is false
        var noAuthIit = AttachAuth(new Mst_InvInTypeController(dbA, cfg), bearerToken: null);
        var unauth = ParseResult(await noAuthIit.WA_Mst_InvInType_Get(new MgRQ_Mst_InvInType { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        Assert.False(unauth.GetProperty("Success").GetBoolean());
        Assert.Equal("Authorize is false", unauth.GetProperty("Message").GetString());

        var noAuthSa = AttachAuth(new SysAccessController(dbA, cfg), bearerToken: null);
        var unauthSa = ParseResult(await noAuthSa.WA_Sys_Access_Save(new MgRQ_Sys_Access { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        Assert.False(unauthSa.GetProperty("Success").GetBoolean());
        Assert.Equal("Authorize is false", unauthSa.GetProperty("Message").GetString());

        // 2. Gateway Auth Fail -> CmSys_GatewayAuthenticateFailed
        var soA = AttachAuth(new SysObjectController(dbA, cfg));
        var badGw = ParseResult(await soA.WA_Sys_Object_Get(new MgRQ_Sys_Object { GwUserCode = "GW_USER", GwPassword = "WRONG" }));
        Assert.False(badGw.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.CmSys_GatewayAuthenticateFailed, GetSysErrCode(badGw));

        // 3. SysObjectInModules validation (missing module, missing detail list, inactive object)
        var somA = AttachAuth(new SysObjectInModulesController(dbA, cfg));
        var badMod = ParseResult(await somA.WA_Sys_ObjectInModules_Save(new MgRQ_Sys_ObjectInModules
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_Modules = new SysModules { ModuleCode = "MOD_RPTSV_CORE" }, // FlagRptSv=1 cannot save via Core!
            Lst_Sys_ObjectInModules = new()
        }));
        Assert.False(badMod.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Sys_Modules_NotFound, GetSysErrCode(badMod));

        var nullDtl = ParseResult(await somA.WA_Sys_ObjectInModules_Save(new MgRQ_Sys_ObjectInModules
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_Modules = new SysModules { ModuleCode = "MOD_INV_CORE" },
            Lst_Sys_ObjectInModules = null
        }));
        Assert.False(nullDtl.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Sys_ObjectInModules_InputTblDtlNotFound, GetSysErrCode(nullDtl));

        var offObj = ParseResult(await somA.WA_Sys_ObjectInModules_Save(new MgRQ_Sys_ObjectInModules
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_Modules = new SysModules { ModuleCode = "MOD_INV_CORE" },
            Lst_Sys_ObjectInModules = new() { new() { ObjectCode = "OBJ_OFF" } }
        }));
        Assert.False(offObj.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Sys_Object_FlagActiveNotMatched, GetSysErrCode(offObj));

        // 4. SysAccess & SysUserInGroup & SysUserLicense FK validation
        var saA = AttachAuth(new SysAccessController(dbA, cfg));
        var saBadObj = ParseResult(await saA.WA_Sys_Access_Save(new MgRQ_Sys_Access
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_Group = new SysGroup { GroupCode = "GRP_ADMIN" },
            Lst_Sys_Access = new() { new() { ObjectCode = "OBJ_GHOST" } }
        }));
        Assert.False(saBadObj.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Sys_Object_NotFound, GetSysErrCode(saBadObj));

        var suigA = AttachAuth(new SysUserInGroupController(dbA, cfg));
        var suigOffUser = ParseResult(await suigA.WA_Sys_UserInGroup_Save(new MgRQ_Sys_UserInGroup
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_Group = new SysGroup { GroupCode = "GRP_ADMIN" },
            Lst_Sys_UserInGroup = new() { new() { UserCode = "user_off" } }
        }));
        Assert.False(suigOffUser.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Sys_User_FlagActiveNotMatched, GetSysErrCode(suigOffUser));

        var sulA = AttachAuth(new SysUserLicenseController(dbA, cfg));
        var sulGhost = ParseResult(await sulA.WA_Sys_UserLicense_Save(new MgRQ_Sys_UserLicense
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            WAUserCode = "ghost_user"
        }));
        Assert.False(sulGhost.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Sys_User_UserCodeNotFound, GetSysErrCode(sulGhost));

        // 5. MstSvMstNetwork_Gen negative: NNT exists without InosUser -> MstSv_Mst_Network_Gen_InvalidUser
        dbA.MstNNTs.Add(new MstNNT { MST = "0108889999", NNTFullName = "NNT No Inos", FlagActive = "1", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        await dbA.SaveChangesAsync();
        var msnA = AttachAuth(new MstSvMstNetworkController(dbA, cfg));
        var msnNoInos = ParseResult(await msnA.WA_MstSv_Mst_Network_Gen(new MgRQ_MstSv_Mst_Network
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            MstSv_Mst_Network = new MstSvNetwork { MST = "0108889999" }
        }));
        Assert.False(msnNoInos.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.MstSv_Mst_Network_Gen_InvalidUser, GetSysErrCode(msnNoInos));

        // 6. Multi-tenant isolation
        var optB = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        await using var dbB = new AppDbContext(optB, new TenantContext { OrgId = orgB });
        dbB.Orgs.Add(new Org { Id = orgB, Name = "Tenant B", ApiKey = "gate_tenant_b" });
        await dbB.SaveChangesAsync();

        var iitB = AttachAuth(new Mst_InvInTypeController(dbB, cfg));
        var iitBRes = ParseResult(await iitB.WA_Mst_InvInType_Get(new MgRQ_Mst_InvInType { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        Assert.Equal(0, iitBRes.GetProperty("Data").GetProperty("Lst_Mst_InvInType").GetArrayLength());

        var soB = AttachAuth(new SysObjectController(dbB, cfg));
        var soBRes = ParseResult(await soB.WA_Sys_Object_Get(new MgRQ_Sys_Object { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        Assert.Equal(0, soBRes.GetProperty("Data").GetProperty("Lst_Sys_Object").GetArrayLength());
    }

    [Fact]
    public async Task Wave10_AuditFixQueue_All3Items_Regression()
    {
        var orgA = TenantContext.DefaultOrgId;
        var orgB = Guid.NewGuid();
        var (dbA, cfg, conn) = CreateEnv(orgA);
        await using var _ = dbA; await using var __ = conn;

        // 1. MstSvMstNetwork_Gen: Gen lần 2 trên MST đã finish -> NetworkGenFinish; Gen MST mới chưa có MQ -> tự tạo MQ & finish
        var msn = AttachAuth(new MstSvMstNetworkController(dbA, cfg));
        Assert.True(ParseResult(await msn.WA_MstSv_Mst_Network_Gen(new MgRQ_MstSv_Mst_Network
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            MstSv_Mst_Network = new MstSvNetwork { MST = "0101234567" }
        })).GetProperty("Success").GetBoolean());

        var repeatGen = ParseResult(await msn.WA_MstSv_Mst_Network_Gen(new MgRQ_MstSv_Mst_Network
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            MstSv_Mst_Network = new MstSvNetwork { MST = "0101234567" }
        }));
        Assert.False(repeatGen.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.MstSv_Mst_Network_Gen_NetworkGenFinish, GetSysErrCode(repeatGen));

        dbA.MstNNTs.Add(new MstNNT { MST = "0107778889", NNTFullName = "NNT New Gen", OrgID = "ORG_777", FlagActive = "1", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        dbA.MstSvInosUsers.Add(new MstSvInosUser { MST = "0107778889", Email = "newgen@vinacore.vn", Name = "New Gen", FlagActive = "1", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        dbA.MstSvInosOrgs.Add(new MstSvInosOrg { MST = "0107778889", InosOrgId = "ORG_777", Name = "Org New Gen", FlagActive = "1", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        await dbA.SaveChangesAsync();

        var newGen = ParseResult(await msn.WA_MstSv_Mst_Network_Gen(new MgRQ_MstSv_Mst_Network
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            MstSv_Mst_Network = new MstSvNetwork { MST = "0107778889", NetworkID = "NET_777" }
        }));
        Assert.True(newGen.GetProperty("Success").GetBoolean());
        var mqNew = await dbA.MQMstNetworks.AsNoTracking().FirstAsync(x => x.MST == "0107778889");
        Assert.Equal("1", mqNew.FlagActive);
        Assert.Equal("ORG_777", mqNew.OrgID);
        Assert.Equal("SLN_ORG_777", mqNew.OrgIDSln);

        // 2. Anti-wipe & null-list guard cho SysAccess / SysObjectInModules / SysUserInGroup
        var som = AttachAuth(new SysObjectInModulesController(dbA, cfg));
        dbA.SysModules.Add(new SysModules { ModuleCode = "MOD_INV_2", ModuleName = "Module 2", FlagRptSv = "0", FlagActive = "1", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        dbA.SysGroups.Add(new SysGroup { GroupCode = "GRP_OTHER", GroupName = "Other Group", FlagActive = "1", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        await dbA.SaveChangesAsync();

        Assert.True(ParseResult(await som.WA_Sys_ObjectInModules_Save(new MgRQ_Sys_ObjectInModules
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_Modules = new SysModules { ModuleCode = "MOD_INV_2" },
            Lst_Sys_ObjectInModules = new() { new() { ObjectCode = "MNU_QINVOICE" } }
        })).GetProperty("Success").GetBoolean());
        Assert.True(await dbA.SysObjectInModules.AnyAsync(x => x.ModuleCode == "MOD_INV_CORE")); // Không wipe module khác!

        var sa = AttachAuth(new SysAccessController(dbA, cfg));
        Assert.Equal(MgErr.Sys_Access_InputTblDtlNotFound, GetSysErrCode(ParseResult(await sa.WA_Sys_Access_Save(new MgRQ_Sys_Access
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_Group = new SysGroup { GroupCode = "GRP_ADMIN" },
            Lst_Sys_Access = null
        }))));
        Assert.True(ParseResult(await sa.WA_Sys_Access_Save(new MgRQ_Sys_Access
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_Group = new SysGroup { GroupCode = "GRP_OTHER" },
            Lst_Sys_Access = new() { new() { ObjectCode = "MNU_QCONTRACT" } }
        })).GetProperty("Success").GetBoolean());
        Assert.True(await dbA.SysAccesses.AnyAsync(x => x.GroupCode == "GRP_ADMIN")); // Không wipe group khác!

        var suig = AttachAuth(new SysUserInGroupController(dbA, cfg));
        Assert.Equal(MgErr.Sys_UserInGroup_InputTblDtlNotFound, GetSysErrCode(ParseResult(await suig.WA_Sys_UserInGroup_Save(new MgRQ_Sys_UserInGroup
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_Group = new SysGroup { GroupCode = "GRP_ADMIN" },
            Lst_Sys_UserInGroup = null
        }))));

        // 3. WA_RptSv_Sys_ObjectInModules_Get không rò rỉ dữ liệu Core khi tenant chỉ có Core module (chưa có RptSv module)
        var (dbB, _, _) = CreateEnv(orgB, conn);
        await using var _b = dbB;
        dbB.SysModules.Add(new SysModules { ModuleCode = "MOD_B_CORE", ModuleName = "Core B", FlagRptSv = "0", FlagActive = "1", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        dbB.SysObjectInModules.Add(new SysObjectInModules { ModuleCode = "MOD_B_CORE", ObjectCode = "MNU_B_1", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        await dbB.SaveChangesAsync();

        var somB = AttachAuth(new SysObjectInModulesController(dbB, cfg), orgId: orgB.ToString());
        var rptLeakCheck = ParseResult(await somB.WA_RptSv_Sys_ObjectInModules_Get(new MgRQ_Sys_ObjectInModules
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD"
        }));
        Assert.True(rptLeakCheck.GetProperty("Success").GetBoolean());
        Assert.Equal(0, rptLeakCheck.GetProperty("Data").GetProperty("Lst_Sys_ObjectInModules").GetArrayLength());
    }
}
