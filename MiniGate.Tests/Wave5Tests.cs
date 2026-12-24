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
/// Kiểm thử đơn vị Wave 5 (8 controllers: ETemNN, GatewayCore, InBrandApp, InternalNews,
/// InvoiceInvoice, InvoiceInvoiceInput, InvoiceTempGroup, InvoiceTempInvoice)
/// và Audit Fix Queue Wave 4 (SysUser multi-tenant, Qinvoice AllocatedInv/Cancel/CANCELED/filters + 6 cột Dtl).
/// </summary>
public class Wave5Tests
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
    // A. Audit Fix Queue Wave 4 Tests
    // ========================================================================

    [Fact]
    public async Task Wave4AuditFix_SysUserMixGet_EnforcesMultiTenantIsolation()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        var otherOrgId = Guid.NewGuid();
        db.Orgs.Add(new Org { Id = otherOrgId, Name = "Other Tenant", ApiKey = "gate_other" });
        await db.SaveChangesAsync();

        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        await using (var otherDb = new AppDbContext(opt, new TenantContext { OrgId = otherOrgId }))
        {
            otherDb.SysUserAccounts.Add(new SysUserAccount
            {
                OrgId = otherOrgId,
                UserCode = "secret_other_tenant",
                UserName = "Other Tenant User",
                UserPassword = "secret",
                OrgID = "9999",
                FlagActive = "1"
            });
            await otherDb.SaveChangesAsync();
        }

        var su = AttachAuth(new SysUserController(db, cfg));
        var res = ParseResult(await su.WA_Mix_Sys_User_Get(new MgRQ_Sys_User_W4 { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        Assert.True(res.GetProperty("Success").GetBoolean());
        var list = res.GetProperty("Data").GetProperty("Lst_Sys_User").EnumerateArray()
            .Select(x => x.GetProperty("UserCode").GetString()).ToList();
        Assert.DoesNotContain("secret_other_tenant", list);
    }

    [Fact]
    public async Task Wave4AuditFix_Qinvoice_AllocatedCancelErrors_CANCELED_Filters_And_6DtlCols()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;
        var qi = AttachAuth(new QinvoiceController(db, cfg));

        // 1. Save PENDING invoice with 6 canonical Dtl columns & CustomerNNTBuyerName
        var saveRes = ParseResult(await qi.WA_MobileGate_Invoice_Invoice_Save(null, null, new MgRQ_Qinvoice_Invoice
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_Invoice = new InvoiceInvoice
            {
                MST = "0101234567", FormNo = "1", Sign = "C26TAA",
                CustomerNNTName = "Cty A", CustomerNNTBuyerName = "Nguyễn Văn Buyer",
                iti_InvoiceType = "01GTKT", SourceInvoiceCode = "SRC-99",
                CreateDTimeUTC = "2026-05-01 10:00:00", InvoiceDateUTC = "2026-05-01 10:00:00",
                TotalValInvoice = 1000000, TotalValVAT = 100000, TotalValPmt = 1100000
            },
            Lst_Invoice_InvoiceDtl = new List<InvoiceInvoiceDtl>
            {
                new()
                {
                    Idx = 1, SpecCode = "SP01", SpecName = "Sản phẩm 1", UnitPrice = 1000000, Qty = 1,
                    InvoiceDtlType = "HANGHOA", STT = "1", ii_FormNo = "1", ii_Sign = "C26TAA",
                    ii_InvoiceNo = "0000001", ii_InvoiceDateUTC = "2026-05-01"
                }
            }
        }));
        Assert.True(saveRes.GetProperty("Success").GetBoolean());
        var invCode = saveRes.GetProperty("Data").GetProperty("Lst_Invoice_Invoice")[0].GetProperty("InvoiceCode").GetString()!;
        var dtl = saveRes.GetProperty("Data").GetProperty("Lst_Invoice_InvoiceDtl")[0];
        Assert.Equal("HANGHOA", dtl.GetProperty("InvoiceDtlType").GetString());
        Assert.Equal("0000001", dtl.GetProperty("ii_InvoiceNo").GetString());

        // 2. Filter by CustomerNNTBuyerName + createDTimeUTCForm + invoiceType CSV + mST LIKE
        var qRes = ParseResult(await qi.WA_MobileGate_Invoice_Invoice_Search(new MgRQ_Qinvoice_Invoice
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            customerNNTName = "Buyer",
            createDTimeUTCForm = "2026-05-01 00:00:00",
            invoiceType = "01GTKT,02GTTT",
            mST = "1234567"
        }));
        Assert.True(qRes.GetProperty("Success").GetBoolean());
        Assert.Contains(qRes.GetProperty("Data").GetProperty("Lst_Invoice_Invoice").EnumerateArray(),
            x => x.GetProperty("InvoiceCode").GetString() == invCode);

        // 3. Cancel PENDING -> CANCELED, then AllocatedInv on CANCELED -> MgErr.Qinvoice_Invoice_AllocatedInv_NotAllow
        var cancelRes = ParseResult(await qi.WA_MobileGate_Invoice_Invoice_Cancel(null, null, new MgRQ_Qinvoice_Invoice
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_Invoice = new InvoiceInvoice { InvoiceCode = invCode }
        }));
        Assert.True(cancelRes.GetProperty("Success").GetBoolean());
        Assert.Equal("CANCELED", cancelRes.GetProperty("Data").GetProperty("Lst_Invoice_Invoice")[0].GetProperty("InvoiceStatus").GetString());

        var allocCanceled = ParseResult(await qi.WA_MobileGate_Invoice_Invoice_AllocatedInv(null, null, new MgRQ_Qinvoice_Invoice
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_Invoice = new InvoiceInvoice { InvoiceCode = invCode }
        }));
        Assert.False(allocCanceled.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Qinvoice_Invoice_AllocatedInv_NotAllow, allocCanceled.GetProperty("ErrorData").GetProperty("ErrorCode").GetString());

        // 4. Cannot cancel ISSUED invoice -> MgErr.Qinvoice_Invoice_Cancel
        var inv2 = ParseResult(await qi.WA_MobileGate_Invoice_Invoice_Save(null, null, new MgRQ_Qinvoice_Invoice
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_Invoice = new InvoiceInvoice { MST = "0101234567", CustomerNNTName = "Cty B", TotalValPmt = 500000 }
        }));
        var code2 = inv2.GetProperty("Data").GetProperty("Lst_Invoice_Invoice")[0].GetProperty("InvoiceCode").GetString()!;
        Assert.True(ParseResult(await qi.WA_MobileGate_Invoice_Invoice_Issued(null, null, new MgRQ_Qinvoice_Invoice
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_Invoice = new InvoiceInvoice { InvoiceCode = code2 }
        })).GetProperty("Success").GetBoolean());

        var cancelIssued = ParseResult(await qi.WA_MobileGate_Invoice_Invoice_Cancel(null, null, new MgRQ_Qinvoice_Invoice
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_Invoice = new InvoiceInvoice { InvoiceCode = code2 }
        }));
        Assert.False(cancelIssued.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Qinvoice_Invoice_Cancel, cancelIssued.GetProperty("ErrorData").GetProperty("ErrorCode").GetString());
    }

    // ========================================================================
    // B. Wave 5 Controller Tests
    // ========================================================================

    [Fact]
    public async Task ETemNN_EventSave_AntiWipe_And_ELTS_Search_And_AuthGuard()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        // Negative: unauthenticated fails
        var unauth = AttachAuth(new ETemNNController(db, cfg), bearerToken: null);
        Assert.False(ParseResult(await unauth.WA_Event_Event_Get(new MgRQ_Event_Event())).GetProperty("Success").GetBoolean());

        var et = AttachAuth(new ETemNNController(db, cfg));
        var save = ParseResult(await et.WA_Event_Event_Save(new MgRQ_Event_Event
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Event_Event = new EventEvent { CTECode = "CTE_HARVEST", GLNOrgCode = "8930000001001", Remark = "Đợt thu hoạch 1" },
            Lst_Event_EventSpec = new List<EventEventSpec> { new() { KDECode = "KDE_LOT_NO", KDEValue = "LOT-W5-01" } }
        }, null));
        Assert.True(save.GetProperty("Success").GetBoolean());
        var evtNo = save.GetProperty("Data").GetProperty("Lst_Event_Event")[0].GetProperty("EventNo").GetString()!;

        // Partial update without Lst_Event_EventSpec must NOT wipe specs
        var upd = ParseResult(await et.WA_Event_Event_Save(new MgRQ_Event_Event
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Event_Event = new EventEvent { EventNo = evtNo, Remark = "Cập nhật ghi chú" }
        }, null));
        Assert.True(upd.GetProperty("Success").GetBoolean());
        Assert.Equal(1, upd.GetProperty("Data").GetProperty("Lst_Event_EventSpec").GetArrayLength());

        // ELTS + Blockchain + Master queries
        var elts = ParseResult(await et.WA_ELTS_Event_Event_Search(new MgRQ_ELTS_Event_Event_Search { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", QueryString = evtNo, FlagIsGetKDE = "1" }));
        Assert.True(elts.GetProperty("Success").GetBoolean());
        Assert.Equal(1, elts.GetProperty("Data").GetProperty("Lst_Event_Event").GetArrayLength());

        var bl = ParseResult(await et.WA_eTemNN_BlockChain_GetLog(new MgRQ_BLEventLog { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", EventNo = evtNo }));
        Assert.True(bl.GetProperty("Data").GetProperty("Lst_BLEventLog").GetArrayLength() >= 1);
    }

    [Fact]
    public async Task GatewayCore_Security_EmptyPassword_Blacklist_And_Lifecycle()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;
        var ec = AttachAuth(new GatewayCoreController(db, cfg));

        // 1. Negative: empty password rejected
        var emptyLogin = ParseResult(await ec.Inos_RequestToken(new MgRQ_Inos_Sys_User { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", UserCode = "kien", Password = "" }));
        Assert.False(emptyLogin.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.GatewayCore_Inos_RequestToken, emptyLogin.GetProperty("ErrorData").GetProperty("ErrorCode").GetString());

        // 2. Negative: blacklisted user blocked
        var blk = ParseResult(await ec.WA_Mst_UserBlackList_Save(new MgRQ_Mst_UserBlackList
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_UserBlackList = new MstUserBlackList { UserCode = "baduser", UserName = "Bad", UserPassword = "secret", FlagActive = "1" }
        }, null));
        Assert.True(blk.GetProperty("Success").GetBoolean());
        Assert.Equal("", blk.GetProperty("Data").GetProperty("Lst_Mst_UserBlackList")[0].GetProperty("UserPassword").GetString());

        db.InosUserProfiles.Add(new InosUserProfile { InosUserId = "INOS-BAD", UserCode = "baduser", Password = "123", FlagActive = "1", OrgID = "1001" });
        await db.SaveChangesAsync();
        Assert.False(ParseResult(await ec.Inos_RequestToken(new MgRQ_Inos_Sys_User { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", UserCode = "baduser", Password = "123" })).GetProperty("Success").GetBoolean());

        // 3. Positive: Register -> Activate -> RequestToken -> InitToken -> EditProfile -> Firebase
        var reg = ParseResult(await ec.Inos_RegisterMobile(new MgRQ_InosCreateUserModel { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", UserCode = "mob01", Name = "Mobile 01", Password = "p123", VerificationCode = "654321" })); // mã tự đặt bị bỏ qua, máy chủ sinh mã khác
        Assert.True(reg.GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await ec.Inos_ActivateMobile(new MgRQ_InosUser { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", UserCode = "mob01", Code = (await db.InosUserProfiles.AsNoTracking().FirstAsync(x => x.UserCode == "mob01")).VerificationCode })).GetProperty("Success").GetBoolean());

        var tok = ParseResult(await ec.Inos_RequestToken(new MgRQ_Inos_Sys_User { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", UserCode = "mob01", Password = "p123" }));
        Assert.True(tok.GetProperty("Success").GetBoolean());
        var rt = tok.GetProperty("Data").GetProperty("RefreshToken").GetString()!;

        var refreshed = ParseResult(await ec.Inos_InitToken(new MgRQ_Inos_Sys_User { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Refresh_token = rt }));
        Assert.True(refreshed.GetProperty("Success").GetBoolean());

        var fbAdd = ParseResult(await ec.Inos_RegisterFirebaseAccount(new MgRQ_Inos_Notification { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", SolutionCode = "INBRAND", FbKey = "fcm_w5_01" }));
        Assert.Equal(1, fbAdd.GetProperty("Data").GetProperty("Inos_Return").GetInt32());
    }

    [Fact]
    public async Task InBrandApp_And_InternalNews_RoundTrips()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        var iba = AttachAuth(new InBrandAppController(db, cfg));
        var seq = ParseResult(await iba.WA_Seq_Common_GetoderSOEUNoSys(new MgRQ_Seq_Common { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        Assert.True(seq.GetProperty("Success").GetBoolean());

        var saveEu = ParseResult(await iba.WA_Ord_OrderSOEndUser_Save(new MgRQ_Ord_OrderSOEndUser
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Ord_OrderSOEndUser = new OrdOrderSOEndUser { UserCodeOwner = "kien", Remark = "Đơn Wave 5" }
        }, null));
        Assert.True(saveEu.GetProperty("Success").GetBoolean());
        var euNo = saveEu.GetProperty("Data").GetProperty("Lst_Ord_OrderSOEndUser")[0].GetProperty("OrderSOEUNoSys").GetString()!;

        var getEu = ParseResult(await iba.WA_Ord_OrderSOEndUser_Get(new MgRQ_Ord_OrderSOEndUser { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", orderSOEUNoSys = euNo }));
        Assert.Equal(1, getEu.GetProperty("Data").GetProperty("Lst_Ord_OrderSOEndUser").GetArrayLength());

        // Negative: invalid PIN on UpdPhoneNoUserFromPIN
        var badPin = ParseResult(await iba.WA_RptSv_InvID_UpdPhoneNoUserFromPIN(new MgRQ_InvID_UpdWarrantyDateStartFromPIN
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", idNo = "NONEXISTENT_ID", pin = "WRONG"
        }));
        Assert.False(badPin.GetProperty("Success").GetBoolean());

        // InternalNews
        var news = AttachAuth(new InternalNewsController(db, cfg));
        var catRes = ParseResult(await news.WA_Mst_CategoryNews_Search(new MgRQ_Mst_CategoryNews { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        Assert.True(catRes.GetProperty("Data").GetProperty("Lst_Mst_CategoryNews").GetArrayLength() >= 2);
        var artRes = ParseResult(await news.WA_Mst_InternalNews_Get(new MgRQ_Mst_InternalNews { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", internalNewsCode = "NEWS20260001" }, null, null));
        Assert.Equal(1, artRes.GetProperty("Data").GetProperty("Lst_Mst_InternalNews").GetArrayLength());
    }

    [Fact]
    public async Task InvoiceWave5_4Controllers_Lifecycle_And_Guards()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        // 1. InvoiceInvoiceController
        var ii = AttachAuth(new InvoiceInvoiceController(db, cfg));
        var root = ParseResult(await ii.WA_Invoice_Invoice_Save_Root(new MgRQ_Qinvoice_Invoice
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_Invoice = new InvoiceInvoice { MST = "0101234567", CustomerNNTName = "Khách W5", TotalValPmt = 1100000 }
        }));
        Assert.True(root.GetProperty("Success").GetBoolean());
        var invCode = root.GetProperty("Data").GetProperty("Lst_Invoice_Invoice")[0].GetProperty("InvoiceCode").GetString()!;

        Assert.True(ParseResult(await ii.WA_Invoice_Invoice_AllocatedInv(new MgRQ_Qinvoice_Invoice { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", invoiceCode = invCode })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await ii.WA_Invoice_Invoice_Approved(new MgRQ_Qinvoice_Invoice { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", invoiceCode = invCode })).GetProperty("Success").GetBoolean());

        // Negative: cannot delete APPROVED (only ISSUED can be deleted)
        var delApproved = ParseResult(await ii.WA_Invoice_Invoice_Deleted(new MgRQ_Qinvoice_Invoice { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", invoiceCode = invCode }));
        Assert.False(delApproved.GetProperty("Success").GetBoolean());

        Assert.True(ParseResult(await ii.WA_Invoice_Invoice_Issued(new MgRQ_Qinvoice_Invoice { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", invoiceCode = invCode })).GetProperty("Success").GetBoolean());

        // Negative: cannot cancel ISSUED; Positive: can delete ISSUED
        var cancelIssued = ParseResult(await ii.WA_Invoice_Invoice_Cancel(new MgRQ_Qinvoice_Invoice { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", invoiceCode = invCode }));
        Assert.False(cancelIssued.GetProperty("Success").GetBoolean());
        var delIssued = ParseResult(await ii.WA_Invoice_Invoice_Deleted(new MgRQ_Qinvoice_Invoice { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", invoiceCode = invCode }));
        Assert.True(delIssued.GetProperty("Success").GetBoolean());

        // 2. InvoiceInvoiceInputController
        var iii = AttachAuth(new InvoiceInvoiceInputController(db, cfg));
        var saveIn = ParseResult(await iii.WA_Invoice_InvoiceInput_Save(new MgRQ_Qinvoice_InvoiceInput
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_InvoiceInput = new InvoiceInvoiceInput { MST = "0101234567", InvoiceNo = "999", CustomerNNTName = "NCC W5", TotalValPmt = 550000 }
        }));
        Assert.True(saveIn.GetProperty("Success").GetBoolean());
        var inCode = saveIn.GetProperty("Data").GetProperty("Lst_Invoice_InvoiceInput")[0].GetProperty("InvoiceCode").GetString()!;
        Assert.True(ParseResult(await iii.WA_Invoice_InvoiceInput_Delete(new MgRQ_Qinvoice_InvoiceInput { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", invoiceCode = inCode })).GetProperty("Success").GetBoolean());

        // 3. InvoiceTempGroupController (create + duplicate guard + partial update anti-wipe)
        var itg = AttachAuth(new InvoiceTempGroupController(db, cfg));
        var tgCreate = ParseResult(await itg.WA_Invoice_TempGroup_Create(new MgRQ_Invoice_TempGroup
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_TempGroup = new InvoiceTempGroup { InvoiceTGroupCode = "TG_W5", InvoiceTGroupName = "Nhóm W5", MST = "0101234567" },
            Lst_Invoice_TempGroupField = new List<InvoiceTempGroupField> { new() { DBFieldName = "InvoiceCF2", icf_InvoiceCustomFieldName = "Số PO" } }
        }));
        Assert.True(tgCreate.GetProperty("Success").GetBoolean());
        var dupTg = ParseResult(await itg.WA_Invoice_TempGroup_Create(new MgRQ_Invoice_TempGroup
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_TempGroup = new InvoiceTempGroup { InvoiceTGroupCode = "TG_W5", InvoiceTGroupName = "Dup" }
        }));
        Assert.False(dupTg.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Invoice_TempGroup_Exist, dupTg.GetProperty("Data").GetProperty("c_K_DT_Sys").GetProperty("Lst_c_K_DT_SysInfo")[0].GetProperty("ErrorCode").GetString());

        var tgUpd = ParseResult(await itg.WA_Invoice_TempGroup_Update(new MgRQ_Invoice_TempGroup
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_TempGroup = new InvoiceTempGroup { InvoiceTGroupCode = "TG_W5", InvoiceTGroupName = "Nhóm W5 Updated" }
        }));
        Assert.True(tgUpd.GetProperty("Success").GetBoolean());
        Assert.Equal(1, tgUpd.GetProperty("Data").GetProperty("Lst_Invoice_TempGroupField").GetArrayLength());

        // 4. InvoiceTempInvoiceController (save -> upd qty -> issued -> cancel + guard)
        var iti = AttachAuth(new InvoiceTempInvoiceController(db, cfg));
        var tSave = ParseResult(await iti.WA_Invoice_TempInvoice_Save(new MgRQ_Invoice_TempInvoice
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_TempInvoice = new InvoiceTempInvoice { TInvoiceCode = "TPL_W5", TInvoiceName = "Mẫu W5", FormNo = "1", Sign = "C26TWW", MST = "0101234567" }
        }));
        Assert.True(tSave.GetProperty("Success").GetBoolean());

        // Negative: cancel PENDING fails
        var badCancel = ParseResult(await iti.WA_Invoice_TempInvoice_Cancel(new MgRQ_Invoice_TempInvoice { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", tInvoiceCode = "TPL_W5" }));
        Assert.False(badCancel.GetProperty("Success").GetBoolean());

        Assert.True(ParseResult(await iti.WA_Invoice_TempInvoice_UpdQtyInvoiceNo(new MgRQ_Invoice_TempInvoice
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_TempInvoice = new InvoiceTempInvoice { TInvoiceCode = "TPL_W5", StartInvoiceNo = 1, EndInvoiceNo = 500 }
        })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await iti.WA_Invoice_TempInvoice_Issued(new MgRQ_Invoice_TempInvoice { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", tInvoiceCode = "TPL_W5" })).GetProperty("Success").GetBoolean());
        var okCancel = ParseResult(await iti.WA_Invoice_TempInvoice_Cancel(new MgRQ_Invoice_TempInvoice { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", tInvoiceCode = "TPL_W5" }));
        Assert.True(okCancel.GetProperty("Success").GetBoolean());
        Assert.Equal("CANCEL", okCancel.GetProperty("Data").GetProperty("Lst_Invoice_TempInvoice")[0].GetProperty("TInvoiceStatus").GetString());
    }
}
