using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using MiniGate.Controllers;
using MiniGate.Data;
using MiniGate.Models;
using Xunit;

namespace MiniGate.Tests;

/// <summary>
/// Kiểm thử đơn vị Wave 7 (8 controllers: MstBrand, MstColumnConfig, MstCountry, Common, Email, File, INOS, Msg)
/// + Vá Audit Fix Queue Wave 6 (LQDMSController 3 mục P1) + Multi-tenant isolation.
/// </summary>
public class Wave7Tests
{
    private static readonly JsonSerializerOptions PascalOpts = new() { PropertyNamingPolicy = null, PropertyNameCaseInsensitive = true };

    private sealed class TempWebHostEnv : IWebHostEnvironment, IDisposable
    {
        public string ApplicationName { get; set; } = "MiniGate.Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; }
        public string EnvironmentName { get; set; } = "Testing";
        public string ContentRootPath { get; set; }
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();

        public TempWebHostEnv()
        {
            ContentRootPath = Path.Combine(Path.GetTempPath(), "minigate_w7_test_" + Guid.NewGuid().ToString("N"));
            WebRootPath = Path.Combine(ContentRootPath, "wwwroot");
            Directory.CreateDirectory(ContentRootPath);
        }

        public void Dispose()
        {
            try { if (Directory.Exists(ContentRootPath)) Directory.Delete(ContentRootPath, true); } catch { }
        }
    }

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
    // A. Audit Fix Queue Wave 6 (LQDMSController 3 P1 Fixes)
    // ========================================================================

    [Fact]
    public async Task Wave6AuditFix_LQDMS_UserLeak_CreateUpdateSemantics_And_StateMachines()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        // Seed thêm user thứ 2 để kiểm tra WA_Sys_User_GetForCurrentUser không dump user khác
        db.SysUserAccounts.Add(new SysUserAccount { UserCode = "other_secret_user", UserName = "Other Secret", UserPassword = "secret_pwd", FlagActive = "1" });
        await db.SaveChangesAsync();

        var lq = AttachAuth(new LQDMSController(db, cfg));

