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
/// Kiểm thử đơn vị Wave 9 (8 controllers, 30 POST actions: MstNNT, MstGovIDType, MstInvoiceType, MstPaymentMethods, MstVATRate, MstInvoiceNNTType, MstUserBlackList, SysGroup)
/// + Negative auth/validation/not-found/duplicate + Anti-wipe + Redaction + Multi-tenant + 5 Regression tests AUDIT FIX QUEUE W8.
/// </summary>
public class Wave9Tests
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
    public async Task Wave9_HappyPaths_All8Controllers_30Actions_And_Redaction()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        // 1. MstNNT (16 POST actions)
        var nnt = AttachAuth(new MstNNTController(db, cfg));
        Assert.True(ParseResult(await nnt.WA_Mst_NNT_Create(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT
            {
                MST = "0109990001", MSTParent = "0101234567", NNTFullName = "Chi nhánh Hà Nội W9",
                ProvinceCode = "01", DistrictCode = "001", ContactEmail = "w9@vinacore.vn",
                UserPassword = "SecretPassword123!", CTSPwd = "CaSecret999!"
            }
        })).GetProperty("Success").GetBoolean());

        var nntGet = ParseResult(await nnt.WA_Mst_NNT_Get(new MgRQ_Mst_NNT { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", MST = "0109990001" }));
        var nntRow = nntGet.GetProperty("Data").GetProperty("Lst_Mst_NNT")[0];
        Assert.Equal("0101234567.0109990001", nntRow.GetProperty("MSTBUCode").GetString());
        Assert.Equal("", nntRow.GetProperty("UserPassword").GetString());
        Assert.Equal("", nntRow.GetProperty("CTSPwd").GetString());

        Assert.True(ParseResult(await nnt.WA_Mst_NNT_Registry(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0109990002", NNTFullName = "DN Đăng ký Mới" }
        })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await nnt.WA_Mst_NNT_UpdateRegisterStatus(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0109990002", RegisterStatus = "APPROVED", Remark = "Đã duyệt" }
        })).GetProperty("Success").GetBoolean());

        var calc = ParseResult(await nnt.WA_RptSv_Mst_NNT_Calc(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0109990002", QtyLicense = 4, PackageCode = "PKG_PRO" }
        }));
        Assert.True(calc.GetProperty("Success").GetBoolean());
        Assert.Equal(2_000_000d, calc.GetProperty("Data").GetProperty("Inos_LicOrder").GetProperty("TotalCost").GetDouble());

        Assert.True(ParseResult(await nnt.WA_RptSv_Mst_NNT_CalcByUserExist(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0109990002", QtyLicense = 2 }
        })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await nnt.WA_RptSv_Mst_NNT_Add(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0109990003", NNTFullName = "DN RptSv Add" }
        })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await nnt.WA_RptSv_Mst_NNT_AddByUserExist(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0109990004", NNTFullName = "DN AddByUserExist" }
        })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await nnt.WA_Mst_NNT_MSTChild_Registry(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", WAUserCode = "kien",
            Mst_NNT = new MstNNT { MST = "0109990005", NNTFullName = "Child MST" }
        })).GetProperty("Success").GetBoolean());
        Assert.Equal("0101234567", (await db.MstNNTs.AsNoTracking().FirstAsync(x => x.MST == "0109990005")).MSTParent);
        Assert.True(ParseResult(await nnt.WA_RptSv_Mst_NNT_CreateForNetwork(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0109990006", NNTFullName = "DN CreateForNetwork", OrgID = "ORG_NET_W9" }
        })).GetProperty("Success").GetBoolean());
        Assert.True(await db.MstSvOrgInNetworks.AnyAsync(x => x.OrgID == "ORG_NET_W9"));

        Assert.True(ParseResult(await nnt.WA_Mst_NNT_Update(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0109990001", NNTFullName = "Chi nhánh Hà Nội W9 Updated" }
        })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await nnt.WA_RptSv_Mst_NNT_Update(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0109990002", Remark = "RptSv Updated" }
        })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await nnt.WA_RptSv_Mst_NNT_UpdateRegisterStatus(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0109990005", RegisterStatus = "APPROVED" }
        })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await nnt.WA_Mst_NNT_CreateForNetwork(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0109990007", NNTFullName = "DN Net Core", OrgID = "ORG_NET_W9_2" }
        })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await nnt.WA_Mst_NNT_Registry(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0109990008", NNTFullName = "DN Pending Core Del" }
        })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await nnt.WA_Mst_NNT_Registry(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0109990009", NNTFullName = "DN Pending RptSv Del" }
        })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await nnt.WA_Mst_NNT_Delete(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0109990008" }
        })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await nnt.WA_RptSv_Mst_NNT_Delete(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0109990009" }
        })).GetProperty("Success").GetBoolean());

        // 2. MstGovIDType (2 actions)
        var govId = AttachAuth(new MstGovIDTypeController(db, cfg));
        Assert.True(ParseResult(await govId.WA_Mst_GovIDType_Get(new MgRQ_Mst_GovIDType { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await govId.WA_RptSv_Mst_GovIDType_Get(new MgRQ_Mst_GovIDType { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" })).GetProperty("Success").GetBoolean());

        // 3. MstInvoiceType (2 actions)
        var invType = AttachAuth(new MstInvoiceTypeController(db, cfg));
        Assert.True(ParseResult(await invType.WA_Mst_InvoiceType_Get(new MgRQ_Mst_InvoiceType { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await invType.WA_RptSv_Mst_InvoiceType_Get(new MgRQ_Mst_InvoiceType { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" })).GetProperty("Success").GetBoolean());

        // 4. MstPaymentMethods (2 actions)
        var pm = AttachAuth(new MstPaymentMethodsController(db, cfg));
        var pmGet = ParseResult(await pm.WA_Mst_PaymentMethods_Get(new MgRQ_Mst_PaymentMethods { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        Assert.True(pmGet.GetProperty("Success").GetBoolean());
        Assert.True(pmGet.GetProperty("Data").GetProperty("Lst_Mst_PaymentMethods").GetArrayLength() >= 3);
        Assert.True(ParseResult(await pm.WA_RptSv_Mst_PaymentMethods_Get(new MgRQ_Mst_PaymentMethods { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" })).GetProperty("Success").GetBoolean());

        // 5. MstVATRate (2 actions)
        var vat = AttachAuth(new MstVATRateController(db, cfg));
        var vatGet = ParseResult(await vat.WA_Mst_VATRate_Get(new MgRQ_Mst_VATRate { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        Assert.True(vatGet.GetProperty("Success").GetBoolean());
        Assert.True(vatGet.GetProperty("Data").GetProperty("Lst_Mst_VATRate").GetArrayLength() >= 5);
        Assert.True(ParseResult(await vat.WA_RptSv_Mst_VATRate_Get(new MgRQ_Mst_VATRate { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" })).GetProperty("Success").GetBoolean());

        // 6. MstInvoiceNNTType (1 action)
        var invNnt = AttachAuth(new MstInvoiceNNTTypeController(db, cfg));
        var invNntGet = ParseResult(await invNnt.WA_Mst_InvoiceNNTType_Get(new MgRQ_Mst_InvoiceNNTType { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        Assert.True(invNntGet.GetProperty("Success").GetBoolean());
        Assert.True(invNntGet.GetProperty("Data").GetProperty("Lst_Mst_InvoiceNNTType").GetArrayLength() >= 3);

        // 7. MstUserBlackList (1 action: Save + Delete + Redact)
        var ubl = AttachAuth(new MstUserBlackListController(db, cfg));
        var ublSave = ParseResult(await ubl.WA_Mst_UserBlackList_Save(new MgRQ_Mst_UserBlackList
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", FlagIsDelete = "0",
            Mst_UserBlackList = new MstUserBlackList { UserCode = "blk_w9", UserName = "Spam W9", UserPassword = "RawPassword!", EMail = "blk@w9.vn" }
        }));
        Assert.True(ublSave.GetProperty("Success").GetBoolean());
        Assert.Equal("", ublSave.GetProperty("Data").GetProperty("Lst_Mst_UserBlackList")[0].GetProperty("UserPassword").GetString());
        Assert.True(ParseResult(await ubl.WA_Mst_UserBlackList_Save(new MgRQ_Mst_UserBlackList
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", FlagIsDelete = "1",
            Mst_UserBlackList = new MstUserBlackList { UserCode = "blk_w9" }
        })).GetProperty("Success").GetBoolean());

        // 8. SysGroup (4 actions + cascade SysUserInGroup)
        var sg = AttachAuth(new SysGroupController(db, cfg));
        Assert.True(ParseResult(await sg.WA_Sys_Group_Create(new MgRQ_Sys_Group
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_Group = new SysGroup { GroupCode = "GRP_W9", GroupName = "Nhóm Wave 9", MST = "0101234567" }
        })).GetProperty("Success").GetBoolean());
        db.SysUserInGroups.Add(new SysUserInGroup { GroupCode = "GRP_W9", UserCode = "kien", LogLUDTimeUTC = "2026-01-01", LogLUBy = "SYSTEM" });
        await db.SaveChangesAsync();

        var sgGet = ParseResult(await sg.WA_Sys_Group_Get(new MgRQ_Sys_Group
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Rt_Cols_Sys_Group = "*", Rt_Cols_Sys_UserInGroup = "*",
            Sys_Group = new SysGroup { GroupCode = "GRP_W9" }
        }));
        Assert.Equal(1, sgGet.GetProperty("Data").GetProperty("Lst_Sys_Group").GetArrayLength());
        Assert.Equal(1, sgGet.GetProperty("Data").GetProperty("Lst_Sys_UserInGroup").GetArrayLength());

        Assert.True(ParseResult(await sg.WA_Sys_Group_Update(new MgRQ_Sys_Group
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Ft_Cols_Upd = "Sys_Group.GroupName",
            Sys_Group = new SysGroup { GroupCode = "GRP_W9", GroupName = "Nhóm Wave 9 Updated" }
        })).GetProperty("Success").GetBoolean());
        var grpAfter = await db.SysGroups.AsNoTracking().FirstAsync(x => x.GroupCode == "GRP_W9");
        Assert.Equal("0101234567", grpAfter.MST); // Anti-wipe!

        Assert.True(ParseResult(await sg.WA_Sys_Group_Delete(new MgRQ_Sys_Group
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_Group = new SysGroup { GroupCode = "GRP_W9" }
        })).GetProperty("Success").GetBoolean());
        Assert.False(await db.SysUserInGroups.AnyAsync(x => x.GroupCode == "GRP_W9"));
    }

    [Fact]
    public async Task Wave9_Negative_Auth_Duplicate_NotFound_AntiWipe_And_MultiTenant()
    {
        var orgA = TenantContext.DefaultOrgId;
        var orgB = Guid.NewGuid();
        var (dbA, cfg, conn) = CreateEnv(orgA);
        await using var _ = dbA; await using var __ = conn;

        // 1. Unauthorized -> Authorize is false
        var noAuthNnt = AttachAuth(new MstNNTController(dbA, cfg), bearerToken: null);
        var unauth = ParseResult(await noAuthNnt.WA_Mst_NNT_Create(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0109999999", NNTFullName = "NoAuth" }
        }));
        Assert.False(unauth.GetProperty("Success").GetBoolean());
        Assert.Equal("Authorize is false", unauth.GetProperty("Message").GetString());

        // 2. Gateway Auth Fail -> CmSys_GatewayAuthenticateFailed
        var nntA = AttachAuth(new MstNNTController(dbA, cfg));
        var badGw = ParseResult(await nntA.WA_Mst_NNT_Get(new MgRQ_Mst_NNT { GwUserCode = "GW_USER", GwPassword = "WRONG" }));
        Assert.False(badGw.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.CmSys_GatewayAuthenticateFailed, GetSysErrCode(badGw));

        // 3. Duplicate on Create & NotFound on Update
        var dupNnt = ParseResult(await nntA.WA_Mst_NNT_Create(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0101234567", NNTFullName = "Dup MST" }
        }));
        Assert.False(dupNnt.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Mst_NNT_Exist, GetSysErrCode(dupNnt));

        var notFoundNnt = ParseResult(await nntA.WA_Mst_NNT_Update(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "9999999999", NNTFullName = "Ghost" }
        }));
        Assert.False(notFoundNnt.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Mst_NNT_NotFound, GetSysErrCode(notFoundNnt));

        // 4. Anti-wipe Ft_Cols_Upd on MstNNT
        Assert.True(ParseResult(await nntA.WA_Mst_NNT_Update(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Ft_Cols_Upd = "Mst_NNT.NNTFullName",
            Mst_NNT = new MstNNT { MST = "0101234567", NNTFullName = "VinaCore Updated" }
        })).GetProperty("Success").GetBoolean());
        var nntAfter = await dbA.MstNNTs.AsNoTracking().FirstAsync(x => x.MST == "0101234567");
        Assert.Equal("VinaCore Updated", nntAfter.NNTFullName);
        Assert.Equal("support@vinacore.vn", nntAfter.ContactEmail);

        // 5. Multi-tenant isolation
        var optB = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        await using var dbB = new AppDbContext(optB, new TenantContext { OrgId = orgB });
        dbB.Orgs.Add(new Org { Id = orgB, Name = "Tenant B", ApiKey = "gate_tenant_b" });
        await dbB.SaveChangesAsync();

        var sgB = AttachAuth(new SysGroupController(dbB, cfg));
        var getGrpB = ParseResult(await sgB.WA_Sys_Group_Get(new MgRQ_Sys_Group
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_Group = new SysGroup { GroupCode = "GRP_ADMIN" }
        }));
        Assert.Equal(0, getGrpB.GetProperty("Data").GetProperty("Lst_Sys_Group").GetArrayLength());
    }

    [Fact]
    public async Task Wave8_AuditFixQueue_All5Items_Regression()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        // Seed inactive master rows for negative active-FK checks
        db.MstProvinces.Add(new MstProvince { ProvinceCode = "99", ProvinceName = "Tỉnh Inactive", FlagActive = "0", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        db.MstDistricts.Add(new MstDistrict { DistrictCode = "999", ProvinceCode = "01", DistrictName = "Huyện Inactive", FlagActive = "0", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        db.MstDepartments.Add(new MstDepartment { DepartmentCode = "DEPT_OFF", DepartmentBUCode = "DEPT_OFF", DepartmentBUPattern = "DEPT_OFF%", DepartmentLevel = "1", DepartmentName = "PB Off", FlagActive = "0", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        db.MstDealers.Add(new MstDealer { DLCode = "DL_OFF", DLBUCode = "DL_OFF", DLBUPattern = "DL_OFF%", DLLevel = "1", DLName = "ĐL Off", FlagActive = "0", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        db.MstGovTaxIDs.Add(new MstGovTaxID { GovTaxID = "99900", GovTaxIDBUCode = "99900", GovTaxIDBUPattern = "99900%", GovTaxIDLevel = "1", GovTaxName = "Thuế Off", FlagActive = "0", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        db.MstCustomerNNTTypes.Add(new MstCustomerNNTType { CustomerNNTType = "OLD_TYPE", CustomerNNTTypeName = "Loại Off", FlagActive = "0", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        await db.SaveChangesAsync();

        // 1. MstCustomerNNT: Ft_Cols_Upd = "Mst_CustomerNNT.GovIDType" MUST NOT wipe GovID!
        var cust = AttachAuth(new MstCustomerNNTController(db, cfg));
        Assert.True(ParseResult(await cust.WA_Mst_CustomerNNT_Update(new MgRQ_Mst_CustomerNNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Ft_Cols_Upd = "Mst_CustomerNNT.GovIDType",
            Mst_CustomerNNT = new MstCustomerNNT { CustomerNNTCode = "CUSTNNT_001", MST = "0101234567", GovIDType = "PASSPORT" }
        })).GetProperty("Success").GetBoolean());
        var custAfter = await db.MstCustomerNNTs.AsNoTracking().FirstAsync(x => x.CustomerNNTCode == "CUSTNNT_001");
        Assert.Equal("PASSPORT", custAfter.GovIDType);
        Assert.Equal("001190001122", custAfter.GovID); // Anti-wipe regression!

        // Inactive CustomerNNTType on non-Ft_Cols_Upd Update -> rejected
        var badCustType = ParseResult(await cust.WA_Mst_CustomerNNT_Update(new MgRQ_Mst_CustomerNNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_CustomerNNT = new MstCustomerNNT { CustomerNNTCode = "CUSTNNT_001", MST = "0101234567", CustomerNNTType = "OLD_TYPE" }
        }));
        Assert.False(badCustType.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Mst_CustomerNNTType_NotFound, GetSysErrCode(badCustType));

        // 2. MstDepartment: inactive parent rejected, self-parent rejected, BU recalculated when parent changes
        var dept = AttachAuth(new MstDepartmentController(db, cfg));
        var badDeptCreate = ParseResult(await dept.WA_Mst_Department_Create(new MgRQ_Mst_Department
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Department = new MstDepartment { DepartmentCode = "D_BAD", DepartmentCodeParent = "DEPT_OFF", DepartmentName = "Bad Child" }
        }));
        Assert.False(badDeptCreate.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Mst_Department_NotFound, GetSysErrCode(badDeptCreate));

        var selfParent = ParseResult(await dept.WA_Mst_Department_Update(new MgRQ_Mst_Department
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Department = new MstDepartment { DepartmentCode = "DEPT_IT", DepartmentCodeParent = "DEPT_IT" }
        }));
        Assert.False(selfParent.GetProperty("Success").GetBoolean());

        Assert.True(ParseResult(await dept.WA_Mst_Department_Create(new MgRQ_Mst_Department
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Department = new MstDepartment { DepartmentCode = "DEPT_SALES", DepartmentName = "Phòng Kinh doanh" }
        })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await dept.WA_Mst_Department_Update(new MgRQ_Mst_Department
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Department = new MstDepartment { DepartmentCode = "DEPT_IT", DepartmentCodeParent = "DEPT_SALES" }
        })).GetProperty("Success").GetBoolean());
        var itAfter = await db.MstDepartments.AsNoTracking().FirstAsync(x => x.DepartmentCode == "DEPT_IT");
        Assert.Equal("DEPT_SALES.DEPT_IT", itAfter.DepartmentBUCode);

        // 3. MstDealer: inactive province/parent rejected on Create; inactive province rejected on Update
        var dealer = AttachAuth(new MstDealerController(db, cfg));
        var badDealerProv = ParseResult(await dealer.WA_Mst_Dealer_Create(new MgRQ_Mst_Dealer
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Dealer = new MstDealer { DLCode = "DL_BAD_1", ProvinceCode = "99", DLName = "Bad Prov" }
        }));
        Assert.False(badDealerProv.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Mst_Province_NotFound, GetSysErrCode(badDealerProv));

        var badDealerParent = ParseResult(await dealer.WA_Mst_Dealer_Create(new MgRQ_Mst_Dealer
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Dealer = new MstDealer { DLCode = "DL_BAD_2", DLCodeParent = "DL_OFF", DLName = "Bad Parent" }
        }));
        Assert.False(badDealerParent.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Mst_Dealer_NotFound, GetSysErrCode(badDealerParent));

        var badDealerUpd = ParseResult(await dealer.WA_Mst_Dealer_Update(new MgRQ_Mst_Dealer
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Dealer = new MstDealer { DLCode = "DL_HN_01", ProvinceCode = "99" }
        }));
        Assert.False(badDealerUpd.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Mst_Province_NotFound, GetSysErrCode(badDealerUpd));

        // 4. MstDistrict: empty/inactive ProvinceCode rejected on Create & Update
        var dist = AttachAuth(new MstDistrictController(db, cfg));
        var emptyProvDist = ParseResult(await dist.WA_Mst_District_Create(new MgRQ_Mst_District
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_District = new MstDistrict { DistrictCode = "D_NO_PROV", DistrictName = "No Prov", ProvinceCode = "" }
        }));
        Assert.False(emptyProvDist.GetProperty("Success").GetBoolean());

        var inactiveProvDist = ParseResult(await dist.WA_Mst_District_Create(new MgRQ_Mst_District
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_District = new MstDistrict { DistrictCode = "D_INACT_PROV", DistrictName = "Inact Prov", ProvinceCode = "99" }
        }));
        Assert.False(inactiveProvDist.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Mst_Province_NotFound, GetSysErrCode(inactiveProvDist));

        // 5. MstGovTaxID: inactive parent/province/district rejected on Create & Update
        var tax = AttachAuth(new MstGovTaxIDController(db, cfg));
        var badTaxParent = ParseResult(await tax.WA_Mst_GovTaxID_Create(new MgRQ_Mst_GovTaxID
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_GovTaxID = new MstGovTaxID { GovTaxID = "88801", GovTaxIDParent = "99900", GovTaxName = "Thuế Con Bad" }
        }));
        Assert.False(badTaxParent.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Mst_GovTaxID_NotFound, GetSysErrCode(badTaxParent));

        var badTaxDist = ParseResult(await tax.WA_Mst_GovTaxID_Create(new MgRQ_Mst_GovTaxID
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_GovTaxID = new MstGovTaxID { GovTaxID = "88802", ProvinceCode = "01", DistrictCode = "999", GovTaxName = "Thuế Dist Bad" }
        }));
        Assert.False(badTaxDist.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Mst_District_NotFound, GetSysErrCode(badTaxDist));
    }

    [Fact]
    public async Task Wave9_AuditFixQueue_MstNNT_All4Items_Regression()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        // Seed inactive masters + inactive parent NNT + non-admin SysUserAccount
        db.MstNNTs.Add(new MstNNT { MST = "0108880000", NNTFullName = "Parent Off", FlagActive = "0", RegisterStatus = "APPROVED", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        db.MstProvinces.Add(new MstProvince { ProvinceCode = "99", ProvinceName = "Tỉnh Off", FlagActive = "0", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        db.MstDistricts.Add(new MstDistrict { DistrictCode = "999", ProvinceCode = "01", DistrictName = "Huyện Off", FlagActive = "0", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        db.MstDealers.Add(new MstDealer { DLCode = "DL_OFF", DLBUCode = "DL_OFF", DLBUPattern = "DL_OFF%", DLLevel = "1", DLName = "ĐL Off", FlagActive = "0", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        db.MstGovTaxIDs.Add(new MstGovTaxID { GovTaxID = "99900", GovTaxIDBUCode = "99900", GovTaxIDBUPattern = "99900%", GovTaxIDLevel = "1", GovTaxName = "Thuế Off", FlagActive = "0", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        db.SysUserAccounts.Add(new SysUserAccount { UserCode = "non_admin", UserName = "Non Admin", MST = "0101234567", FlagSysAdmin = "0", FlagActive = "1", LogLUDTimeUTC = "2026-01-01", LogLUBy = "TEST" });
        await db.SaveChangesAsync();

        var nnt = AttachAuth(new MstNNTController(db, cfg));

        // 1. UpdateNntAsync: CAEffDTimeUTCStart, CAEffDTimeUTCEnd, PackageCode, DLCode + lookup sync
        var updCols = ParseResult(await nnt.WA_Mst_NNT_Update(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Ft_Cols_Upd = "Mst_NNT.CAEffDTimeUTCStart,Mst_NNT.CAEffDTimeUTCEnd,Mst_NNT.PackageCode,Mst_NNT.DLCode,Mst_NNT.ProvinceCode,Mst_NNT.DistrictCode,Mst_NNT.GovTaxID",
            Mst_NNT = new MstNNT
            {
                MST = "0101234567",
                CAEffDTimeUTCStart = "2026-01-01 00:00:00",
                CAEffDTimeUTCEnd = "2028-01-01 00:00:00",
                PackageCode = "PKG_ENT",
                DLCode = "DL_HN_01",
                ProvinceCode = "01",
                DistrictCode = "001",
                GovTaxID = "10100"
            }
        }));
        Assert.True(updCols.GetProperty("Success").GetBoolean());
        var rowCols = updCols.GetProperty("Data").GetProperty("Lst_Mst_NNT")[0];
        Assert.Equal("2026-01-01 00:00:00", rowCols.GetProperty("CAEffDTimeUTCStart").GetString());
        Assert.Equal("2028-01-01 00:00:00", rowCols.GetProperty("CAEffDTimeUTCEnd").GetString());
        Assert.Equal("PKG_ENT", rowCols.GetProperty("PackageCode").GetString());
        Assert.Equal("DL_HN_01", rowCols.GetProperty("DLCode").GetString());
        Assert.Equal("Thành phố Hà Nội", rowCols.GetProperty("mp_ProvinceName").GetString());
        Assert.Equal("Quận Ba Đình", rowCols.GetProperty("md_DistrictName").GetString());
        Assert.Equal("Chi cục Thuế Ba Đình", rowCols.GetProperty("mgt_GovTaxName").GetString());

        var updElse = ParseResult(await nnt.WA_Mst_NNT_Update(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0101234567", PackageCode = "PKG_MAX", CAEffDTimeUTCEnd = "2029-12-31 23:59:59" }
        }));
        Assert.True(updElse.GetProperty("Success").GetBoolean());
        var dbAfterElse = await db.MstNNTs.AsNoTracking().FirstAsync(x => x.MST == "0101234567");
        Assert.Equal("PKG_MAX", dbAfterElse.PackageCode);
        Assert.Equal("2029-12-31 23:59:59", dbAfterElse.CAEffDTimeUTCEnd);
        Assert.Equal("2026-01-01 00:00:00", dbAfterElse.CAEffDTimeUTCStart);

        // 2. CreateNntAsync: inactive MSTParent rejected
        var badParent = ParseResult(await nnt.WA_Mst_NNT_Create(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0108880001", MSTParent = "0108880000", NNTFullName = "Child of Inactive" }
        }));
        Assert.Equal(MgErr.Mst_NNT_NotFound, GetSysErrCode(badParent));

        // 3. Active FK checks on Create & Update
        Assert.Equal(MgErr.Mst_Province_NotFound, GetSysErrCode(ParseResult(await nnt.WA_Mst_NNT_Create(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0108880002", NNTFullName = "Bad Prov", ProvinceCode = "99" }
        }))));
        Assert.Equal(MgErr.Mst_District_NotFound, GetSysErrCode(ParseResult(await nnt.WA_Mst_NNT_Create(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0108880003", NNTFullName = "Bad Dist", ProvinceCode = "01", DistrictCode = "999" }
        }))));
        Assert.Equal(MgErr.Mst_Dealer_NotFound, GetSysErrCode(ParseResult(await nnt.WA_Mst_NNT_Update(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0101234567", DLCode = "DL_OFF" }
        }))));
        Assert.Equal(MgErr.Mst_GovTaxID_NotFound, GetSysErrCode(ParseResult(await nnt.WA_Mst_NNT_Update(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0101234567", GovTaxID = "99900" }
        }))));

        // 4a. DeleteNntAsync rejects non-PENDING (APPROVED) MST
        var badDel = ParseResult(await nnt.WA_Mst_NNT_Delete(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNT = new MstNNT { MST = "0101234567" }
        }));
        Assert.False(badDel.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Mst_NNT_RegisterStatusNotMatched, GetSysErrCode(badDel));

        // 4b. WA_Mst_NNT_MSTChild_Registry rejects FlagSysAdmin != "1" & inherits MST parent for admin
        var badChildUser = ParseResult(await nnt.WA_Mst_NNT_MSTChild_Registry(new MgRQ_Mst_NNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", WAUserCode = "non_admin",
            Mst_NNT = new MstNNT { MST = "0108880004", NNTFullName = "Forbidden Child" }
        }));
        Assert.False(badChildUser.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Mst_NNT_MSTChild_Registry_InvalidFlagSysAdmin_User, GetSysErrCode(badChildUser));
    }
}
