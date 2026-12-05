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
/// Kiểm thử đơn vị Wave 8 (8 controllers, 49 POST actions: MstDepartment, MstDealer, MstProvince, MstDistrict, MstGovTaxID, MstNNTType, MstCustomerNNT, MstCustomerNNTType)
/// + Negative auth/validation/not-found/duplicate + Partial update anti-wipe + Multi-tenant isolation.
/// </summary>
public class Wave8Tests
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
    public async Task Wave8_HappyPaths_All8Controllers_CreateGetUpdateDelete_And_RptSv()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        // 1. MstDepartment
        var dept = AttachAuth(new MstDepartmentController(db, cfg));
        Assert.True(ParseResult(await dept.WA_Mst_Department_Create(new MgRQ_Mst_Department
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Department = new MstDepartment { DepartmentCode = "DEPT_W8", DepartmentCodeParent = "DEPT_ROOT", MST = "0101234567", DepartmentName = "Phòng Wave 8" }
        })).GetProperty("Success").GetBoolean());

        var deptGet = ParseResult(await dept.WA_Mst_Department_Get(new MgRQ_Mst_Department
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Department = new MstDepartment { DepartmentCode = "DEPT_W8" }
        }));
        Assert.Equal("DEPT_ROOT.DEPT_W8", deptGet.GetProperty("Data").GetProperty("Lst_Mst_Department")[0].GetProperty("DepartmentBUCode").GetString());

        Assert.True(ParseResult(await dept.WA_Mst_Department_Update(new MgRQ_Mst_Department
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Department = new MstDepartment { DepartmentCode = "DEPT_W8", DepartmentName = "Phòng Wave 8 Updated" }
        })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await dept.WA_Mst_Department_Delete(new MgRQ_Mst_Department
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Department = new MstDepartment { DepartmentCode = "DEPT_W8" }
        })).GetProperty("Success").GetBoolean());

        // 2. MstProvince (Core + RptSv)
        var prov = AttachAuth(new MstProvinceController(db, cfg));
        Assert.True(ParseResult(await prov.WA_Mst_Province_Create(new MgRQ_Mst_Province
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Province = new MstProvince { ProvinceCode = "79", ProvinceName = "TP. Hồ Chí Minh" }
        })).GetProperty("Success").GetBoolean());
        var provGet = ParseResult(await prov.WA_RptSv_Mst_Province_Get(new MgRQ_Mst_Province
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Province = new MstProvince { ProvinceCode = "79" }
        }));
        Assert.Equal(1, provGet.GetProperty("Data").GetProperty("Lst_Mst_Province").GetArrayLength());

        // 3. MstDistrict (Core + RptSv)
        var dist = AttachAuth(new MstDistrictController(db, cfg));
        Assert.True(ParseResult(await dist.WA_RptSv_Mst_District_Create(new MgRQ_Mst_District
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_District = new MstDistrict { DistrictCode = "760", ProvinceCode = "79", DistrictName = "Quận 1" }
        })).GetProperty("Success").GetBoolean());
        var distGet = ParseResult(await dist.WA_Mst_District_Get(new MgRQ_Mst_District
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            provinceCode = "79"
        }));
        Assert.Equal("760", distGet.GetProperty("Data").GetProperty("Lst_Mst_District")[0].GetProperty("DistrictCode").GetString());

        // 4. MstDealer (Core + RptSv + mp_ProvinceName projection)
        var dealer = AttachAuth(new MstDealerController(db, cfg));
        Assert.True(ParseResult(await dealer.WA_RptSv_Mst_Dealer_Create(new MgRQ_Mst_Dealer
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Dealer = new MstDealer { DLCode = "DL_HCM_01", DLCodeParent = "VN", ProvinceCode = "79", DLName = "Đại lý Sài Gòn 01", DLEmail = "hcm01@dealer.vn" }
        })).GetProperty("Success").GetBoolean());
        var dealerGet = ParseResult(await dealer.WA_RptSv_Mst_Dealer_Get(new MgRQ_Mst_Dealer
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Dealer = new MstDealer { DLCode = "DL_HCM_01" }
        }));
        var dlRow = dealerGet.GetProperty("Data").GetProperty("Lst_Mst_Dealer")[0];
        Assert.Equal("VN.DL_HCM_01", dlRow.GetProperty("DLBUCode").GetString());
        Assert.Equal("TP. Hồ Chí Minh", dlRow.GetProperty("mp_ProvinceName").GetString());

        // 5. MstGovTaxID (Core + RptSv)
        var tax = AttachAuth(new MstGovTaxIDController(db, cfg));
        Assert.True(ParseResult(await tax.WA_RptSv_Mst_GovTaxID_Create(new MgRQ_Mst_GovTaxID
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_GovTaxID = new MstGovTaxID { GovTaxID = "70101", GovTaxIDParent = "10100", ProvinceCode = "79", DistrictCode = "760", GovTaxName = "Chi cục Thuế Quận 1" }
        })).GetProperty("Success").GetBoolean());
        var taxGet = ParseResult(await tax.WA_RptSv_Mst_GovTaxID_Get(new MgRQ_Mst_GovTaxID
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            provinceCode = "79", districtCode = "760"
        }));
        Assert.Equal("10100.70101", taxGet.GetProperty("Data").GetProperty("Lst_Mst_GovTaxID")[0].GetProperty("GovTaxIDBUCode").GetString());

        // 6. MstNNTType
        var nntType = AttachAuth(new MstNNTTypeController(db, cfg));
        Assert.True(ParseResult(await nntType.WA_Mst_NNTType_Create(new MgRQ_Mst_NNTType
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_NNTType = new MstNNTType { NNTType = "CN", NNTTypeName = "Cá nhân" }
        })).GetProperty("Success").GetBoolean());
        Assert.Equal(3, ParseResult(await nntType.WA_RptSv_Mst_NNTType_Get(new MgRQ_Mst_NNTType { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }))
            .GetProperty("Data").GetProperty("Lst_Mst_NNTType").GetArrayLength());

        // 7. MstCustomerNNTType
        var cType = AttachAuth(new MstCustomerNNTTypeController(db, cfg));
        Assert.True(ParseResult(await cType.WA_Mst_CustomerNNTType_Create(new MgRQ_Mst_CustomerNNTType
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_CustomerNNTType = new MstCustomerNNTType { CustomerNNTType = "GOV", CustomerNNTTypeName = "Cơ quan Nhà nước", Remark = "Miễn thuế" }
        })).GetProperty("Success").GetBoolean());

        // 8. MstCustomerNNT (with province/district projection)
        var cust = AttachAuth(new MstCustomerNNTController(db, cfg));
        Assert.True(ParseResult(await cust.WA_Mst_CustomerNNT_Create(new MgRQ_Mst_CustomerNNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_CustomerNNT = new MstCustomerNNT
            {
                CustomerNNTCode = "CUSTNNT_W8", MST = "0101234567", CustomerNNTName = "Khách hàng Wave 8",
                CustomerNNTType = "GOV", ContactEmail = "w8@customer.vn", ProvinceCode = "79", DistrictCode = "760", BankName = "Vietcombank"
            }
        })).GetProperty("Success").GetBoolean());
        var custGet = ParseResult(await cust.WA_Mst_CustomerNNT_Get(new MgRQ_Mst_CustomerNNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_CustomerNNT = new MstCustomerNNT { CustomerNNTCode = "CUSTNNT_W8" }
        }));
        var cRow = custGet.GetProperty("Data").GetProperty("Lst_Mst_CustomerNNT")[0];
        Assert.Equal("TP. Hồ Chí Minh", cRow.GetProperty("mp_ProvinceName").GetString());
        Assert.Equal("Quận 1", cRow.GetProperty("md_DistrictName").GetString());

        // Clean deletes
        Assert.True(ParseResult(await cust.WA_Mst_CustomerNNT_Delete(new MgRQ_Mst_CustomerNNT { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Mst_CustomerNNT = new MstCustomerNNT { CustomerNNTCode = "CUSTNNT_W8", MST = "0101234567" } })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await cType.WA_Mst_CustomerNNTType_Delete(new MgRQ_Mst_CustomerNNTType { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Mst_CustomerNNTType = new MstCustomerNNTType { CustomerNNTType = "GOV" } })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await nntType.WA_Mst_NNTType_Delete(new MgRQ_Mst_NNTType { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Mst_NNTType = new MstNNTType { NNTType = "CN" } })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await tax.WA_RptSv_Mst_GovTaxID_Delete(new MgRQ_Mst_GovTaxID { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Mst_GovTaxID = new MstGovTaxID { GovTaxID = "70101" } })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await dealer.WA_RptSv_Mst_Dealer_Delete(new MgRQ_Mst_Dealer { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Mst_Dealer = new MstDealer { DLCode = "DL_HCM_01" } })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await dist.WA_RptSv_Mst_District_Delete(new MgRQ_Mst_District { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Mst_District = new MstDistrict { DistrictCode = "760" } })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await prov.WA_RptSv_Mst_Province_Delete(new MgRQ_Mst_Province { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Mst_Province = new MstProvince { ProvinceCode = "79" } })).GetProperty("Success").GetBoolean());
    }

    [Fact]
    public async Task Wave8_Negative_Auth_Validation_Duplicate_NotFound_And_AntiWipe()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        // 1. Missing Bearer token -> Authorize is false
        var noAuthDept = AttachAuth(new MstDepartmentController(db, cfg), bearerToken: null);
        var unauthRes = ParseResult(await noAuthDept.WA_Mst_Department_Create(new MgRQ_Mst_Department
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Department = new MstDepartment { DepartmentCode = "D_NOAUTH", DepartmentName = "NoAuth" }
        }));
        Assert.False(unauthRes.GetProperty("Success").GetBoolean());
        Assert.Equal("Authorize is false", unauthRes.GetProperty("Message").GetString());

        // 2. Wrong Gateway Password -> CmSys_GatewayAuthenticateFailed
        var dept = AttachAuth(new MstDepartmentController(db, cfg));
        var badGw = ParseResult(await dept.WA_Mst_Department_Get(new MgRQ_Mst_Department { GwUserCode = "GW_USER", GwPassword = "WRONG" }));
        Assert.False(badGw.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.CmSys_GatewayAuthenticateFailed, GetSysErrCode(badGw));

        // 3. Duplicate on Create (409) & NotFound on Update (404)
        var dupDept = ParseResult(await dept.WA_Mst_Department_Create(new MgRQ_Mst_Department
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Department = new MstDepartment { DepartmentCode = "DEPT_ROOT", DepartmentName = "Dup" }
        }));
        Assert.False(dupDept.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Mst_Department_Exist, GetSysErrCode(dupDept));

        var missingUpd = ParseResult(await dept.WA_Mst_Department_Update(new MgRQ_Mst_Department
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Department = new MstDepartment { DepartmentCode = "DEPT_GHOST_404", DepartmentName = "Ghost" }
        }));
        Assert.False(missingUpd.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Mst_Department_NotFound, GetSysErrCode(missingUpd));

        // 4. Validation (400): MstCustomerNNT missing ContactEmail
        var cust = AttachAuth(new MstCustomerNNTController(db, cfg));
        var badEmail = ParseResult(await cust.WA_Mst_CustomerNNT_Create(new MgRQ_Mst_CustomerNNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_CustomerNNT = new MstCustomerNNT { CustomerNNTCode = "C_BAD", MST = "0101234567", CustomerNNTType = "B2B", ContactEmail = "" }
        }));
        Assert.False(badEmail.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Mst_CustomerNNT_InvalidEmail_Create, GetSysErrCode(badEmail));

        // 5. Anti-wipe partial update on MstDealer & MstCustomerNNT
        var dealer = AttachAuth(new MstDealerController(db, cfg));
        Assert.True(ParseResult(await dealer.WA_Mst_Dealer_Update(new MgRQ_Mst_Dealer
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Dealer = new MstDealer { DLCode = "DL_HN_01", DLName = "Đại lý HN 01 Mới" } // omit DLEmail, DLAddress, ProvinceCode
        })).GetProperty("Success").GetBoolean());

        var dlAfter = await db.MstDealers.AsNoTracking().FirstAsync(x => x.DLCode == "DL_HN_01");
        Assert.Equal("Đại lý HN 01 Mới", dlAfter.DLName);
        Assert.Equal("hn01@dealer.vn", dlAfter.DLEmail);
        Assert.Equal("123 Giải Phóng, Hà Nội", dlAfter.DLAddress);

        Assert.True(ParseResult(await cust.WA_Mst_CustomerNNT_Update(new MgRQ_Mst_CustomerNNT
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Ft_Cols_Upd = "Mst_CustomerNNT.Remark",
            Mst_CustomerNNT = new MstCustomerNNT { CustomerNNTCode = "CUSTNNT_001", MST = "0101234567", Remark = "Updated Remark Only" }
        })).GetProperty("Success").GetBoolean());
        var custAfter = await db.MstCustomerNNTs.AsNoTracking().FirstAsync(x => x.CustomerNNTCode == "CUSTNNT_001");
        Assert.Equal("Updated Remark Only", custAfter.Remark);
        Assert.Equal("Techcombank", custAfter.BankName);
        Assert.Equal("lan@minhanh.vn", custAfter.ContactEmail);
    }

    [Fact]
    public async Task Wave8_MultiTenant_Isolation_Enforced_Without_IgnoreQueryFilters()
    {
        var orgA = TenantContext.DefaultOrgId;
        var orgB = Guid.NewGuid();
        var (dbA, cfg, conn) = CreateEnv(orgA);
        await using var _ = dbA; await using var __ = conn;

        var optB = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        await using var dbB = new AppDbContext(optB, new TenantContext { OrgId = orgB });
        dbB.Orgs.Add(new Org { Id = orgB, Name = "Tenant B", ApiKey = "gate_tenant_b" });
        await dbB.SaveChangesAsync();

        var deptA = AttachAuth(new MstDepartmentController(dbA, cfg));
        Assert.True(ParseResult(await deptA.WA_Mst_Department_Create(new MgRQ_Mst_Department
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Department = new MstDepartment { DepartmentCode = "SECRET_A", DepartmentName = "Secret Dept A" }
        })).GetProperty("Success").GetBoolean());

        var deptB = AttachAuth(new MstDepartmentController(dbB, cfg));
        var getB = ParseResult(await deptB.WA_Mst_Department_Get(new MgRQ_Mst_Department
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Department = new MstDepartment { DepartmentCode = "SECRET_A" }
        }));
        Assert.Equal(0, getB.GetProperty("Data").GetProperty("Lst_Mst_Department").GetArrayLength());

        var delB = ParseResult(await deptB.WA_Mst_Department_Delete(new MgRQ_Mst_Department
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Department = new MstDepartment { DepartmentCode = "SECRET_A" }
        }));
        Assert.False(delB.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Mst_Department_NotFound, GetSysErrCode(delB));
    }
}