        // 1. P1: WA_Sys_User_GetForCurrentUser không truyền userCode -> lọc theo authUser ("Mobile App Demo"), KHÔNG dump other_secret_user
        var currUserNoParam = ParseResult(await lq.WA_Sys_User_GetForCurrentUser(new MgRQ_LQDMS_Common { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        Assert.True(currUserNoParam.GetProperty("Success").GetBoolean());
        var dumpedUsers = currUserNoParam.GetProperty("Data").GetProperty("Lst_Sys_User").EnumerateArray()
            .Select(x => x.GetProperty("UserCode").GetString()).ToList();
        Assert.DoesNotContain("other_secret_user", dumpedUsers);

        // Truyền đúng userCode='kien' -> chỉ trả về 'kien' và redact password
        var currKien = ParseResult(await lq.WA_Sys_User_GetForCurrentUser(new MgRQ_LQDMS_Common { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", userCode = "kien" }));
        var kienList = currKien.GetProperty("Data").GetProperty("Lst_Sys_User");
        Assert.Equal(1, kienList.GetArrayLength());
        Assert.Equal("kien", kienList[0].GetProperty("UserCode").GetString());
        Assert.Equal("", kienList[0].GetProperty("UserPassword").GetString());

        // 2. P1: Create báo trùng, Update báo not-found, SaveForCustomer upsert
        var createOk = ParseResult(await lq.WA_Mst_Customer_Create(new MgRQ_LQDMS_Customer
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Customer = new MstCustomer { CustomerCodeSys = "CUST_P1_NEW", CustomerName = "KH P1" }
        }, null, null));
        Assert.True(createOk.GetProperty("Success").GetBoolean());

        var createDup = ParseResult(await lq.WA_Mst_Customer_Create(new MgRQ_LQDMS_Customer
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Customer = new MstCustomer { CustomerCodeSys = "CUST_P1_NEW", CustomerName = "KH P1 Dup" }
        }, null, null));
        Assert.False(createDup.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.LQDMS_Mst_Customer_Create, createDup.GetProperty("ErrorData").GetProperty("ErrorCode").GetString());

        var updateMissing = ParseResult(await lq.WA_Mst_Customer_LQDMS_Update(new MgRQ_LQDMS_Customer
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Customer = new MstCustomer { CustomerCodeSys = "CUST_NOT_EXIST_999", CustomerName = "Ghost" }
        }, null, null));
        Assert.False(updateMissing.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.LQDMS_Mst_Customer_Update, updateMissing.GetProperty("ErrorData").GetProperty("ErrorCode").GetString());

        var saveUpsert = ParseResult(await lq.WA_Mst_Customer_SaveForCustomer(new MgRQ_LQDMS_Customer
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Customer = new MstCustomer { CustomerCodeSys = "CUST_UPSERT_OK", CustomerName = "KH Upsert" }
        }, null, null));
        Assert.True(saveUpsert.GetProperty("Success").GetBoolean());

        // 3. P1: State-machine guards (Ord_OrderSR, Pmt_PaymentOrder, Mst_Customer_Potential)
        var srSave = ParseResult(await lq.WA_Ord_OrderSR_Save(new MgRQ_LQDMS_Common
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Ord_OrderSR = new OrdOrderSR { CustomerName = "KH SM" }
        }, null, null));
        var srNo = srSave.GetProperty("Data").GetProperty("Lst_Ord_OrderSR")[0].GetProperty("OrderSRNoSys").GetString()!;
        Assert.True(ParseResult(await lq.WA_Ord_OrderSR_Approve(new MgRQ_LQDMS_Common { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", orderNoSys = srNo }, null)).GetProperty("Success").GetBoolean());
        // Cannot delete APPROVE order
        Assert.False(ParseResult(await lq.WA_Ord_OrderSR_Delete(new MgRQ_LQDMS_Common { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", orderNoSys = srNo }, null)).GetProperty("Success").GetBoolean());
        // Pay -> cannot cancel PAID order
        Assert.True(ParseResult(await lq.WA_Ord_OrderSR_ApprPmt(new MgRQ_LQDMS_Common { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", orderNoSys = srNo }, null)).GetProperty("Success").GetBoolean());
        Assert.False(ParseResult(await lq.WA_Ord_OrderSR_Cancel(new MgRQ_LQDMS_Common { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", orderNoSys = srNo }, null)).GetProperty("Success").GetBoolean());

        // Pmt_PaymentOrder: Approve -> cannot Cancel; Cancel -> cannot Approve
        var pmtSave = ParseResult(await lq.WA_Pmt_PaymentOrder_Save(new MgRQ_LQDMS_Common
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Pmt_PaymentOrder = new PmtPaymentOrder { PmtVal = 100000 }
        }, null));
        var pmtNo = pmtSave.GetProperty("Data").GetProperty("Lst_Pmt_PaymentOrder")[0].GetProperty("PmtOrdNoSys").GetString()!;
        Assert.True(ParseResult(await lq.WA_Pmt_PaymentOrder_Approve(new MgRQ_LQDMS_Common { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", pmtOrdNoSys = pmtNo }, null)).GetProperty("Success").GetBoolean());
        Assert.False(ParseResult(await lq.WA_Pmt_PaymentOrder_Cancel(new MgRQ_LQDMS_Common { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", pmtOrdNoSys = pmtNo }, null)).GetProperty("Success").GetBoolean());

        // Mst_Customer_Potential: Confirmed -> cannot Delete; Closed -> cannot Rejected
        var dealSave = ParseResult(await lq.WA_Mst_Customer_Potential_Save(new MgRQ_LQDMS_Common
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_Customer_Potential = new MstCustomerPotential { mc_CustomerName = "Deal SM" }
        }, null, null));
        var dealCode = dealSave.GetProperty("Data").GetProperty("Lst_Mst_Customer_Potential")[0].GetProperty("DealCode").GetString()!;
        Assert.True(ParseResult(await lq.WA_Mst_Customer_Potential_Confirmed(new MgRQ_LQDMS_Common { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", dealCode = dealCode }, null)).GetProperty("Success").GetBoolean());
        Assert.False(ParseResult(await lq.WA_Mst_Customer_Potential_Delete(new MgRQ_LQDMS_Common { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", dealCode = dealCode }, null)).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await lq.WA_Mst_Customer_Potential_Closed(new MgRQ_LQDMS_Common { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", dealCode = dealCode }, null)).GetProperty("Success").GetBoolean());
        Assert.False(ParseResult(await lq.WA_Mst_Customer_Potential_Rejected(new MgRQ_LQDMS_Common { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", dealCode = dealCode }, null)).GetProperty("Success").GetBoolean());
    }

    // ========================================================================
    // B. Wave 7 Master CRUD (MstBrand, MstColumnConfig, MstCountry)
    // ========================================================================

    [Fact]
    public async Task Wave7_MasterControllers_Crud_AntiWipe_And_AuthGuards()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        // 1. MstBrandController
        var unauthBrand = AttachAuth(new MstBrandController(db, cfg), bearerToken: null);
        Assert.False(ParseResult(await unauthBrand.WA_Mst_Brand_Create(new MgRQ_Mst_Brand { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Mst_Brand = new MstBrand { BrandCode = "X", BrandName = "X" } })).GetProperty("Success").GetBoolean());

        var mb = AttachAuth(new MstBrandController(db, cfg));
        Assert.True(ParseResult(await mb.WA_Mst_Brand_Create(new MgRQ_Mst_Brand { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Mst_Brand = new MstBrand { BrandCode = "MAZDA", BrandName = "Mazda Motors", Remark = "Nhật Bản" } })).GetProperty("Success").GetBoolean());
        Assert.False(ParseResult(await mb.WA_Mst_Brand_Create(new MgRQ_Mst_Brand { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Mst_Brand = new MstBrand { BrandCode = "MAZDA", BrandName = "Dup" } })).GetProperty("Success").GetBoolean());
        var updMb = ParseResult(await mb.WA_Mst_Brand_Update(new MgRQ_Mst_Brand
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Ft_Cols_Upd = "Mst_Brand.BrandName",
            Mst_Brand = new MstBrand { BrandCode = "MAZDA", BrandName = "Mazda Japan", Remark = "" }
        }));
        Assert.True(updMb.GetProperty("Success").GetBoolean());
        Assert.Equal("Nhật Bản", updMb.GetProperty("Data").GetProperty("Lst_Mst_Brand")[0].GetProperty("Remark").GetString());
        Assert.True(ParseResult(await mb.WA_Mst_Brand_Delete(new MgRQ_Mst_Brand { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Mst_Brand = new MstBrand { BrandCode = "MAZDA" } })).GetProperty("Success").GetBoolean());

        // 2. MstColumnConfigController
        var mcc = AttachAuth(new MstColumnConfigController(db, cfg));
        Assert.False(ParseResult(await mcc.WA_Mst_ColumnConfig_Create(new MgRQ_Mst_ColumnConfig { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Mst_ColumnConfig = new MstColumnConfig { TableName = "", ColumnName = "Col1" } })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await mcc.WA_Mst_ColumnConfig_Create(new MgRQ_Mst_ColumnConfig { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Mst_ColumnConfig = new MstColumnConfig { TableName = "Mst_Brand", ColumnName = "BrandName", ColumnFormat = "TRIM", ColumnDesc = "Tên thương hiệu" } })).GetProperty("Success").GetBoolean());
        var updMcc = ParseResult(await mcc.WA_Mst_ColumnConfig_Update(new MgRQ_Mst_ColumnConfig
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Mst_ColumnConfig = new MstColumnConfig { TableName = "Mst_Brand", ColumnName = "BrandName", ColumnFormat = "UPPER", ColumnDesc = "" }
        }));
        Assert.True(updMcc.GetProperty("Success").GetBoolean());
        Assert.Equal("Tên thương hiệu", updMcc.GetProperty("Data").GetProperty("Lst_Mst_ColumnConfig")[0].GetProperty("ColumnDesc").GetString());
        Assert.True(ParseResult(await mcc.WA_Mst_ColumnConfig_Delete(new MgRQ_Mst_ColumnConfig { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Mst_ColumnConfig = new MstColumnConfig { TableName = "Mst_Brand", ColumnName = "BrandName" } })).GetProperty("Success").GetBoolean());

        // 3. MstCountryController
        var mc = AttachAuth(new MstCountryController(db, cfg));
        Assert.False(ParseResult(await mc.WA_Mst_Country_Create(new MgRQ_Mst_Country { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Mst_Country = new MstCountry { CountryCode = "SG", CountryName = "" } })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await mc.WA_Mst_Country_Create(new MgRQ_Mst_Country { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Mst_Country = new MstCountry { CountryCode = "SG", CountryName = "Singapore" } })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await mc.WA_Mst_Country_Update(new MgRQ_Mst_Country { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Mst_Country = new MstCountry { CountryCode = "SG", CountryName = "Republic of Singapore" } })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await mc.WA_Mst_Country_Delete(new MgRQ_Mst_Country { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Mst_Country = new MstCountry { CountryCode = "SG" } })).GetProperty("Success").GetBoolean());
    }

    // ========================================================================
    // C. Common, Email, File, INOS, Msg + Multi-tenant Isolation
    // ========================================================================

    [Fact]
    public async Task Wave7_Common_Email_File_INOS_Msg_And_MultiTenant()
    {
        using var env = new TempWebHostEnv();
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        // Seed Tenant B data to verify 0 cross-tenant leaks
        var otherOrgId = Guid.NewGuid();
        db.Orgs.Add(new Org { Id = otherOrgId, Name = "Tenant B W7", ApiKey = "gate_b_w7" });
        await db.SaveChangesAsync();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        await using (var otherDb = new AppDbContext(opt, new TenantContext { OrgId = otherOrgId }))
        {
            otherDb.MstCountries.Add(new MstCountry { OrgId = otherOrgId, CountryCode = "ZZ_TENANT_B", CountryName = "Secret Country B" });
            otherDb.InosNotifications.Add(new InosNotification { OrgId = otherOrgId, NotificationId = 99999, NetworkId = 1001, Detail = "Secret Notif B", Status = "Unread" });
            otherDb.MsgSessions.Add(new MsgSession { OrgId = otherOrgId, SessionId = 99999, Title = "Secret Chat B" });
            await otherDb.SaveChangesAsync();
        }

        // 1. CommonController
        var unauthCm = AttachAuth(new CommonController(db, cfg), bearerToken: null);
        Assert.False(ParseResult(await unauthCm.WA_Common_GetDTime(new MgRQ_Common(), null)).GetProperty("Success").GetBoolean());

        var cm = AttachAuth(new CommonController(db, cfg));
        var dtimeRes = ParseResult(await cm.WA_Common_GetDTime(new MgRQ_Common { AppVersion = "2026.7" }, null));
        Assert.True(dtimeRes.GetProperty("Success").GetBoolean());
        Assert.NotEmpty(dtimeRes.GetProperty("Data").GetProperty("ServerTimeUTC").GetString()!);

        // 2. EmailController (negative + positive)
        var em = AttachAuth(new EmailController(db, cfg));
        var noTo = ParseResult(await em.WA_Email_BatchSendEmail_SaveAndSend(new MgRQ_Email_BatchSendEmail
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Email_BatchSendEmail = new EmailBatchSendEmail { Subject = "Test" }
        }));
        Assert.False(noTo.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Email_BatchSendEmail_ToNotFound, noTo.GetProperty("Data").GetProperty("c_K_DT_Sys").GetProperty("Lst_c_K_DT_SysInfo")[0].GetProperty("ErrorCode").GetString());

        var badEmail = ParseResult(await em.WA_Email_BatchSendEmail_SaveAndSend(new MgRQ_Email_BatchSendEmail
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Email_BatchSendEmail = new EmailBatchSendEmail { Subject = "Test" },
            Lst_Email_BatchSendEmailTo = new List<MgEmailToDto> { new() { EmailCode = "not-an-email" } }
        }));
        Assert.False(badEmail.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.Email_BatchSendEmail_ToInvalid, badEmail.GetProperty("Data").GetProperty("c_K_DT_Sys").GetProperty("Lst_c_K_DT_SysInfo")[0].GetProperty("ErrorCode").GetString());

        var okEmail = ParseResult(await em.WA_Email_BatchSendEmail_SaveAndSend(new MgRQ_Email_BatchSendEmail
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Email_BatchSendEmail = new EmailBatchSendEmail { Subject = "Chào mừng Wave 7", BodyText = "Xin chào" },
            Lst_Email_BatchSendEmailTo = new List<MgEmailToDto> { new() { EmailCode = "w7@vinacore.vn" } }
        }));
        Assert.True(okEmail.GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await em.WA_Email_BatchSendEmail_MstSv_Inos_User_Send(new MgRQ_Email_BatchSendEmail { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" })).GetProperty("Success").GetBoolean());

        // 3. FileController (upload -> move -> delete + path traversal guard)
        var fl = AttachAuth(new FileController(db, cfg, env));
        var travRes = ParseResult(await fl.WA_DeleteFile(new MgRQ_File { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", sourceFileName = "../../appsettings.json" }));
        Assert.Equal("false", travRes[0].GetString());

        var upRes = ParseResult(await fl.WA_UploadFileNew(new MgRQ_File
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            folderUpload = "Wave7", fileName = "hello.txt",
            uploadFileAsBase64String = Convert.ToBase64String(Encoding.UTF8.GetBytes("Wave 7 Content"))
        }));
        Assert.Equal("true", upRes[0].GetString());
        var uploadedRel = upRes[2].GetString()!;

        var mvRes = ParseResult(await fl.WA_MoveFileNew(new MgRQ_File
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            folderUpload = "Wave7Moved", sourceFileName = uploadedRel, destFileName = "Wave7Moved/hello_moved.txt"
        }));
        Assert.Equal("true", mvRes[0].GetString());

        var delFileRes = ParseResult(await fl.WA_DeleteFile(new MgRQ_File
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            sourceFileName = mvRes[2].GetString()!
        }));
        Assert.Equal("true", delFileRes[0].GetString());

        // 4. INOSController (6 actions + multi-tenant isolation)
        var inos = AttachAuth(new INOSController(db, cfg), orgId: "1001", netId: "1001");
        Assert.True(ParseResult(await inos.GetCurrentUserSolutions(new MgRQ_Inos_LicOrgSolution())).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await inos.GetAllSolutions(new MgRQ_Inos_LicOrgSolution())).GetProperty("Success").GetBoolean());
        var currInosUser = ParseResult(await inos.GetCurrentUser(new MgRQ_InosUser { WAUserCode = "kien" }));
        Assert.True(currInosUser.GetProperty("Success").GetBoolean());
        Assert.False(currInosUser.GetProperty("Data").GetProperty("InosUser").TryGetProperty("Password", out var _));

        var notifRes = ParseResult(await inos.GetNotifications(new MgRQ_Inos_Notification { Status = "ALL" }));
        Assert.True(notifRes.GetProperty("Success").GetBoolean());
        var notifIds = notifRes.GetProperty("Data").GetProperty("List").EnumerateArray().Select(x => x.GetProperty("NotificationId").GetInt64()).ToList();
        Assert.Contains(1001, notifIds);
        Assert.DoesNotContain(99999, notifIds);

        Assert.True(ParseResult(await inos.UpdateNotificationStatus(new MgRQ_Inos_Notification
        {
            notifications = "[{\"NotificationId\":1001,\"Status\":\"Read\"}]"
        })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await inos.GetUserPermissions(new MgRQ_OrgUser { Role = "Admin" })).GetProperty("Success").GetBoolean());

        // 5. MsgController (all 11 actions + multi-tenant)
        var msg = AttachAuth(new MsgController(db, cfg, env));
        var sessRes = ParseResult(await msg.Msg_CreateSession(new MgRQ_Msg { Name = "Phòng Wave 7", UserIdList = new List<long> { 1001, 1002 } }, null));
        Assert.True(sessRes.GetProperty("Success").GetBoolean());
        var sid = sessRes.GetProperty("Data").GetProperty("SessionId").GetInt64();
        Assert.NotEqual(99999, sid);

        var sendRes = ParseResult(await msg.Msg_SendMessage(new MgRQ_Msg { sessionId = sid, detail = "Xin chào Wave 7" }));
        Assert.True(sendRes.GetProperty("Success").GetBoolean());
        var idx1 = sendRes.GetProperty("Data").GetProperty("Idx").GetInt32();

        Assert.True(ParseResult(await msg.Msg_EditMessage(new MgRQ_Msg { sessionId = sid, idx = idx1, detail = "Đã sửa Wave 7" })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await msg.Msg_PinMessage(new MgRQ_Msg { sessionId = sid, idx = idx1 })).GetProperty("Success").GetBoolean());
        var loadPin = ParseResult(await msg.Msg_LoadPinMessage(new MgRQ_Msg { sessionId = sid }));
        Assert.Equal("Đã sửa Wave 7", loadPin.GetProperty("Data").GetProperty("Detail").GetString());
        Assert.True(ParseResult(await msg.Msg_UnpinMessage(new MgRQ_Msg { sessionId = sid, idx = idx1 })).GetProperty("Success").GetBoolean());

        var upMsgFile = ParseResult(await msg.Msg_UploadFile(new MgRQ_Msg
        {
            sessionId = sid, fileName = "chat.txt",
            fileByteArray = Encoding.UTF8.GetBytes("Chat attachment")
        }));
        Assert.True(upMsgFile.GetProperty("Success").GetBoolean());
        var fileUrl = upMsgFile.GetProperty("Data").GetProperty("Url").GetString()!;

        Assert.True(ParseResult(await msg.Msg_SendFile(new MgRQ_Msg { sessionId = sid, fileName = "chat.txt", url = fileUrl, detail = "Gửi tệp" })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await msg.Msg_GetChatMessages(new MgRQ_Msg { sessionId = sid, MsgPageSize = 20 })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await msg.Msg_MarkAsRead(new MgRQ_Msg { sessionId = sid })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await msg.Msg_DeleteMessage(new MgRQ_Msg { sessionId = sid, idx = idx1 })).GetProperty("Success").GetBoolean());

        // Multi-tenant isolation verify on MstCountries
        var mcRes = ParseResult(await AttachAuth(new MstCountryController(db, cfg)).WA_Mst_Country_Get(new MgRQ_Mst_Country { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        var countries = mcRes.GetProperty("Data").GetProperty("Lst_Mst_Country").EnumerateArray().Select(x => x.GetProperty("CountryCode").GetString()).ToList();
        Assert.Contains("VN", countries);
        Assert.DoesNotContain("ZZ_TENANT_B", countries);
    }
}
