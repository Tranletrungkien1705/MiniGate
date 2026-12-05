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
/// Kiểm thử đơn vị Wave 11 (8 controllers, 15 POST actions: iNOSMstBizField, iNOSMstBizSize, iNOSMstBizType,
/// MstSvOrgInNetwork, RptSvMapDealerDiscount, RptSvSysGroup, RptSvSysAccess, RptSvSysUserInGroup)
/// + Negative auth/gateway/validation/FK/transaction-rollback + Anti-wipe + Multi-tenant isolation.
/// </summary>
public class Wave11Tests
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
    public async Task Wave11_HappyPaths_All8Controllers_15Actions()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        // 1. iNOSMstBizField (2 actions: Core + RptSv)
        var bf = AttachAuth(new iNOSMstBizFieldController(db, cfg));
        var bfCore = ParseResult(await bf.WA_iNOS_Mst_BizField_Get(new MgRQ_iNOS_Mst_BizField
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", keyword = "CNTT"
        }));
        Assert.True(bfCore.GetProperty("Success").GetBoolean());
        Assert.Equal(1, bfCore.GetProperty("Data").GetProperty("Lst_iNOS_Mst_BizField").GetArrayLength());

        var bfRpt = ParseResult(await bf.WA_RptSv_iNOS_Mst_BizField_Get(new MgRQ_iNOS_Mst_BizField
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD"
        }));
        Assert.True(bfRpt.GetProperty("Success").GetBoolean());
        Assert.True(bfRpt.GetProperty("Data").GetProperty("Lst_iNOS_Mst_BizField").GetArrayLength() >= 1);

        // 2. iNOSMstBizSize (2 actions: Core + RptSv)
        var bs = AttachAuth(new iNOSMstBizSizeController(db, cfg));
        var bsCore = ParseResult(await bs.WA_iNOS_Mst_BizSize_Get(new MgRQ_iNOS_Mst_BizSize
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            iNOS_Mst_BizSize = new InosMstBizSize { BizSizeCode = "MEDIUM" }
        }));
        Assert.True(bsCore.GetProperty("Success").GetBoolean());
        Assert.Equal(1, bsCore.GetProperty("Data").GetProperty("Lst_iNOS_Mst_BizSize").GetArrayLength());

        var bsRpt = ParseResult(await bs.WA_RptSv_iNOS_Mst_BizSize_Get(new MgRQ_iNOS_Mst_BizSize
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD"
        }));
        Assert.True(bsRpt.GetProperty("Success").GetBoolean());
        Assert.Equal(4, bsRpt.GetProperty("Data").GetProperty("Lst_iNOS_Mst_BizSize").GetArrayLength());

        // 3. iNOSMstBizType (2 actions: Core + RptSv)
        var bt = AttachAuth(new iNOSMstBizTypeController(db, cfg));
        var btCore = ParseResult(await bt.WA_iNOS_Mst_BizType_Get(new MgRQ_iNOS_Mst_BizType
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            iNOS_Mst_BizType = new InosMstBizType { BizType = "TNHH" }
        }));
        Assert.True(btCore.GetProperty("Success").GetBoolean());
        Assert.Equal(1, btCore.GetProperty("Data").GetProperty("Lst_iNOS_Mst_BizType").GetArrayLength());

        var btRpt = ParseResult(await bt.WA_RptSv_iNOS_Mst_BizType_Get(new MgRQ_iNOS_Mst_BizType
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD"
        }));
        Assert.True(btRpt.GetProperty("Success").GetBoolean());
        Assert.Equal(4, btRpt.GetProperty("Data").GetProperty("Lst_iNOS_Mst_BizType").GetArrayLength());

        // 4. MstSvOrgInNetwork (1 action: Create)
        var oin = AttachAuth(new MstSvOrgInNetworkController(db, cfg));
        var oinCreate = ParseResult(await oin.WA_MstSv_OrgInNetwork_Create(new MgRQ_MstSv_OrgInNetwork
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", NetworkID = "DEMO",
            MstSv_OrgInNetwork = new MstSvOrgInNetwork
            {
                NetworkID = "DEMO", OrgParent = "1001", OrgID = "1002", MST = "0102223334"
            }
        }));
        Assert.True(oinCreate.GetProperty("Success").GetBoolean());
        var createdOin = oinCreate.GetProperty("Data").GetProperty("Lst_MstSv_OrgInNetwork")[0];
        Assert.Equal("1002", createdOin.GetProperty("OrgID").GetString());
        Assert.Equal("SLN_1001", createdOin.GetProperty("OrgIDSln").GetString());
        Assert.Equal("1", createdOin.GetProperty("FlagActive").GetString());

        // 5. RptSvMapDealerDiscount (1 action: Get)
        var mdd = AttachAuth(new RptSvMapDealerDiscountController(db, cfg));
        var mddGet = ParseResult(await mdd.WA_RptSv_Map_DealerDiscount_Get(new MgRQ_Map_DealerDiscount
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Map_DealerDiscount = new MapDealerDiscount { DLCode = "DL_HN_01" }
        }));
        Assert.True(mddGet.GetProperty("Success").GetBoolean());
        Assert.Equal(1, mddGet.GetProperty("Data").GetProperty("Lst_Map_DealerDiscount").GetArrayLength());

        // 6. RptSvSysGroup (4 actions: Create, Get, Update with anti-wipe Ft_Cols_Upd, Delete)
        var rsg = AttachAuth(new RptSvSysGroupController(db, cfg));
        var rsgCreate = ParseResult(await rsg.WA_RptSv_Sys_Group_Create(new MgRQ_RptSv_Sys_Group
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            RptSv_Sys_Group = new RptSvSysGroup { GroupCode = "RPT_VIEWER", GroupName = "Nhóm xem báo cáo" }
        }));
        Assert.True(rsgCreate.GetProperty("Success").GetBoolean());

        var rsgGet = ParseResult(await rsg.WA_RptSv_Sys_Group_Get(new MgRQ_RptSv_Sys_Group
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Rt_Cols_RptSv_Sys_UserInGroup = "GroupCode,UserCode",
            RptSv_Sys_Group = new RptSvSysGroup { GroupCode = "RPT_ADMIN" }
        }));
        Assert.True(rsgGet.GetProperty("Success").GetBoolean());
        Assert.Equal(1, rsgGet.GetProperty("Data").GetProperty("Lst_RptSv_Sys_Group").GetArrayLength());
        Assert.Equal(1, rsgGet.GetProperty("Data").GetProperty("Lst_RptSv_Sys_UserInGroup").GetArrayLength());

        var rsgUpd = ParseResult(await rsg.WA_RptSv_Sys_Group_Update(new MgRQ_RptSv_Sys_Group
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Ft_Cols_Upd = "RptSv_Sys_Group.FlagActive",
            RptSv_Sys_Group = new RptSvSysGroup { GroupCode = "RPT_VIEWER", GroupName = "", FlagActive = "0" }
        }));
        Assert.True(rsgUpd.GetProperty("Success").GetBoolean());
        var updGroup = rsgUpd.GetProperty("Data").GetProperty("Lst_RptSv_Sys_Group")[0];
        Assert.Equal("Nhóm xem báo cáo", updGroup.GetProperty("GroupName").GetString());
        Assert.Equal("0", updGroup.GetProperty("FlagActive").GetString());

        var rsgGetInactive = ParseResult(await rsg.WA_RptSv_Sys_Group_Get(new MgRQ_RptSv_Sys_Group
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            RptSv_Sys_Group = new RptSvSysGroup { GroupCode = "RPT_VIEWER" }
        }));
        Assert.True(rsgGetInactive.GetProperty("Success").GetBoolean());
        Assert.Equal(1, rsgGetInactive.GetProperty("Data").GetProperty("Lst_RptSv_Sys_Group").GetArrayLength());
        Assert.Equal("0", rsgGetInactive.GetProperty("Data").GetProperty("Lst_RptSv_Sys_Group")[0].GetProperty("FlagActive").GetString());

        // 7. RptSvSysAccess (2 actions: Save + Get)
        var rsa = AttachAuth(new RptSvSysAccessController(db, cfg));
        var rsaSave = ParseResult(await rsa.WA_RptSv_Sys_Access_Save(new MgRQ_RptSv_Sys_Access
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            RptSv_Sys_Group = new RptSvSysGroup { GroupCode = "RPT_VIEWER" },
            Lst_RptSv_Sys_Access = new List<RptSvSysAccess>
            {
                new() { ObjectCode = "RPT_SUMMARY_01" },
                new() { ObjectCode = "RPT_INVOICE_01" }
            }
        }));
        Assert.True(rsaSave.GetProperty("Success").GetBoolean());
        Assert.Equal(2, rsaSave.GetProperty("Data").GetProperty("Lst_RptSv_Sys_Access").GetArrayLength());

        var rsaGet = ParseResult(await rsa.WA_RptSv_Sys_Access_Get(new MgRQ_RptSv_Sys_Access
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            RptSv_Sys_Group = new RptSvSysGroup { GroupCode = "RPT_VIEWER" }
        }));
        Assert.True(rsaGet.GetProperty("Success").GetBoolean());
        Assert.Equal(2, rsaGet.GetProperty("Data").GetProperty("Lst_RptSv_Sys_Access").GetArrayLength());
        Assert.Equal("Báo cáo bảng kê hóa đơn", rsaGet.GetProperty("Data").GetProperty("Lst_RptSv_Sys_Access")[0].GetProperty("so_ObjectName").GetString());

        // 8. RptSvSysUserInGroup (1 action: Save)
        var rsuig = AttachAuth(new RptSvSysUserInGroupController(db, cfg));
        var rsuigSave = ParseResult(await rsuig.WA_RptSv_Sys_UserInGroup_Save(new MgRQ_RptSv_Sys_UserInGroup
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            RptSv_Sys_Group = new RptSvSysGroup { GroupCode = "RPT_VIEWER" },
            Lst_RptSv_Sys_UserInGroup = new List<RptSvSysUserInGroup> { new() { UserCode = "rptadmin" } }
        }));
        Assert.True(rsuigSave.GetProperty("Success").GetBoolean());
        Assert.Equal("Quản trị ReportServer", rsuigSave.GetProperty("Data").GetProperty("Lst_RptSv_Sys_UserInGroup")[0].GetProperty("su_UserName").GetString());

        // Delete RPT_VIEWER cascades UserInGroup & Access
        var rsgDel = ParseResult(await rsg.WA_RptSv_Sys_Group_Delete(new MgRQ_RptSv_Sys_Group
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            RptSv_Sys_Group = new RptSvSysGroup { GroupCode = "RPT_VIEWER" }
        }));
        Assert.True(rsgDel.GetProperty("Success").GetBoolean());
        Assert.Equal(0, await db.RptSvSysAccesses.CountAsync(x => x.GroupCode == "RPT_VIEWER"));
        Assert.Equal(0, await db.RptSvSysUserInGroups.CountAsync(x => x.GroupCode == "RPT_VIEWER"));
    }

    [Fact]
    public async Task Wave11_Negative_Auth_Gateway_Validation_FK_Rollback_And_MultiTenant()
    {
        var orgA = TenantContext.DefaultOrgId;
        var orgB = Guid.NewGuid();
        var (dbA, cfg, conn) = CreateEnv(orgA);
        await using var _ = dbA; await using var __ = conn;

        dbA.RptSvSysObjects.Add(new RptSvSysObject { ObjectCode = "RPT_OFF", ObjectName = "Inactive RptObj", ServiceCode = "RPTSV", FlagActive = "0", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        dbA.RptSvSysUsers.Add(new RptSvSysUser { UserCode = "rpt_off", UserName = "Inactive RptUser", FlagActive = "0", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        await dbA.SaveChangesAsync();

        // 1. Unauthorized -> Authorize is false
        var noAuthOin = AttachAuth(new MstSvOrgInNetworkController(dbA, cfg), bearerToken: null);
        var unauthOin = ParseResult(await noAuthOin.WA_MstSv_OrgInNetwork_Create(new MgRQ_MstSv_OrgInNetwork { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        Assert.False(unauthOin.GetProperty("Success").GetBoolean());
        Assert.Equal("Authorize is false", unauthOin.GetProperty("Message").GetString());

        var noAuthRsg = AttachAuth(new RptSvSysGroupController(dbA, cfg), bearerToken: null);
        var unauthRsg = ParseResult(await noAuthRsg.WA_RptSv_Sys_Group_Create(new MgRQ_RptSv_Sys_Group { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        Assert.False(unauthRsg.GetProperty("Success").GetBoolean());
        Assert.Equal("Authorize is false", unauthRsg.GetProperty("Message").GetString());

        // 2. Gateway Auth Fail -> CmSys_GatewayAuthenticateFailed
        var bs = AttachAuth(new iNOSMstBizSizeController(dbA, cfg));
        var badGw = ParseResult(await bs.WA_iNOS_Mst_BizSize_Get(new MgRQ_iNOS_Mst_BizSize { GwUserCode = "GW_USER", GwPassword = "WRONG" }));
        Assert.False(badGw.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.CmSys_GatewayAuthenticateFailed, GetSysErrCode(badGw));

        // 3. MstSvOrgInNetwork validation & duplicate
        var oin = AttachAuth(new MstSvOrgInNetworkController(dbA, cfg));
        var badParent = ParseResult(await oin.WA_MstSv_OrgInNetwork_Create(new MgRQ_MstSv_OrgInNetwork
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            MstSv_OrgInNetwork = new MstSvOrgInNetwork { NetworkID = "DEMO", OrgParent = "NO_PARENT", OrgID = "2001", MST = "0101" }
        }));
        Assert.Equal(MgErr.MstSv_OrgInNetwork_NotFound, GetSysErrCode(badParent));

        var dupOin = ParseResult(await oin.WA_MstSv_OrgInNetwork_Create(new MgRQ_MstSv_OrgInNetwork
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            MstSv_OrgInNetwork = new MstSvOrgInNetwork { NetworkID = "DEMO", OrgParent = "1001", OrgID = "1001", MST = "0101234567" }
        }));
        Assert.Equal(MgErr.MstSv_OrgInNetwork_Exist, GetSysErrCode(dupOin));

        // 4. RptSvSysAccess FK + rollback preserves seeded RPT_ADMIN access
        var rsa = AttachAuth(new RptSvSysAccessController(dbA, cfg));
        var badObj = ParseResult(await rsa.WA_RptSv_Sys_Access_Save(new MgRQ_RptSv_Sys_Access
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            RptSv_Sys_Group = new RptSvSysGroup { GroupCode = "RPT_ADMIN" },
            Lst_RptSv_Sys_Access = new List<RptSvSysAccess> { new() { ObjectCode = "RPT_OFF" } }
        }));
        Assert.Equal(MgErr.RptSv_Sys_Object_FlagActiveNotMatched, GetSysErrCode(badObj));
        Assert.Equal(1, await dbA.RptSvSysAccesses.CountAsync(x => x.GroupCode == "RPT_ADMIN"));

        // 5. RptSvSysUserInGroup FK + rollback preserves seeded RPT_ADMIN user
        var rsuig = AttachAuth(new RptSvSysUserInGroupController(dbA, cfg));
        var badUser = ParseResult(await rsuig.WA_RptSv_Sys_UserInGroup_Save(new MgRQ_RptSv_Sys_UserInGroup
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            RptSv_Sys_Group = new RptSvSysGroup { GroupCode = "RPT_ADMIN" },
            Lst_RptSv_Sys_UserInGroup = new List<RptSvSysUserInGroup> { new() { UserCode = "rpt_off" } }
        }));
        Assert.Equal(MgErr.RptSv_Sys_User_FlagActiveNotMatched, GetSysErrCode(badUser));
        Assert.Equal(1, await dbA.RptSvSysUserInGroups.CountAsync(x => x.GroupCode == "RPT_ADMIN"));

        // 6. RptSvSysGroup duplicate & validation
        var rsg = AttachAuth(new RptSvSysGroupController(dbA, cfg));
        var dupGrp = ParseResult(await rsg.WA_RptSv_Sys_Group_Create(new MgRQ_RptSv_Sys_Group
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            RptSv_Sys_Group = new RptSvSysGroup { GroupCode = "RPT_ADMIN", GroupName = "Dup" }
        }));
        Assert.Equal(MgErr.RptSv_Sys_Group_Exist, GetSysErrCode(dupGrp));

        // 7. Multi-tenant isolation
        var (dbB, _, _) = CreateEnv(orgB, conn);
        await using var _b = dbB;
        var bsB = AttachAuth(new iNOSMstBizSizeController(dbB, cfg), orgId: orgB.ToString());
        var resB = ParseResult(await bsB.WA_iNOS_Mst_BizSize_Get(new MgRQ_iNOS_Mst_BizSize
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD"
        }));
        Assert.True(resB.GetProperty("Success").GetBoolean());
        Assert.Equal(0, resB.GetProperty("Data").GetProperty("Lst_iNOS_Mst_BizSize").GetArrayLength());
    }
}
