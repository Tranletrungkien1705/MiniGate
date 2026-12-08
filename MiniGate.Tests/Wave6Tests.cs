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
/// Kiểm thử đơn vị Wave 6 (8 controllers: Invoicelicense, InvoiceCustomField, InvoiceDtlCustomField,
/// InvoiceTempCustomField, MapDealerDiscount, MasterServer, MGProductCenter, LQDMS)
/// và Audit Fix Queue Wave 5 (GatewayCore P0 Account Takeover &amp; Auth, ETemNN error code, InvoiceInvoice/TempInvoice state machine).
/// </summary>
public class Wave6Tests
{
    private static readonly JsonSerializerOptions PascalOpts = new() { PropertyNamingPolicy = null, PropertyNameCaseInsensitive = true };

    private static (AppDbContext db, IConfiguration cfg, SqliteConnection conn) CreateEnv(Guid? orgId = null)
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = orgId ?? TenantContext.DefaultOrgId });
        db.Database.EnsureCreated();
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

    // ========================================================================
    // A. Audit Fix Queue Wave 5 Verification
    // ========================================================================

    [Fact]
    public async Task Wave5AuditFix_GatewayCore_BlocksAccountTakeover_And_RequiresAuth()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        var ec = AttachAuth(new GatewayCoreController(db, cfg));

        // 1. P0 Account Takeover blocked: Inos_RequestTokenExternalByUserCode without valid exPassword fails
        var takeover1 = ParseResult(await ec.Inos_RequestTokenExternalByUserCode(new MgRQ_ExternalLoginResult
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            provider = "GOOGLE", identity = "kien", exPassword = ""
        }));
        Assert.False(takeover1.GetProperty("Success").GetBoolean());

        var takeover2 = ParseResult(await ec.Inos_RequestTokenExternalByUserCode(new MgRQ_ExternalLoginResult
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            provider = "GOOGLE", identity = "kien", exPassword = "wrong_password"
        }));
        Assert.False(takeover2.GetProperty("Success").GetBoolean());

        // 2. P0 GatewayAuth enforced on Inos_RegisterMobile
        var badGw = ParseResult(await ec.Inos_RegisterMobile(new MgRQ_InosCreateUserModel
        {
            GwUserCode = "GW_USER", GwPassword = "WRONG", UserCode = "hack01", Password = "123"
        }));
        Assert.False(badGw.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.CmSys_GatewayAuthenticateFailed, badGw.GetProperty("ErrorData").GetProperty("ErrorCode").GetString());

        // 3. P0 CheckAuthorize enforced on WA_Mst_UserBlackList_Save
        var unauthEc = AttachAuth(new GatewayCoreController(db, cfg), bearerToken: null);
        var unauthBlk = ParseResult(await unauthEc.WA_Mst_UserBlackList_Save(new MgRQ_Mst_UserBlackList
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_UserBlackList = new MstUserBlackList { UserCode = "victim" }
        }, null));
        Assert.False(unauthBlk.GetProperty("Success").GetBoolean());

        // 4. P1 Inos_GetCurrentUser does not fallback to another random user
        var missingUser = ParseResult(await ec.Inos_GetCurrentUser(new MgRQ_InosUser
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", UserCode = "nonexistent_user_xyz"
        }));
        Assert.False(missingUser.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.GatewayCore_Inos_GetCurrentUser, missingUser.GetProperty("ErrorData").GetProperty("ErrorCode").GetString());
    }

    [Fact]
    public async Task Wave5AuditFix_ETemNN_And_InvoiceStateMachines()
    {
        Assert.Equal("ErridNTVAN.Mst_CTE_Get", MgErr.ETemNN_Mst_CTE_Get);

        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        // InvoiceInvoice state machine
        var ii = AttachAuth(new InvoiceInvoiceController(db, cfg));
        var root = ParseResult(await ii.WA_Invoice_Invoice_Save_Root(new MgRQ_Qinvoice_Invoice
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_Invoice = new InvoiceInvoice { MST = "0101234567", CustomerNNTName = "Cty State", TotalValPmt = 100000 }
        }));
        var invCode = root.GetProperty("Data").GetProperty("Lst_Invoice_Invoice")[0].GetProperty("InvoiceCode").GetString()!;

        // Cannot issue directly from PENDING without approve
        var issueFromPending = ParseResult(await ii.WA_Invoice_Invoice_Issued(new MgRQ_Qinvoice_Invoice { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", invoiceCode = invCode }));
        Assert.False(issueFromPending.GetProperty("Success").GetBoolean());

        // InvoiceTempInvoice state machine
        var iti = AttachAuth(new InvoiceTempInvoiceController(db, cfg));
        Assert.True(ParseResult(await iti.WA_Invoice_TempInvoice_Save(new MgRQ_Invoice_TempInvoice
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_TempInvoice = new InvoiceTempInvoice { TInvoiceCode = "TPL_SM1", TInvoiceName = "Mẫu SM", FormNo = "1", Sign = "C26TSM", MST = "0101234567", StartInvoiceNo = 10, EndInvoiceNo = 5 }
        })).GetProperty("Success").GetBoolean());

        // Negative: invalid range Start > End
        var badRange = ParseResult(await iti.WA_Invoice_TempInvoice_Issued(new MgRQ_Invoice_TempInvoice { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", tInvoiceCode = "TPL_SM1" }));
        Assert.False(badRange.GetProperty("Success").GetBoolean());
        Assert.Equal("ErridNTVAN.Invoice_TempInvoice_IssuedX_InvalidEndInvoiceNoAndStatrInvoiceNo",
            badRange.GetProperty("Data").GetProperty("c_K_DT_Sys").GetProperty("Lst_c_K_DT_SysInfo")[0].GetProperty("ErrorCode").GetString());

        // Negative: InActive on PENDING fails
        var badInact = ParseResult(await iti.WA_Invoice_TempInvoice_InActive(new MgRQ_Invoice_TempInvoice { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", tInvoiceCode = "TPL_SM1" }));
        Assert.False(badInact.GetProperty("Success").GetBoolean());

        // Valid range -> Issued -> InActive keeps TInvoiceStatus=ISSUED & sets FlagActive=0
        Assert.True(ParseResult(await iti.WA_Invoice_TempInvoice_UpdQtyInvoiceNo(new MgRQ_Invoice_TempInvoice
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_TempInvoice = new InvoiceTempInvoice { TInvoiceCode = "TPL_SM1", StartInvoiceNo = 1, EndInvoiceNo = 100 }
        })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await iti.WA_Invoice_TempInvoice_Issued(new MgRQ_Invoice_TempInvoice { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", tInvoiceCode = "TPL_SM1" })).GetProperty("Success").GetBoolean());
        var inactOk = ParseResult(await iti.WA_Invoice_TempInvoice_InActive(new MgRQ_Invoice_TempInvoice { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", tInvoiceCode = "TPL_SM1" }));
        Assert.True(inactOk.GetProperty("Success").GetBoolean());
        var row = inactOk.GetProperty("Data").GetProperty("Lst_Invoice_TempInvoice")[0];
        Assert.Equal("ISSUED", row.GetProperty("TInvoiceStatus").GetString());
        Assert.Equal("0", row.GetProperty("FlagActive").GetString());
    }

    // ========================================================================
    // B. Wave 6 Controller Tests (8 controllers + Multi-tenant)
    // ========================================================================

    [Fact]
    public async Task Invoicelicense_And_CustomFields_Crud_AntiWipe_And_Guards()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        // 1. InvoicelicenseController
        var il = AttachAuth(new InvoicelicenseController(db, cfg));
        var badQty = ParseResult(await il.WA_Invoice_license_IncreaseQty(new MgRQ_Invoice_license
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_license = new InvoiceLicense { MST = "0101234567", Qty = 0 }
        }));
        Assert.False(badQty.GetProperty("Success").GetBoolean());

        var incOk = ParseResult(await il.WA_Invoice_license_IncreaseQty(new MgRQ_Invoice_license
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_license = new InvoiceLicense { MST = "0109990001", Qty = 250 }
        }));
        Assert.True(incOk.GetProperty("Success").GetBoolean());
        Assert.Equal(250, incOk.GetProperty("Data").GetProperty("Lst_Invoice_license")[0].GetProperty("Qty").GetDouble());

        var histSave = ParseResult(await il.WA_Invoice_licenseCreHist_GetAndSave(new MgRQ_Invoice_licenseCreHist
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_licenseCreHist = new InvoiceLicenseCreHist { OrgID = "1001", PackageId = "PKG_W6", osip_PackageName = "Gói W6", ModuleQtyInvoice = 250, StartDate = "2026-06-01", EndDate = "2027-06-01" }
        }));
        Assert.True(histSave.GetProperty("Success").GetBoolean());
        Assert.True(histSave.GetProperty("Data").GetProperty("Lst_Invoice_licenseCreHist").GetArrayLength() >= 2);

        // 2. InvoiceCustomFieldController (Create + duplicate guard + partial update anti-wipe + Delete)
        var icf = AttachAuth(new InvoiceCustomFieldController(db, cfg));
        Assert.True(ParseResult(await icf.WA_Invoice_CustomField_Create(new MgRQ_Invoice_CustomField
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_CustomField = new InvoiceCustomField { InvoiceCustomFieldCode = "CF_W6", InvoiceCustomFieldName = "Trường W6", DBPhysicalType = "DECIMAL" }
        })).GetProperty("Success").GetBoolean());

        var dupCf = ParseResult(await icf.WA_Invoice_CustomField_Create(new MgRQ_Invoice_CustomField
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_CustomField = new InvoiceCustomField { InvoiceCustomFieldCode = "CF_W6" }
        }));
        Assert.False(dupCf.GetProperty("Success").GetBoolean());

        var updCf = ParseResult(await icf.WA_Invoice_CustomField_Update(new MgRQ_Invoice_CustomField
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_CustomField = new InvoiceCustomField { InvoiceCustomFieldCode = "CF_W6", InvoiceCustomFieldName = "Trường W6 Updated", DBPhysicalType = "", FlagActive = "" }
        }));
        Assert.True(updCf.GetProperty("Success").GetBoolean());
        Assert.Equal("DECIMAL", updCf.GetProperty("Data").GetProperty("Lst_Invoice_CustomField")[0].GetProperty("DBPhysicalType").GetString());
        Assert.True(ParseResult(await icf.WA_Invoice_CustomField_Delete(new MgRQ_Invoice_CustomField { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Invoice_CustomField = new InvoiceCustomField { InvoiceCustomFieldCode = "CF_W6" } })).GetProperty("Success").GetBoolean());

        // 3. InvoiceDtlCustomFieldController
        var idcf = AttachAuth(new InvoiceDtlCustomFieldController(db, cfg));
        Assert.True(ParseResult(await idcf.WA_Invoice_DtlCustomField_Create(new MgRQ_Invoice_DtlCustomField
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_DtlCustomField = new InvoiceDtlCustomField { InvoiceDtlCustomFieldCode = "DCF_W6", InvoiceDtlCustomFieldName = "Chi tiết W6" }
        })).GetProperty("Success").GetBoolean());
        var notFoundDtl = ParseResult(await idcf.WA_Invoice_DtlCustomField_Update(new MgRQ_Invoice_DtlCustomField
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_DtlCustomField = new InvoiceDtlCustomField { InvoiceDtlCustomFieldCode = "MISSING_DCF" }
        }));
        Assert.False(notFoundDtl.GetProperty("Success").GetBoolean());

        // 4. InvoiceTempCustomFieldController
        var itcf = AttachAuth(new InvoiceTempCustomFieldController(db, cfg));
        Assert.True(ParseResult(await itcf.WA_Invoice_TempCustomField_Create(new MgRQ_Invoice_TempCustomField
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_TempCustomField = new InvoiceTempCustomField { TInvoiceCode = "TPL_INV_2026_01", DBFieldName = "InvoiceCF9", DisplayName = "Trường mẫu W6" }
        })).GetProperty("Success").GetBoolean());
        var getTcf = ParseResult(await itcf.WA_Invoice_TempCustomField_Get(new MgRQ_Invoice_TempCustomField
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_TempCustomField = new InvoiceTempCustomField { TInvoiceCode = "TPL_INV_2026_01", DBFieldName = "InvoiceCF9" }
        }));
        Assert.Equal(1, getTcf.GetProperty("Data").GetProperty("Lst_Invoice_TempCustomField").GetArrayLength());
    }

    [Fact]
    public async Task MapDealerDiscount_MasterServer_And_MGProductCenter_Tests()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        // 1. MapDealerDiscountController
        var mdd = AttachAuth(new MapDealerDiscountController(db, cfg));
        var mddRes = ParseResult(await mdd.WA_Map_DealerDiscount_Get(new MgRQ_Map_DealerDiscount
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Map_DealerDiscount = new MapDealerDiscount { DLCode = "DL_HN_01" }
        }));
        Assert.True(mddRes.GetProperty("Success").GetBoolean());
        Assert.Equal(1, mddRes.GetProperty("Data").GetProperty("Lst_Map_DealerDiscount").GetArrayLength());

        // 2. MasterServerController (Login + redact + negative wrong password + Activate + BuildAndCreate + OrgInNetwork + SysOutSide)
        var ms = AttachAuth(new MasterServerController(db, cfg));
        var badLogin = ParseResult(await ms.WA_MstSv_Sys_User_Login(new MgRQ_MstSv_Sys_User_W6 { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", UserCode = "kien", UserPassword = "WRONG" }));
        Assert.False(badLogin.GetProperty("Success").GetBoolean());

        var okLogin = ParseResult(await ms.WA_MstSv_Sys_User_Login(new MgRQ_MstSv_Sys_User_W6 { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", UserCode = "kien", UserPassword = "123" }));
        Assert.True(okLogin.GetProperty("Success").GetBoolean());
        Assert.Equal("", okLogin.GetProperty("Data").GetProperty("Lst_MstSv_Sys_User")[0].GetProperty("UserPassword").GetString());

        Assert.True(ParseResult(await ms.WA_MstSv_Sys_User_GetAccessToken(new MgRQ_MstSv_Sys_User_W6 { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", UserCode = "kien", UserPassword = "123" })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await ms.WA_MstSv_Seq_Common_Get(new MgRQ_Seq_Common { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", SequenceType = "MSTSVSEQ" })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await ms.WA_MstSv_Inos_User_Activate(new MgRQ_MstSv_Inos_User { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Email = "kien@vinacore.vn" })).GetProperty("Success").GetBoolean());

        var orgCreate = ParseResult(await ms.WA_MstSv_Inos_Org_BuildAndCreate(new MgRQ_MstSv_Inos_Org
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            MstSv_Inos_Org = new MstSvInosOrg { InosOrgId = "ORG_W6", Name = "Tổ chức Wave 6", MST = "0106667778" }
        }));
        Assert.True(orgCreate.GetProperty("Success").GetBoolean());

        var slnRes = ParseResult(await ms.WA_MstSv_OrgInNetwork_GetByOrgIDSln(new MgRQ_MstSv_OrgInNetwork
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            MstSv_OrgInNetwork = new MstSvOrgInNetwork { OrgIDSln = "SLN_1001" }
        }));
        Assert.Equal(1, slnRes.GetProperty("Data").GetProperty("Lst_MstSv_OrgInNetwork").GetArrayLength());

        var sysOs = ParseResult(await ms.WA_Map_Network_SysOutSide_GetBySysOS(new MgRQ_Map_Network_SysOutSide
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Map_Network_SysOutSide = new MapNetworkSysOutSide { SysOSCode = "LQDMS" }
        }));
        Assert.Equal(1, sysOs.GetProperty("Data").GetProperty("Lst_Map_Network_SysOutSide").GetArrayLength());

        // 3. MGProductCenterController (unauthenticated rejected, authenticated ok)
        var unauthMgpc = AttachAuth(new MGProductCenterController(db, cfg), bearerToken: null);
        Assert.False(ParseResult(await unauthMgpc.Mst_Product_Get(new MgRQ_LQDMS_Product { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" })).GetProperty("Success").GetBoolean());

        var mgpc = AttachAuth(new MGProductCenterController(db, cfg));
        Assert.True(ParseResult(await mgpc.Mst_Product_Get(new MgRQ_LQDMS_Product { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await mgpc.WA_Mst_Customer_Get(new MgRQ_LQDMS_Customer { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" })).GetProperty("Success").GetBoolean());
    }

    [Fact]
    public async Task LQDMS_Lifecycle_And_MultiTenant_Isolation()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        // Seed another tenant's secret deal to verify multi-tenant isolation
        var otherOrgId = Guid.NewGuid();
        db.Orgs.Add(new Org { Id = otherOrgId, Name = "Tenant B", ApiKey = "gate_b" });
        await db.SaveChangesAsync();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        await using (var otherDb = new AppDbContext(opt, new TenantContext { OrgId = otherOrgId }))
        {
            otherDb.MstCustomerPotentials.Add(new MstCustomerPotential { OrgId = otherOrgId, DealCode = "DEAL_SECRET_TENANT_B", mc_CustomerName = "Secret B", DealStatus = "PENDING" });
            await otherDb.SaveChangesAsync();
        }

        var lq = AttachAuth(new LQDMSController(db, cfg));

        // 1. Geo & Master lookups
        Assert.True(ParseResult(await lq.WA_Mst_Area_Get(new MgRQ_LQDMS_Common { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await lq.WA_Mst_Province_Get(new MgRQ_LQDMS_Common { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await lq.WA_Mst_Partner_Get(new MgRQ_LQDMS_Common { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await lq.WA_Mst_CommissionPolicy_GetForOrder(new MgRQ_LQDMS_Common { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await lq.WA_Rpt_DebtSum_OfPartner(new MgRQ_LQDMS_Common { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" })).GetProperty("Success").GetBoolean());

        // 2. OrderSR Save -> Approve -> Generate
        var srSave = ParseResult(await lq.WA_Ord_OrderSR_Save(new MgRQ_LQDMS_Common
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Ord_OrderSR = new OrdOrderSR { CustomerName = "KH LQDMS W6", TotalValReceivables = 2000000 }
        }, null, null));
        Assert.True(srSave.GetProperty("Success").GetBoolean());
        var srNo = srSave.GetProperty("Data").GetProperty("Lst_Ord_OrderSR")[0].GetProperty("OrderSRNoSys").GetString()!;
        Assert.True(ParseResult(await lq.WA_Ord_OrderSR_Approve(new MgRQ_LQDMS_Common { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", orderNoSys = srNo }, null)).GetProperty("Success").GetBoolean());

        // 3. Mst_Customer_Potential Save -> Confirmed -> Search (must NOT leak Tenant B!)
        var dealSave = ParseResult(await lq.WA_Mst_Customer_Potential_Save(new MgRQ_LQDMS_Common
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Customer_Potential = new MstCustomerPotential { mc_CustomerName = "Khách tiềm năng W6", ValContractExpect = 15000000 },
            Lst_Mst_Customer_PotentialDtl = new List<MstCustomerPotentialDtl> { new() { ProductCode = "SP_001", ProductName = "Sản phẩm 01" } }
        }, null, null));
        Assert.True(dealSave.GetProperty("Success").GetBoolean());
        var dealCode = dealSave.GetProperty("Data").GetProperty("Lst_Mst_Customer_Potential")[0].GetProperty("DealCode").GetString()!;
        Assert.True(ParseResult(await lq.WA_Mst_Customer_Potential_Confirmed(new MgRQ_LQDMS_Common { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", dealCode = dealCode }, null)).GetProperty("Success").GetBoolean());

        var searchDeals = ParseResult(await lq.WA_Mst_Customer_Potential_Search(new MgRQ_LQDMS_Common { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        var deals = searchDeals.GetProperty("Data").GetProperty("Lst_Mst_Customer_Potential").EnumerateArray().Select(x => x.GetProperty("DealCode").GetString()).ToList();
        Assert.Contains(dealCode, deals);
        Assert.DoesNotContain("DEAL_SECRET_TENANT_B", deals);
    }
}
