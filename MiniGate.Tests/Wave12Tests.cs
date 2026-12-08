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

public class Wave12Tests
{
    private static (AppDbContext db, IConfiguration cfg, SqliteConnection conn) CreateEnv(Guid orgId, SqliteConnection? shared = null)
    {
        var conn = shared ?? new SqliteConnection("DataSource=:memory:");
        if (conn.State != System.Data.ConnectionState.Open) conn.Open();

        var opts = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var orgCtx = new TenantContext { OrgId = orgId };
        var db = new AppDbContext(opts, orgCtx);
        if (shared == null)
        {
            db.Database.EnsureCreated();
            Seeder.SeedAsync(db).GetAwaiter().GetResult();
        }
        var cfg = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Biz_GwUserCode"] = "GW_USER",
                ["Biz_GwPassword"] = "GW_PASSWORD",
                ["ApiKey"] = "test-key"
            })
            .Build();
        return (db, cfg, conn);
    }

    private static T AttachAuth<T>(T ctrl, string token = "gk_demo_mobile", string orgId = "1001", bool withAuth = true) where T : Controller
    {
        var http = new DefaultHttpContext();
        if (withAuth && !string.IsNullOrEmpty(token))
        {
            http.Request.Headers["Authorization"] = $"Bearer {token}";
            http.Request.Headers["Token"] = token;
        }
        http.Request.Headers["OrgId"] = orgId;
        ctrl.ControllerContext = new ControllerContext { HttpContext = http };
        return ctrl;
    }

    private static JsonElement ParseResult(IActionResult res)
    {
        object? val = res switch
        {
            JsonResult jr => jr.Value,
            ObjectResult or => or.Value,
            _ => throw new Xunit.Sdk.XunitException($"Unexpected IActionResult type: {res.GetType().Name}")
        };
        var json = JsonSerializer.Serialize(val);
        return JsonDocument.Parse(json).RootElement;
    }

    private static string? GetSysErrCode(JsonElement root)
    {
        if (root.TryGetProperty("Data", out var data) && data.TryGetProperty("c_K_DT_Sys", out var sys))
        {
            if (sys.TryGetProperty("Lst_c_K_DT_SysInfo", out var infos) && infos.GetArrayLength() > 0)
                return infos[0].GetProperty("ErrorCode").GetString();
        }
        return null;
    }

    [Fact]
    public async Task Wave12_All11Controllers_42Actions_RoundTrip_And_MigrateAuto()
    {
        var orgId = TenantContext.DefaultOrgId;
        var (db, cfg, conn) = CreateEnv(orgId);
        await using var _db = db;
        await using var _conn = conn;

        // Idempotent migration check with Wave 12 tables
        await Seeder.MigrateSqliteAutoAsync(db);

        // 1. ReportController (3 POST actions)
        var rpt = AttachAuth(new ReportController(db, cfg));
        var rptUsed = ParseResult(await rpt.WA_Rpt_InvoiceInvoice_ResultUsed(new MgRQ_Rpt_InvoiceInvoice_ResultUsed
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", MST = "0101234567"
        }));
        Assert.True(rptUsed.GetProperty("Success").GetBoolean());
        Assert.True(rptUsed.GetProperty("Data").GetProperty("Lst_Rpt_InvoiceInvoice_ResultUsed").GetArrayLength() >= 1);

        var rptDash = ParseResult(await rpt.WA_Rpt_InvoiceForDashboard(new MgRQ_Rpt_InvoiceForDashboard
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD"
        }));
        Assert.True(rptDash.GetProperty("Success").GetBoolean());

        var rptSum = ParseResult(await rpt.WA_Rpt_InvoiceSummary_01(new MgRQ_Rpt_InvoiceSummary_01
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", MST = "0101234567"
        }));
        Assert.True(rptSum.GetProperty("Success").GetBoolean());

        // 2. ReportServerController (5 POST actions)
        var rsv = AttachAuth(new ReportServerController(db, cfg));
        Assert.True(ParseResult(await rsv.WA_RptSv_Invoice_Invoice_Get(new MgRQ_Qinvoice_Invoice { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await rsv.WA_RptSv_Invoice_Invoice_GetByMST(new MgRQ_Qinvoice_Invoice { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Invoice_Invoice = new InvoiceInvoice { MST = "0101234567" } })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await rsv.WA_RptSv_Mst_NNT_Get(new MgRQ_Mst_NNT { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await rsv.WA_RptSv_MstSv_Inos_Org_Get(new MgRQ_MstSv_Inos_Org { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await rsv.WA_RptSv_MstSv_Inos_User_Get(new MgRQ_MstSv_Inos_User { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" })).GetProperty("Success").GetBoolean());

        // 3. RptSvInosLicOrderCommissionController (6 POST actions)
        var cms = AttachAuth(new RptSvInosLicOrderCommissionController(db, cfg));
        var cmsSave = ParseResult(await cms.WA_RptSv_InosLicOrder_Commission_Save(new MgRQ_RptSv_InosLicOrder_Commission
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Lst_RptSv_InosLicOrder_Commission = new List<RptSvInosLicOrderCommission>
            {
                new()
                {
                    OrderId = "ORD_CMS_W12", DLCode = "DL_HN_01", MST = "0101234567",
                    InosLicOrderOrgName = "Cong ty W12", InosLicOrderTotalCost = 1200000,
                    Presenter1 = "REF_W12", CommissionPresenter1 = 120000,
                    Telesale = "TEL_W12", CommissionTelesale = 60000,
                    Remark = "Initial W12 note"
                }
            }
        }));
        Assert.True(cmsSave.GetProperty("Success").GetBoolean());

        var cmsGet = ParseResult(await cms.WA_RptSv_InosLicOrder_Commission_Get(new MgRQ_RptSv_InosLicOrder_Commission
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            RptSv_InosLicOrder_Commission = new MgRptSv_InosLicOrder_CommissionFilter { OrderId = "ORD_CMS_W12" }
        }));
        Assert.Equal(1, cmsGet.GetProperty("Data").GetProperty("Lst_RptSv_InosLicOrder_Commission").GetArrayLength());

        var cmsUpd = ParseResult(await cms.WA_RptSv_InosLicOrder_Commission_Update(new MgRQ_RptSv_InosLicOrder_Commission
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Ft_Cols_Upd = "RptSv_InosLicOrder_Commission.Remark",
            RptSv_InosLicOrder_Commission = new MgRptSv_InosLicOrder_CommissionFilter { OrderId = "ORD_CMS_W12", Remark = "Updated note" }
        }));
        Assert.True(cmsUpd.GetProperty("Success").GetBoolean());

        var cmsApprove = ParseResult(await cms.WA_RptSv_InosLicOrder_Commission_Approve(new MgRQ_RptSv_InosLicOrder_Commission
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Lst_RptSv_InosLicOrder_Commission = new List<RptSvInosLicOrderCommission> { new() { OrderId = "ORD_CMS_W12" } }
        }));
        Assert.True(cmsApprove.GetProperty("Success").GetBoolean());
        Assert.Equal("APPROVE", cmsApprove.GetProperty("Data").GetProperty("Lst_RptSv_InosLicOrder_Commission")[0].GetProperty("CommissionStatus").GetString());

        var cmsSum = ParseResult(await cms.WA_OS_RptSv_InosLicOrderCommission_SumByRefCode(new MgRQ_RptSv_InosLicOrder_Commission
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Lst_RefCode = new List<string> { "REF_W12" }
        }));
        Assert.True(cmsSum.GetProperty("Success").GetBoolean());
        Assert.Equal(120000, cmsSum.GetProperty("Data").GetProperty("Lst_RptSv_InosLicOrder_Commission")[0].GetProperty("CommissionVal").GetDouble());

        var cmsDtl = ParseResult(await cms.WA_OS_RptSv_InosLicOrderCommissionDtl_SumByRefCode(new MgRQ_RptSv_InosLicOrder_Commission
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            RptSv_InosLicOrder_Commission = new MgRptSv_InosLicOrder_CommissionFilter { RefCode = "REF_W12" }
        }));
        Assert.True(cmsDtl.GetProperty("Success").GetBoolean());
        Assert.Equal(1, cmsDtl.GetProperty("Data").GetProperty("Lst_RptSv_InosLicOrder_Commission").GetArrayLength());

        // 4. RptSvRptInvoiceSummary01Controller (2 POST actions)
        var sum01 = AttachAuth(new RptSvRptInvoiceSummary01Controller(db, cfg));
        var sumAdd = ParseResult(await sum01.WA_RptSv_Rpt_InvoiceSummary_01_Add(new MgRQ_RptSv_Rpt_InvoiceSummary_01
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            RptSv_Rpt_InvoiceSummary_01 = new RptSvRptInvoiceSummary01
            {
                Month = "2025-11", MST = "0101234567", FormNo = "1/001", Sign = "AA/25E",
                InvoiceType = "01GTKT", NNTFullName = "Demo W12", TotalIssued = 500, TotalUsed = 42
            }
        }));
        Assert.True(sumAdd.GetProperty("Success").GetBoolean());

        var sumGet = ParseResult(await sum01.WA_RptSv_Rpt_InvoiceSummary_01_Get(new MgRQ_RptSv_Rpt_InvoiceSummary_01
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            RptSv_Rpt_InvoiceSummary_01 = new RptSvRptInvoiceSummary01 { Month = "2025-11", MST = "0101234567" }
        }));
        Assert.Equal(1, sumGet.GetProperty("Data").GetProperty("Lst_RptSv_Rpt_InvoiceSummary_01").GetArrayLength());

        // 5. OSInosController (15 POST actions)
        var osi = AttachAuth(new OSInosController(db, cfg));
        Assert.True(ParseResult(await osi.WA_OS_Inos_Package_Get(new MgRQ_OS_Inos_Package { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await osi.WA_RptSv_OS_Inos_Package_Get(new MgRQ_OS_Inos_Package { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" })).GetProperty("Success").GetBoolean());

        var orgCreate = ParseResult(await osi.WA_OS_Inos_Org_Create(new MgRQ_OS_Inos_Org
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            OS_Inos_Org = new OSInosOrg { Name = "W12 Inos Org", BizType = "TNHH", BizField = "CNTT", Email = "orgw12@vinacore.vn" }
        }));
        Assert.True(orgCreate.GetProperty("Success").GetBoolean());

        var myOrgs = ParseResult(await osi.WA_OS_Inos_Org_GetMyOrgList(new MgRQ_OS_Inos_Org { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        Assert.True(myOrgs.GetProperty("Data").GetProperty("Lst_OS_Inos_Org").GetArrayLength() >= 2);

        var orgLic = ParseResult(await osi.WA_OS_Inos_OrgLicense_GetAndSave(new MgRQ_OS_Inos_OrgLicense
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            OS_Inos_OrgLicense = new OSInosOrgLicense { OrgID = "1001", PackageId = "2", LicStatus = "1" }
        }));
        Assert.True(orgLic.GetProperty("Success").GetBoolean());

        var orgSln = ParseResult(await osi.WA_OS_Inos_OrgSolution_GetAndSave(new MgRQ_OS_Inos_OrgSolution
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            OS_Inos_OrgSolution = new OSInosOrgSolution { OrgID = "1001", SolutionCode = "W12_SLN", Name = "W12 Solution" },
            OS_Inos_Modules = new OSInosModule { OrgID = "1001", ModulesCode = "W12_MOD", ModulesCount = 100 }
        }));
        Assert.True(orgSln.GetProperty("Success").GetBoolean());

        var sendVer = ParseResult(await osi.WA_OS_Inos_SendEmailVerificationEmail(new MgRQ_VerificationEmail
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            VerificationEmail = new MgVerificationEmailDto { email = "verify_w12@vinacore.vn" }
        }));
        Assert.True(sendVer.GetProperty("Success").GetBoolean());

        var verRec = await db.OSVerificationEmails.OrderByDescending(x => x.Id).FirstAsync(x => x.email == "verify_w12@vinacore.vn");
        var verRes = ParseResult(await osi.WA_OS_Inos_VerifyEmail(new MgRQ_VerificationEmail
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            VerificationEmail = new MgVerificationEmailDto { email = "verify_w12@vinacore.vn", code = verRec.code }
        }));
        Assert.True(verRes.GetProperty("Success").GetBoolean());

        var usrCreate = ParseResult(await osi.WA_OS_Inos_User_Create(new MgRQ_OS_Inos_User
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            OS_Inos_User = new MgOS_Inos_UserInput { Email = "w12user@vinacore.vn", Name = "W12 User", Password = "Secret!123", VerificationCode = verRec.code }
        }));
        Assert.True(usrCreate.GetProperty("Success").GetBoolean());
        // [JsonIgnore] strips Password and VerificationCode
        var createdUsrJson = usrCreate.GetProperty("Data").GetProperty("Lst_OS_Inos_User")[0];
        Assert.False(createdUsrJson.TryGetProperty("Password", out _));
        Assert.False(createdUsrJson.TryGetProperty("VerificationCode", out _));

        var dc1 = ParseResult(await osi.WA_OS_Inos_OrderService_GetDiscountCode(new MgRQ_OS_Inos_LicOrder
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Inos_LicOrder = new MgInos_LicOrderDto { DiscountCode = "SALE10" }
        }));
        Assert.True(dc1.GetProperty("Success").GetBoolean());
        var dc2 = ParseResult(await osi.WA_RptSv_OS_Inos_OrderService_GetDiscountCode(new MgRQ_OS_Inos_LicOrder
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Inos_LicOrder = new MgInos_LicOrderDto { DiscountCode = "SALE10" }
        }));
        Assert.True(dc2.GetProperty("Success").GetBoolean());

        var pkg = await db.OSInosPackages.FirstAsync();
        var ord1 = ParseResult(await osi.WA_OS_Inos_OrderService_CreateOrder(new MgRQ_OS_Inos_LicOrder
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Inos_LicOrder = new MgInos_LicOrderDto
            {
                OrgId = "1001", DiscountCode = "SALE10",
                Inos_DetailList = new List<MgInos_LicOrderDetailDto> { new() { PackageId = pkg.Id, OrderType = MgInos_LicOrderTypes.RegisterLic } }
            }
        }));
        Assert.True(ord1.GetProperty("Success").GetBoolean());
        var ordId1 = ord1.GetProperty("Data").GetProperty("Inos_LicOrder").GetProperty("Id").GetInt32();

        var ord2 = ParseResult(await osi.WA_RptSv_OS_Inos_OrderService_CreateOrder(new MgRQ_OS_Inos_LicOrder
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Inos_LicOrder = new MgInos_LicOrderDto
            {
                OrgId = "1001",
                Inos_DetailList = new List<MgInos_LicOrderDetailDto> { new() { PackageId = pkg.Id, OrderType = MgInos_LicOrderTypes.RegisterLic } }
            }
        }));
        Assert.True(ord2.GetProperty("Success").GetBoolean());
        var ordId2 = ord2.GetProperty("Data").GetProperty("Inos_LicOrder").GetProperty("Id").GetInt32();

        Assert.True(ParseResult(await osi.WA_OS_Inos_OrderService_CheckOrderStatus(new MgRQ_OS_Inos_LicOrder
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Inos_LicOrder = new MgInos_LicOrderDto { Id = ordId1 }
        })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await osi.WA_RptSv_OS_Inos_OrderService_CheckOrderStatus(new MgRQ_OS_Inos_LicOrder
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Inos_LicOrder = new MgInos_LicOrderDto { Id = ordId2 }
        })).GetProperty("Success").GetBoolean());

        // 6 & 7. OS3A_TVAN_InvoiceInvoiceController (2 POST) + OSSysController (1 POST)
        var os3a = AttachAuth(new OS3A_TVAN_InvoiceInvoiceController(db, cfg));
        var os3aGet = ParseResult(await os3a.WA_OS3A_TVAN_InvoiceInvoice_Get(new MgRQ_OS3A_TVAN_Invoice_Invoice
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", MST = "0101234567"
        }));
        Assert.True(os3aGet.GetProperty("Success").GetBoolean());

        var seedInv = await db.InvoiceInvoices.FirstAsync();
        var os3aPush = ParseResult(await os3a.WA_OS3A_Invoice_Invoice_Issued_UpdFlagPushOutSite(new MgRQ_OS3A_TVAN_Invoice_Invoice
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", InvoiceCode = seedInv.InvoiceCode
        }));
        Assert.True(os3aPush.GetProperty("Success").GetBoolean());
        Assert.Equal("1", (await db.InvoiceInvoices.AsNoTracking().FirstAsync(x => x.InvoiceCode == seedInv.InvoiceCode)).FlagPushOutSite);

        var ossys = AttachAuth(new OSSysController(db, cfg));
        var osDel = ParseResult(await ossys.WA_OS_Sys_AT_3A_Invoice_Delete(new MgRQ_Qinvoice_Invoice
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_Invoice = new InvoiceInvoice { InvoiceCode = seedInv.InvoiceCode }
        }));
        Assert.True(osDel.GetProperty("Success").GetBoolean());
        Assert.Equal("1", (await db.InvoiceInvoices.AsNoTracking().FirstAsync(x => x.InvoiceCode == seedInv.InvoiceCode)).FlagDeleteOutSite);

        // 8. OSInvoiceInvoiceTempController (4 POST)
        var tmpCtrl = AttachAuth(new OSInvoiceInvoiceTempController(db, cfg));
        var tmpSave = ParseResult(await tmpCtrl.WA_OS_Invoice_InvoiceTemp_Save(new MgRQ_OS_Invoice_InvoiceTemp
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            OS_Invoice_InvoiceTemp = new OSInvoiceInvoiceTemp
            {
                InvoiceCode = "OSTMP_W12", MST = "0101234567", RefNo = "REF_W12", FormNo = "1/001", Sign = "AA/26E",
                CustomerNNTName = "Khach W12", TotalValInvoice = 500000, TotalValVAT = 50000, TotalValPmt = 550000
            },
            Lst_OS_Invoice_InvoiceTempDtl = new List<OSInvoiceInvoiceTempDtl>
            {
                new() { Idx = 1, SpecCode = "SP_W12", SpecName = "DV W12", Qty = 1, UnitPrice = 500000, ValInvoice = 500000, ValTax = 50000 }
            }
        }));
        Assert.True(tmpSave.GetProperty("Success").GetBoolean());

        var tmpSign = ParseResult(await tmpCtrl.WA_OS_Invoice_InvoiceTemp_UpdMultiSignStatus(new MgRQ_OS_Invoice_InvoiceTemp
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Lst_OS_Invoice_InvoiceTemp = new List<OSInvoiceInvoiceTemp> { new() { InvoiceCode = "OSTMP_W12", SignStatus = "SIGNED" } }
        }));
        Assert.True(tmpSign.GetProperty("Success").GetBoolean());
        var signedRow = await db.OSInvoiceInvoiceTemps.AsNoTracking().FirstAsync(x => x.InvoiceCode == "OSTMP_W12");
        Assert.Equal("SIGNED", signedRow.SignStatus);
        Assert.Equal("Khach W12", signedRow.CustomerNNTName);

        var tmpGet = ParseResult(await tmpCtrl.WA_OS_Invoice_InvoiceTemp_Get(new MgRQ_OS_Invoice_InvoiceTemp
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            OS_Invoice_InvoiceTemp = new OSInvoiceInvoiceTemp { InvoiceCode = "OSTMP_W12" }
        }));
        Assert.Equal(1, tmpGet.GetProperty("Data").GetProperty("Lst_OS_Invoice_InvoiceTemp").GetArrayLength());
        Assert.Equal(1, tmpGet.GetProperty("Data").GetProperty("Lst_OS_Invoice_InvoiceTempDtl").GetArrayLength());

        var tmpDel = ParseResult(await tmpCtrl.WA_OS_Invoice_InvoiceTemp_Delete(new MgRQ_OS_Invoice_InvoiceTemp
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            OS_Invoice_InvoiceTemp = new OSInvoiceInvoiceTemp { InvoiceCode = "OSTMP_W12" }
        }));
        Assert.True(tmpDel.GetProperty("Success").GetBoolean());
        Assert.False(await db.OSInvoiceInvoiceTemps.AsNoTracking().AnyAsync(x => x.InvoiceCode == "OSTMP_W12"));

        // 9. OS_MstSvTVAN20_MstSvSeqCommonController (1 POST)
        var seqCtrl = AttachAuth(new OS_MstSvTVAN20_MstSvSeqCommonController(db, cfg));
        var seqRes = ParseResult(await seqCtrl.WA_OS_MstSvTVAN20_MstSv_Seq_Common_Get(new MgRQ_OS_MstSvTVAN20_MstSv_Seq_Common
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Seq_Common = new MgOS_MstSvTVAN20_MstSv_Seq_Common { SequenceType = "INV_W12", Param_Prefix = "W12_" }
        }));
        Assert.True(seqRes.GetProperty("Success").GetBoolean());
        Assert.StartsWith("W12_", seqRes.GetProperty("Data").GetProperty("c_K_DT_Sys").GetProperty("Lst_c_K_DT_SysInfo")[0].GetProperty("Remark").GetString());

        // 10. OS_MstSvTVAN_MstSv_Sys_UserController (1 POST)
        var usrLogin = AttachAuth(new OS_MstSvTVAN_MstSv_Sys_UserController(db, cfg));
        var seedMstUser = await db.MstSvSysUsers.FirstAsync();
        // Verify seeded user exists, test login via created or seeded password check
        seedMstUser.UserPassword = "UserPass@123";
        await db.SaveChangesAsync();
        var loginRes = ParseResult(await usrLogin.WA_OS_MstSvTVAN_MstSv_Sys_User_Login(new MgRQ_OS_MstSvTVAN_MstSv_Sys_User
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            OS_MstSvTVAN_MstSv_Sys_User = new MgOS_MstSvTVAN_MstSv_Sys_UserInput { UserCode = seedMstUser.UserCode, UserPassword = "UserPass@123" }
        }));
        Assert.True(loginRes.GetProperty("Success").GetBoolean());

        // 11. ElasticSearchController (2 POST)
        var elts = AttachAuth(new ElasticSearchController(db, cfg));
        var evSeed = await db.EventEvents.FirstAsync();
        var eltsSearch = ParseResult(await elts.WA_ELTS_Event_Event_Search(new MgRQ_ELTS_Event_Event_Search
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", QueryString = evSeed.EventNo
        }));
        Assert.True(eltsSearch.GetProperty("Success").GetBoolean());
        Assert.True(eltsSearch.GetProperty("Data").GetProperty("Lst_Event_Event").GetArrayLength() >= 1);

        var eltsSpec = ParseResult(await elts.WA_ELTS_Event_EventSpec_SearchByELTSEventId(new MgRQ_ELTS_Event_EventSpec_SearchByELTSEventId
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", ELTSEventId = evSeed.ELTSEventId
        }));
        Assert.True(eltsSpec.GetProperty("Success").GetBoolean());
    }

    [Fact]
    public async Task Wave12_Negative_Auth_Validation_AntiWipe_Rollback_And_MultiTenant()
    {
        var orgA = TenantContext.DefaultOrgId;
        var orgB = Guid.NewGuid();
        var (dbA, cfg, conn) = CreateEnv(orgA);
        await using var _a = dbA;
        await using var _c = conn;

        // 1. Negative Auth: missing Bearer token on mutating actions
        var cmsNoAuth = AttachAuth(new RptSvInosLicOrderCommissionController(dbA, cfg), withAuth: false);
        var unauth = ParseResult(await cmsNoAuth.WA_RptSv_InosLicOrder_Commission_Save(new MgRQ_RptSv_InosLicOrder_Commission
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD"
        }));
        Assert.False(unauth.GetProperty("Success").GetBoolean());
        Assert.Equal("Authorize is false", unauth.GetProperty("Message").GetString());

        var sumNoAuth = AttachAuth(new RptSvRptInvoiceSummary01Controller(dbA, cfg), withAuth: false);
        Assert.Equal("Authorize is false", ParseResult(await sumNoAuth.WA_RptSv_Rpt_InvoiceSummary_01_Add(new MgRQ_RptSv_Rpt_InvoiceSummary_01
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD"
        })).GetProperty("Message").GetString());

        // 2. Negative Gateway Auth
        var rptBadGw = AttachAuth(new ReportController(dbA, cfg));
        var badGw = ParseResult(await rptBadGw.WA_Rpt_InvoiceInvoice_ResultUsed(new MgRQ_Rpt_InvoiceInvoice_ResultUsed
        {
            GwUserCode = "WRONG", GwPassword = "WRONG"
        }));
        Assert.Equal(MgErr.CmSys_GatewayAuthenticateFailed, GetSysErrCode(badGw));

        // 3. Canonical Validation Errors & Anti-wipe
        var cms = AttachAuth(new RptSvInosLicOrderCommissionController(dbA, cfg));
        var negComm = ParseResult(await cms.WA_RptSv_InosLicOrder_Commission_Save(new MgRQ_RptSv_InosLicOrder_Commission
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Lst_RptSv_InosLicOrder_Commission = new List<RptSvInosLicOrderCommission>
            {
                new() { OrderId = "ORD_BAD_NEG", CommissionPresenter1 = -5 }
            }
        }));
        Assert.Equal(MgErrW12.RptSv_InosLicOrder_Commission_SaveX_Invalid_CommissionPresenter1, GetSysErrCode(negComm));
        Assert.False(await dbA.RptSvInosLicOrderCommissions.AnyAsync(x => x.OrderId == "ORD_BAD_NEG"));

        // Empty Remark when Ft_Cols_Upd explicitly asks for Remark -> error
        var emptyRemark = ParseResult(await cms.WA_RptSv_InosLicOrder_Commission_Update(new MgRQ_RptSv_InosLicOrder_Commission
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Ft_Cols_Upd = "RptSv_InosLicOrder_Commission.Remark",
            RptSv_InosLicOrder_Commission = new MgRptSv_InosLicOrder_CommissionFilter { OrderId = "ORD_CMS_001", Remark = "" }
        }));
        Assert.Equal(MgErrW12.RptSv_InosLicOrder_Commission_Update_InvalidRemark, GetSysErrCode(emptyRemark));

        // 4. RptSvRptInvoiceSummary01 duplicate month rejection + canonical error codes
        var sum01 = AttachAuth(new RptSvRptInvoiceSummary01Controller(dbA, cfg));
        var existMonth = await dbA.RptSvRptInvoiceSummary01s.Select(x => x.Month).FirstAsync();
        var dupSum = ParseResult(await sum01.WA_RptSv_Rpt_InvoiceSummary_01_Add(new MgRQ_RptSv_Rpt_InvoiceSummary_01
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            RptSv_Rpt_InvoiceSummary_01 = new RptSvRptInvoiceSummary01 { Month = existMonth, MST = "0101234567", FormNo = "1/001", Sign = "AA/26E" }
        }));
        Assert.Equal(MgErrW12.RptSv_Rpt_InvoiceSummary_01_CheckDB_MonthExist, GetSysErrCode(dupSum));

        var badMstSum = ParseResult(await sum01.WA_RptSv_Rpt_InvoiceSummary_01_Add(new MgRQ_RptSv_Rpt_InvoiceSummary_01
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            RptSv_Rpt_InvoiceSummary_01 = new RptSvRptInvoiceSummary01 { Month = "2024-01", MST = "", FormNo = "1/001", Sign = "AA/26E" }
        }));
        Assert.Equal(MgErrW12.RptSv_Rpt_InvoiceSummary_01_Add_InvalidMST, GetSysErrCode(badMstSum));

        // 5. OSInos negative discount code & duplicate user
        var osi = AttachAuth(new OSInosController(dbA, cfg));
        var badDc = ParseResult(await osi.WA_OS_Inos_OrderService_GetDiscountCode(new MgRQ_OS_Inos_LicOrder
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Inos_LicOrder = new MgInos_LicOrderDto { DiscountCode = "NO_SUCH_CODE" }
        }));
        Assert.Equal(MgErrW12.Inos_OrderService_GetDiscountCode, GetSysErrCode(badDc));

        var dupUsr = ParseResult(await osi.WA_OS_Inos_User_Create(new MgRQ_OS_Inos_User
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            OS_Inos_User = new MgOS_Inos_UserInput { Email = "kien@vinacore.vn", Name = "Dup", Password = "123" }
        }));
        Assert.Equal(MgErrW12.Inos_AccountService_CreateUser, GetSysErrCode(dupUsr));

        // 6. OSInvoiceInvoiceTemp not found
        var tmpCtrl = AttachAuth(new OSInvoiceInvoiceTempController(dbA, cfg));
        var notFoundTmp = ParseResult(await tmpCtrl.WA_OS_Invoice_InvoiceTemp_Delete(new MgRQ_OS_Invoice_InvoiceTemp
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            OS_Invoice_InvoiceTemp = new OSInvoiceInvoiceTemp { InvoiceCode = "NO_SUCH_TMP" }
        }));
        Assert.Equal(MgErrW12.OS_Invoice_InvoiceTemp_CheckDB_InvoiceNotFound, GetSysErrCode(notFoundTmp));

        // 7. Multi-tenant isolation OrgA vs OrgB across Wave 12 DbSets
        var (dbB, _, _) = CreateEnv(orgB, conn);
        await using var _b = dbB;
        var cmsB = AttachAuth(new RptSvInosLicOrderCommissionController(dbB, cfg), orgId: orgB.ToString());
        var cmsBGet = ParseResult(await cmsB.WA_RptSv_InosLicOrder_Commission_Get(new MgRQ_RptSv_InosLicOrder_Commission
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD"
        }));
        Assert.True(cmsBGet.GetProperty("Success").GetBoolean());
        Assert.Equal(0, cmsBGet.GetProperty("Data").GetProperty("Lst_RptSv_InosLicOrder_Commission").GetArrayLength());

        var osiB = AttachAuth(new OSInosController(dbB, cfg), orgId: orgB.ToString());
        var orgBGet = ParseResult(await osiB.WA_OS_Inos_Org_GetMyOrgList(new MgRQ_OS_Inos_Org { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        Assert.Equal(0, orgBGet.GetProperty("Data").GetProperty("Lst_OS_Inos_Org").GetArrayLength());
    }
}
