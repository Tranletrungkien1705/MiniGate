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
/// Kiểm thử đơn vị cho Wave 4 (Qinvoice, Approvals, SysUser, SysModules, RptSvSysUser, Seq)
/// và các bản vá Audit Queue Wave 3 (Login empty password, Redact UserPassword, Anti-Wipe, Guards).
/// </summary>
public class Wave4Tests
{
    private static readonly JsonSerializerOptions PascalOpts = new() { PropertyNamingPolicy = null, PropertyNameCaseInsensitive = true };

    private static (AppDbContext db, IConfiguration cfg, SqliteConnection conn) CreateEnv()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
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
    // A. Audit Queue Wave 3 Security & Anti-Wipe Tests
    // ========================================================================

    [Fact]
    public async Task Wave3AuditFix_LoginRejectsEmptyPassword_AndRedactsUserPassword()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        var qc = AttachAuth(new QContractController(db, cfg), bearerToken: null);

        // 1. Empty password must NEVER bypass login
        var emptyLogin = ParseResult(await qc.WA_MstSv_Sys_User_Login(new MgRQ_MstSv_Sys_User
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            MstSv_Sys_User = new SysUserAccount { UserCode = "kien", UserPassword = "" }
        }));
        Assert.False(emptyLogin.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.QContract_User_Login, emptyLogin.GetProperty("ErrorData").GetProperty("ErrorCode").GetString());

        // 2. Valid login succeeds and NEVER leaks UserPassword
        var okLogin = ParseResult(await qc.WA_MstSv_Sys_User_Login(new MgRQ_MstSv_Sys_User
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            MstSv_Sys_User = new SysUserAccount { UserCode = "kien", UserPassword = "123" }
        }));
        Assert.True(okLogin.GetProperty("Success").GetBoolean());
        Assert.Equal("", okLogin.GetProperty("Data").GetProperty("MstSv_Sys_User").GetProperty("UserPassword").GetString());

        // 3. QContract & DMS GetForCurrentUser redact UserPassword
        var authQc = AttachAuth(new QContractController(db, cfg));
        var qcUser = ParseResult(await authQc.WA_Sys_User_GetForCurrentUser(new MgRQ_Sys_User { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", userCode = "kien" }));
        Assert.Equal("", qcUser.GetProperty("Data").GetProperty("Lst_Sys_User")[0].GetProperty("UserPassword").GetString());

        var dms = AttachAuth(new DMSController(db, cfg));
        var dmsUser = ParseResult(await dms.WA_Sys_User_GetForCurrentUser(new MgRQ_Sys_User { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", userCode = "kien" }));
        Assert.Equal("", dmsUser.GetProperty("Data").GetProperty("Lst_Sys_User")[0].GetProperty("UserPassword").GetString());
    }

    [Fact]
    public async Task Wave3AuditFix_PartialUpdate_DoesNotWipeChildren_AndStateGuardsWork()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        // 1. QContract partial update without Lst_* keeps existing details/parties
        var qc = AttachAuth(new QContractController(db, cfg));
        var beforeDtls = await db.ContractContractDtls.CountAsync(x => x.ContractCode == "HD20260001");
        Assert.True(beforeDtls > 0);
        var qcUpd = ParseResult(await qc.WA_Contract_Contract_Save(new MgRQ_Contract_Contract
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Contract_Contract = new ContractContract { ContractCode = "HD20260001", Remark = "Cập nhật ghi chú" }
        }));
        Assert.True(qcUpd.GetProperty("Success").GetBoolean());
        Assert.Equal(beforeDtls, await db.ContractContractDtls.CountAsync(x => x.ContractCode == "HD20260001"));

        // 2. Approve contract then ensure edit/delete is blocked
        var acc = ParseResult(await qc.WA_Contract_Checker_Accept(new MgRQ_Contract_Checker
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Contract_Checker = new ContractChecker { ContractCode = "HD20260001", UserCode = "kien" }
        }));
        Assert.True(acc.GetProperty("Success").GetBoolean());
        var editApproved = ParseResult(await qc.WA_Contract_Contract_Save(new MgRQ_Contract_Contract
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Contract_Contract = new ContractContract { ContractCode = "HD20260001", Remark = "Cố tình sửa" }
        }));
        Assert.False(editApproved.GetProperty("Success").GetBoolean());

        // 3. DMS SO & Payment partial update anti-wipe
        var dms = AttachAuth(new DMSController(db, cfg));
        var beforeSoDtls = await db.OrdOrderSODtls.CountAsync(x => x.OrderSONoSys == "SO20260001");
        Assert.True(beforeSoDtls > 0);
        var soUpd = ParseResult(await dms.WA_Ord_OrderSO_Save(new MgRQ_Ord_OrderSO
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Ord_OrderSO = new OrdOrderSO { OrderSONoSys = "SO20260001", Remark = "Giữ chi tiết" }
        }, null));
        Assert.True(soUpd.GetProperty("Success").GetBoolean());
        Assert.Equal(beforeSoDtls, await db.OrdOrderSODtls.CountAsync(x => x.OrderSONoSys == "SO20260001"));

        var pmtUpd = ParseResult(await dms.WA_Pmt_PaymentOrder_Save(new MgRQ_Pmt_PaymentOrder
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Pmt_PaymentOrder = new PmtPaymentOrder { PmtOrdNoSys = "PMT20260001", Remark = "Không wipe PmtVal" }
        }, null, null));
        Assert.True(pmtUpd.GetProperty("Success").GetBoolean());
        var pmtRow = await db.PmtPaymentOrders.AsNoTracking().FirstAsync(x => x.PmtOrdNoSys == "PMT20260001");
        Assert.Equal(1000000, pmtRow.PmtVal);

        // 4. iGoss WorkMsg SessionId from Work & MenuItemSave anti-wipe & WorkSearch filters
        var ig = AttachAuth(new iGossController(db, cfg));
        var workAdd = ParseResult(await ig.iGoss_WorkAdd(new MgRQ_Conversation
        {
            Work = new IgossWork { Name = "Work Session Test", MessengerId = 7788, Status = "Processing", Priority = "High", Deadline = "2026-12-31" }
        }, null));
        var workId = workAdd.GetProperty("Data").GetProperty("WorkId").GetInt64();
        var msgRes = ParseResult(await ig.iGoss_WorkMsgSendText(new MgRQ_Conversation { WorkId = workId, TextMessage = "Hello session" }));
        Assert.Equal(7788, msgRes.GetProperty("Data").GetProperty("SessionId").GetInt64());

        var searchRes = ParseResult(await ig.iGoss_WorkSearch(new MgRQ_Conversation
        {
            WorkFilterModel = new MgWorkFilterModel { Statuses = new List<int> { 2 }, Priorities = new List<int> { 2 } }
        }, null));
        Assert.Contains(searchRes.GetProperty("Data").GetProperty("DataList").EnumerateArray(), x => x.GetProperty("WorkId").GetInt64() == workId);

        db.IgossMenuItems.Add(new IgossMenuItem { Code = "MNU_TEST", Title = "Tiêu đề gốc", Url = "/goc", Idx = 5, Menu = "MAIN" });
        await db.SaveChangesAsync();
        await ig.iGoss_MenuItemSave(new MgRQ_Conversation
        {
            Lst_MenuItem = new List<IgossMenuItem> { new() { Code = "MNU_TEST", Url = "/moi" } }
        }, null);
        var mnu = await db.IgossMenuItems.AsNoTracking().FirstAsync(x => x.Code == "MNU_TEST");
        Assert.Equal("Tiêu đề gốc", mnu.Title);
        Assert.Equal("/moi", mnu.Url);
    }

    // ========================================================================
    // B. Wave 4: QinvoiceController (14 actions)
    // ========================================================================

    [Fact]
    public async Task Qinvoice_FullLifecycle_Save_Allocate_Issue_Dashboard_AndLogin()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        var unauth = AttachAuth(new QinvoiceController(db, cfg), bearerToken: null);
        Assert.False(ParseResult(await unauth.WA_MobileGate_Invoice_Invoice_Get(new MgRQ_Qinvoice_Invoice())).GetProperty("Success").GetBoolean());

        // Public login rejects wrong/empty password, accepts valid, redacts UserPassword
        var badLogin = ParseResult(await unauth.WA_MstSv_Sys_User_Login(new MgRQ_MstSv_Sys_User
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            MstSv_Sys_User = new SysUserAccount { UserCode = "kien", UserPassword = "" }
        }));
        Assert.False(badLogin.GetProperty("Success").GetBoolean());

        var okLogin = ParseResult(await unauth.WA_MstSv_Sys_User_Login(new MgRQ_MstSv_Sys_User
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            MstSv_Sys_User = new SysUserAccount { UserCode = "kien", UserPassword = "123" }
        }));
        Assert.True(okLogin.GetProperty("Success").GetBoolean());
        Assert.Equal("", okLogin.GetProperty("Data").GetProperty("Lst_MstSv_Sys_User")[0].GetProperty("UserPassword").GetString());

        var qi = AttachAuth(new QinvoiceController(db, cfg));
        var saveRes = ParseResult(await qi.WA_MobileGate_Invoice_Invoice_Save(null, null, new MgRQ_Qinvoice_Invoice
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_Invoice = new InvoiceInvoice
            {
                InvoiceCode = "INV-W4-001", MST = "0101234567", FormNo = "1", Sign = "C26TAA",
                CustomerNNTName = "Khách hàng Wave 4", TotalValInvoice = 1000000, TotalValVAT = 100000, TotalValPmt = 1100000
            },
            Lst_Invoice_InvoiceDtl = new List<InvoiceInvoiceDtl>
            {
                new() { Idx = 1, SpecCode = "PRD001", SpecName = "Lọc dầu", Qty = 1, UnitPrice = 1000000, ValInvoice = 1000000, ValTax = 100000 }
            }
        }));
        Assert.True(saveRes.GetProperty("Success").GetBoolean());

        var allocRes = ParseResult(await qi.WA_MobileGate_Invoice_Invoice_AllocatedInv(null, null, new MgRQ_Qinvoice_Invoice
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", invoiceCode = "INV-W4-001"
        }));
        Assert.True(allocRes.GetProperty("Success").GetBoolean());
        var invNo = allocRes.GetProperty("Data").GetProperty("Lst_Invoice_Invoice")[0].GetProperty("InvoiceNo").GetString();
        Assert.False(string.IsNullOrEmpty(invNo));

        var issuedRes = ParseResult(await qi.WA_MobileGate_Invoice_Invoice_Issued(null, null, new MgRQ_Qinvoice_Invoice
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", invoiceCode = "INV-W4-001"
        }));
        Assert.Equal("ISSUED", issuedRes.GetProperty("Data").GetProperty("Lst_Invoice_Invoice")[0].GetProperty("InvoiceStatus").GetString());

        // Edit/delete issued invoice must be blocked
        var editIssued = ParseResult(await qi.WA_MobileGate_Invoice_Invoice_Save(null, null, new MgRQ_Qinvoice_Invoice
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Invoice_Invoice = new InvoiceInvoice { InvoiceCode = "INV-W4-001", Remark = "Cố sửa HĐ đã phát hành" }
        }));
        Assert.False(editIssued.GetProperty("Success").GetBoolean());

        var dashRes = ParseResult(await qi.WA_Rpt_InvoiceForDashboard(new MgRQ_Qinvoice_Rpt_Dashboard { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        Assert.True(dashRes.GetProperty("Data").GetProperty("Lst_Rpt_InvoiceForDashboard").GetArrayLength() >= 1);

        var typesRes = ParseResult(await qi.WA_Mst_InvoiceType_Search(new MgRQ_Qinvoice_Mst_InvoiceType { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", invoiceType = "01GTKT" }));
        Assert.Equal(1, typesRes.GetProperty("Data").GetProperty("Lst_Mst_InvoiceType").GetArrayLength());

        var inputRes = ParseResult(await qi.WA_MobileGate_Invoice_InvoiceInput_Get(new MgRQ_Qinvoice_InvoiceInput { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", invoiceCode = "INVIN20260001" }));
        Assert.Equal(1, inputRes.GetProperty("Data").GetProperty("Lst_Invoice_InvoiceInput").GetArrayLength());

        var nntRes = ParseResult(await qi.WA_Mst_NNT_Get(new MgRQ_Qinvoice_Mst_NNT { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", mST = "0101234567" }));
        Assert.True(nntRes.GetProperty("Success").GetBoolean());
    }

    // ========================================================================
    // C. Wave 4: ApprovalsController (10 actions)
    // ========================================================================

    [Fact]
    public async Task Approvals_Save_Approve_Reject_Templates_And_Seq()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        var ap = AttachAuth(new ApprovalsController(db, cfg));
        var saveRes = ParseResult(await ap.WA_Apprv_Approval_Save(new MgRQ_Apprv_Approval
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Apprv_Approval = new ApprvApproval { ApprvCodeSys = "APV-W4-001", TplCodeSys = "TPL20260001", ApprvName = "Tờ trình Wave 4" },
            Lst_Apprv_ApprovalWorkFlow = new List<ApprvApprovalWorkFlow> { new() { Idx = 1, ApprovalType = "SEQUENTIAL" } },
            Lst_Apprv_ApprovalWorkFlowUser = new List<ApprvApprovalWorkFlowUser> { new() { Idx = 1, UserCodeInit = "kien", UserCodeActual = "kien" } }
        }, null, null, null, null, null, null));
        Assert.True(saveRes.GetProperty("Success").GetBoolean());

        var apprRes = ParseResult(await ap.WA_Apprv_ApprovalWorkFlowUser_Approve(new MgRQ_Apprv_ApprovalWorkFlowUser
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Apprv_ApprovalWorkFlowUser = new ApprvApprovalWorkFlowUser { ApprvCodeSys = "APV-W4-001", UserCodeActual = "kien", Remark = "Đồng ý" }
        }, null, null));
        Assert.True(apprRes.GetProperty("Success").GetBoolean());
        var reloaded = await db.ApprvApprovals.AsNoTracking().FirstAsync(x => x.ApprvCodeSys == "APV-W4-001");
        Assert.Equal("APPROVE", reloaded.ApprvStatus);

        // Editing or re-approving finalized approval must be blocked
        var reAppr = ParseResult(await ap.WA_Apprv_ApprovalWorkFlowUser_Approve(new MgRQ_Apprv_ApprovalWorkFlowUser
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Apprv_ApprovalWorkFlowUser = new ApprvApprovalWorkFlowUser { ApprvCodeSys = "APV-W4-001", UserCodeActual = "kien" }
        }, null, null));
        Assert.False(reAppr.GetProperty("Success").GetBoolean());

        var rejRes = ParseResult(await ap.WA_Apprv_ApprovalWorkFlowUser_Reject(new MgRQ_Apprv_ApprovalWorkFlowUser
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Apprv_ApprovalWorkFlowUser = new ApprvApprovalWorkFlowUser { ApprvCodeSys = "APV20260001", UserCodeActual = "kien", Remark = "Chưa đủ hồ sơ" }
        }, null, null));
        Assert.True(rejRes.GetProperty("Success").GetBoolean());
        var seedRej = await db.ApprvApprovals.AsNoTracking().FirstAsync(x => x.ApprvCodeSys == "APV20260001");
        Assert.Equal("REJECT", seedRej.ApprvStatus);

        var tplRes = ParseResult(await ap.WA_Mst_Template_Get(new MgRQ_Mst_Template { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }, "TPL20260001"));
        Assert.Equal(1, tplRes.GetProperty("Data").GetProperty("Lst_Mst_Template").GetArrayLength());

        var seqMulti = ParseResult(await ap.WA_Seq_Common_GetMulti(new MgRQ_Apprv_Seq_Common { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", SequenceType = "APPRVCODE", SequenceAmount = "3" }));
        Assert.Equal(3, seqMulti.GetProperty("Data").GetProperty("Lst_SeqCode").GetArrayLength());
    }

    // ========================================================================
    // D. Wave 4: SysUser, SysModules, RptSvSysUser, Seq
    // ========================================================================

    [Fact]
    public async Task SysUser_SysModules_RptSvSysUser_Seq_RoundTrips()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        // 1. SysUser
        var su = AttachAuth(new SysUserController(db, cfg), bearerToken: null);
        var suCreate = ParseResult(await su.WA_Sys_User_Create(new MgRQ_Sys_User_W4
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_User = new MgSysUserInput { UserCode = "u_w4", UserName = "User Wave 4", UserPassword = "pwd1", EMail = "u4@idocnet.com" }
        }));
        Assert.True(suCreate.GetProperty("Success").GetBoolean());
        Assert.Equal("", suCreate.GetProperty("Data").GetProperty("Lst_Sys_User")[0].GetProperty("UserPassword").GetString());

        var suChg = ParseResult(await su.WA_Sys_User_ChangePassword(new MgRQ_Sys_User_W4
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_User = new MgSysUserInput { UserCode = "u_w4", UserPassword = "pwd1", UserPasswordNew = "pwd2" }
        }));
        Assert.True(suChg.GetProperty("Success").GetBoolean());

        var suLogin = ParseResult(await su.WA_Sys_User_Login(new MgRQ_Sys_User_W4
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_User = new MgSysUserInput { UserCode = "u_w4", UserPassword = "pwd2" }
        }));
        Assert.True(suLogin.GetProperty("Success").GetBoolean());

        // Empty password must NEVER bypass SysUser login
        var suEmpty = ParseResult(await su.WA_Sys_User_Login(new MgRQ_Sys_User_W4
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_User = new MgSysUserInput { UserCode = "u_w4", UserPassword = "" }
        }));
        Assert.False(suEmpty.GetProperty("Success").GetBoolean());

        // Partial update does not wipe EMail
        var suUpd = ParseResult(await su.WA_Sys_User_Update(new MgRQ_Sys_User_W4
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_User = new MgSysUserInput { UserCode = "u_w4", UserName = "User W4 Updated" }
        }));
        Assert.True(suUpd.GetProperty("Success").GetBoolean());
        Assert.Equal("u4@idocnet.com", suUpd.GetProperty("Data").GetProperty("Lst_Sys_User")[0].GetProperty("EMail").GetString());

        // 2. SysModules (Core + RptSv)
        var sm = AttachAuth(new SysModulesController(db, cfg), bearerToken: null);
        var modC = ParseResult(await sm.WA_Sys_Modules_Create(new MgRQ_Sys_Modules
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_Modules = new MgSysModulesInput { ModuleCode = "MOD_W4", ModuleName = "Module W4", QtyInvoice = 100 }
        }));
        Assert.True(modC.GetProperty("Success").GetBoolean());
        var modR = ParseResult(await sm.WA_RptSv_Sys_Modules_Create(new MgRQ_Sys_Modules
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Sys_Modules = new MgSysModulesInput { ModuleCode = "MOD_RPT_W4", ModuleName = "Rpt Module W4" }
        }));
        Assert.True(modR.GetProperty("Success").GetBoolean());
        var modGet = ParseResult(await sm.WA_Sys_Modules_Get(new MgRQ_Sys_Modules { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Sys_Modules = new MgSysModulesInput { ModuleCode = "MOD_W4" } }));
        Assert.Equal(1, modGet.GetProperty("Data").GetProperty("Lst_Sys_Modules").GetArrayLength());

        // 3. RptSvSysUser
        var ru = AttachAuth(new RptSvSysUserController(db, cfg), bearerToken: null);
        var ruC = ParseResult(await ru.WA_RptSv_Sys_User_Create(new MgRQ_RptSv_Sys_User
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            RptSv_Sys_User = new MgRptSvSysUserInput { UserCode = "rpt_w4", UserName = "Rpt W4", UserPassword = "abc", DLCode = "DL001" }
        }));
        Assert.True(ruC.GetProperty("Success").GetBoolean());
        var ruLogin = ParseResult(await ru.WA_RptSv_Sys_User_Login(new MgRQ_RptSv_Sys_User
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            RptSv_Sys_User = new MgRptSvSysUserInput { UserCode = "rpt_w4", UserPassword = "abc" }
        }));
        Assert.True(ruLogin.GetProperty("Success").GetBoolean());
        Assert.Equal("", ruLogin.GetProperty("Data").GetProperty("Lst_RptSv_Sys_User")[0].GetProperty("UserPassword").GetString());

        // Empty password must NEVER bypass RptSvSysUser login
        var ruEmpty = ParseResult(await ru.WA_RptSv_Sys_User_Login(new MgRQ_RptSv_Sys_User
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            RptSv_Sys_User = new MgRptSvSysUserInput { UserCode = "rpt_w4", UserPassword = "" }
        }));
        Assert.False(ruEmpty.GetProperty("Success").GetBoolean());
        var ruSum = ParseResult(await ru.WA_Rpt_RptSvSysUserSummary_01(new MgRQ_RptSv_Sys_User { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        Assert.True(ruSum.GetProperty("Data").GetProperty("Lst_RptSv_Sys_User").GetArrayLength() >= 2);

        // 4. SeqController
        var sq = AttachAuth(new SeqController(db, cfg), bearerToken: null);
        var tr = ParseResult(await sq.WA_Seq_Common_Get_TranNo(new MgRQ_Seq_TranNo { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        Assert.StartsWith("TVAN", tr.GetProperty("Data").GetProperty("c_K_DT_Sys").GetProperty("Lst_c_K_DT_SysInfo")[0].GetProperty("Remark").GetString());

        var seqBad = ParseResult(await sq.WA_Seq_Common_Get(new MgRQ_Apprv_Seq_Common
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Seq_Common = new MgSeqCommonInput { SequenceType = "INVALID_SEQ" }
        }));
        Assert.False(seqBad.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Seq_Common_MyGet_InvalidSequenceType, seqBad.GetProperty("Data").GetProperty("c_K_DT_Sys").GetProperty("Lst_c_K_DT_SysInfo")[0].GetProperty("ErrorCode").GetString());

        var seqInv = ParseResult(await sq.WA_Seq_InvoiceCode_GetByAmount(new MgRQ_Seq_InvoiceCode { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", InvoiceAmount = 4 }));
        Assert.Equal(4, seqInv.GetProperty("Data").GetProperty("Lst_Seq_InvoiceCode").GetArrayLength());

        var seqForm = ParseResult(await sq.WA_Seq_FormNo_Get(new MgRQ_Seq_FormNo
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Seq_FormNo = new MgSeqFormNoInput { InvoiceType = "01GTKT", MST = "0101234567" }
        }));
        Assert.StartsWith("01GTKT", seqForm.GetProperty("Data").GetProperty("c_K_DT_Sys").GetProperty("Lst_c_K_DT_SysInfo")[0].GetProperty("Remark").GetString());
    }
}
