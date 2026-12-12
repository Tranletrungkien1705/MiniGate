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
/// Kiểm thử đơn vị cho các bản vá Audit Queue Wave 2 và toàn bộ Wave 3 (iGoss, DMS, QContract).
/// </summary>
public class Wave3AndAuditFixTests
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
            ["MbGAccessToken"] = "",
            ["ProductCenterApiUrl"] = "https://pim.test.local"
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
    // A. Wave 2 Audit Fixes Verification
    // ========================================================================

    [Fact]
    public async Task EQR_UpdCanFromBox_UpdatesCanNo_WithoutSettingStatusCancel()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        var st = await db.InvInventoryVerifiedIDs.FirstAsync();
        st.BoxNo = "BOX_CAN_01";
        st.Status = "IN";
        st.FlagSales = "0";
        await db.SaveChangesAsync();

        var eqr = AttachAuth(new EQRController(db, cfg));
        var res = ParseResult(await eqr.WA_Inv_InventoryVerifiedID_UpdCanFromBox(new MgRQ_Inv_InventoryVerifiedID
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            BoxNo = "BOX_CAN_01", CanNo = "CAN-999"
        }));
        Assert.True(res.GetProperty("Success").GetBoolean());

        var reloaded = await db.InvInventoryVerifiedIDs.AsNoTracking().FirstAsync(x => x.IDNo == st.IDNo);
        Assert.Equal("CAN-999", reloaded.CanNo);
        Assert.Equal("1", reloaded.FlagCan);
        Assert.Equal("IN", reloaded.Status);
    }

    [Fact]
    public async Task EQR_UpdBox_PartialPayload_DoesNotWipePalletNo()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        var st = await db.InvInventoryVerifiedIDs.FirstAsync();
        st.BoxNo = "BOX_OLD";
        st.PalletNo = "PALLET_KEEP_01";
        await db.SaveChangesAsync();

        var eqr = AttachAuth(new EQRController(db, cfg));
        var payloadJson = JsonSerializer.Serialize(new
        {
            GwUserCode = "GW_USER",
            GwPassword = "GW_PASSWORD",
            WAUserCode = "kien",
            Lst_Inv_InventoryVerifiedID = new[] { new { IDNo = st.IDNo, BoxNo = "BOX_NEW_02" } }
        });
        eqr.ControllerContext.HttpContext.Request.ContentType = "application/json";
        eqr.ControllerContext.HttpContext.Request.Body = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(payloadJson));
        var res = ParseResult(await eqr.WA_Inv_InventoryVerifiedID_UpdBox(null, null, null));
        Assert.True(res.GetProperty("Success").GetBoolean(), res.ToString());

        var reloaded = await db.InvInventoryVerifiedIDs.AsNoTracking().FirstAsync(x => x.IDNo == st.IDNo);
        Assert.Equal("BOX_NEW_02", reloaded.BoxNo);
        Assert.Equal("PALLET_KEEP_01", reloaded.PalletNo);
    }

    [Fact]
    public async Task QRBrand_AuditFixes_BackdoorRemoved_DuplicateBoxRejected_ETemRespectsFlag()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        var qrb = AttachAuth(new QRBrandController(db, cfg));

        // 1. Không còn backdoor || UserID == "kien" khi gọi bằng tài khoản khác
        var topicsRes = ParseResult(await qrb.WA_RptSvND_UserRegisterTopic_GetTopic(new MgRQ_RptSvND_UserRegisterTopic
        {
            UserID = "stranger_user"
        }));
        Assert.True(topicsRes.GetProperty("Success").GetBoolean());
        Assert.Equal(0, topicsRes.GetProperty("Data").GetProperty("Lst_RptSvND_UserRegisterTopic").GetArrayLength());

        // 2. BoxAdd từ chối tem đã thuộc thùng khác (trả MgErr.InBrand_DuplicateIDInBox)
        var boxStamp = new InvInventoryVerifiedID { IDNo = "ID-BOX-AUDIT-01", ProductCode = "PRD001", Status = "IN" };
        db.InvInventoryVerifiedIDs.Add(boxStamp);
        db.MapIDInBoxes.Add(new MapIDInBox { BoxNo = "BOX_A", IDNo = boxStamp.IDNo, FlagActive = "1" });
        await db.SaveChangesAsync();

        var dupRes = ParseResult(await qrb.WA_Inv_InventoryVerifiedID_BoxAdd(new MgRQ_Inv_InventoryVerifiedID
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            IDNo = boxStamp.IDNo, BoxNo = "BOX_B"
        }));
        Assert.False(dupRes.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.InBrand_DuplicateIDInBox, dupRes.GetProperty("ErrorData").GetProperty("ErrorCode").GetString());

        // 3. WA_Map_IDInBox_Upd & WA_Map_IDInBox_GetAllByIDNo (canonical actions)
        var updRes = ParseResult(await qrb.WA_Map_IDInBox_Upd(new MgRQ_Map_IDInBox
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            IDNo = boxStamp.IDNo, BoxNo = "BOX_A2"
        }, null));
        Assert.True(updRes.GetProperty("Success").GetBoolean());

        var getMap = ParseResult(await qrb.WA_Map_IDInBox_GetAllByIDNo(new MgRQ_Map_IDInBox
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", IDNo = boxStamp.IDNo
        }));
        Assert.Equal("BOX_A2", getMap.GetProperty("Data").GetProperty("Lst_Map_IDInBox")[0].GetProperty("BoxNo").GetString());

        // 4. eTEM Search với FlagIncreaseQueryCount="0" không ghi log, "1" ghi log canonical
        var beforeCnt = await db.EltsEtemQueryLogs.CountAsync();
        var et0 = ParseResult(await qrb.WA_ELTS_eTEM_Search(new MgRQ_ELTS_eTEM_Search { ProdID = boxStamp.IDNo, FlagIncreaseQueryCount = "0" }));
        Assert.True(et0.GetProperty("Success").GetBoolean());
        Assert.Equal(beforeCnt, await db.EltsEtemQueryLogs.CountAsync());

        var et1 = ParseResult(await qrb.WA_ELTS_eTEM_Search(new MgRQ_ELTS_eTEM_Search { ProdID = boxStamp.IDNo, FlagIncreaseQueryCount = "1" }));
        Assert.True(et1.GetProperty("Success").GetBoolean());
        Assert.Equal(beforeCnt + 1, await db.EltsEtemQueryLogs.CountAsync());
        Assert.True(et1.GetProperty("Data").GetProperty("Lst_Rpt_Inv_InventoryVerifiedIDForSearchQueryCount").GetArrayLength() >= 1);

        // 5. Public ProductCenter_ApiUrl_Get không yêu cầu Bearer
        var pubQrb = AttachAuth(new QRBrandController(db, cfg), bearerToken: null);
        var apiRes = ParseResult(await pubQrb.WA_MstSv_ProductCenter_ApiUrl_Get(new MgWARQBase { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        Assert.True(apiRes.GetProperty("Success").GetBoolean());

        // 6. AllowRating_Search loại sản phẩm user đã đánh giá
        var allowRes = ParseResult(await qrb.WA_RptSvND_ProductRating_AllowRating_Search(new MgRQ_RptSvND_ProductRating { UserId = "kien", ProductCode = "PRD001" }));
        Assert.True(allowRes.GetProperty("Success").GetBoolean());
        Assert.Equal(0, allowRes.GetProperty("Data").GetProperty("Lst_RptSvND_ProductRating").GetArrayLength());
    }

    [Fact]
    public async Task EQR_SaveActions_SupportIdempotentUpsert_AndInBrandOutGenBox()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        var eqr = AttachAuth(new EQRController(db, cfg));
        var bs1 = ParseResult(await eqr.WA_InvF_BrokenStamp_Save(new MgRQ_InvF_BrokenStamp
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            InvF_BrokenStamp = new InvFBrokenStamp { IF_BSNo = "BS-UPSERT-01", WorkShopCode = "XS1" }
        }, null));
        Assert.True(bs1.GetProperty("Success").GetBoolean());

        var bs2 = ParseResult(await eqr.WA_InvF_BrokenStamp_Save(new MgRQ_InvF_BrokenStamp
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            InvF_BrokenStamp = new InvFBrokenStamp { IF_BSNo = "BS-UPSERT-01", WorkShopCode = "XS2" }
        }, null));
        Assert.True(bs2.GetProperty("Success").GetBoolean());
        var row = await db.InvFBrokenStamps.AsNoTracking().FirstAsync(x => x.IF_BSNo == "BS-UPSERT-01");
        Assert.Equal("XS2", row.WorkShopCode);

        // InBrand OutGenOut xử lý qua lst_InventoryGenBox khi Lst_Inv_InventoryVerifiedID trống
        var st = await db.InvInventoryVerifiedIDs.FirstAsync();
        st.BoxNo = "BOX_GEN_99";
        st.FlagSales = "0";
        st.IF_InvOutNo = "";
        await db.SaveChangesAsync();

        var inb = AttachAuth(new InBrandController(db, cfg));
        var outRes = ParseResult(await inb.WA_Inv_InvVerifiedID_OutGenOut(new MgRQ_Inv_InventoryVerifiedID_OutInv
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Lst_Inv_InventoryGenBox = new() { new MgInvInventoryGenBox { BoxNo = "BOX_GEN_99" } }
        }));
        Assert.True(outRes.GetProperty("Success").GetBoolean());
        var stAfter = await db.InvInventoryVerifiedIDs.AsNoTracking().FirstAsync(x => x.IDNo == st.IDNo);
        Assert.Equal("1", stAfter.FlagSales);
    }

    // ========================================================================
    // B. Wave 3 Tests: iGossController (53 actions)
    // ========================================================================

    [Fact]
    public async Task IGoss_RoundTrip_ConvWorkKB_AndInvalidTokenRejected()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        // Invalid Bearer phải bị từ chối
        var badIg = AttachAuth(new iGossController(db, cfg), bearerToken: "Bearer invalid.jwt.token");
        var badRes = ParseResult(await badIg.iGoss_ConvSearch(new MgRQ_Conversation(), null));
        Assert.False(badRes.GetProperty("Success").GetBoolean());

        var ig = AttachAuth(new iGossController(db, cfg), bearerToken: null);

        // Save + Reply + Search Conversation
        var saveRes = ParseResult(await ig.iGoss_ConvSave(new MgRQ_Conversation
        {
            Conversation = new IgossConversation { Title = "Hội thoại E2E Test", CustomerId = 1, TypeId = 1, StatusId = 1, PriorityId = 1, ChannelId = 1 }
        }, null));
        Assert.True(saveRes.GetProperty("Success").GetBoolean());
        var convId = saveRes.GetProperty("Data").GetProperty("ConvId").GetInt64();
        Assert.True(convId > 0);

        var replyRes = ParseResult(await ig.iGoss_ConvReply(new MgRQ_Conversation { ConvId = convId, Detail = "Tin nhắn phản hồi từ Test" }, null));
        Assert.True(replyRes.GetProperty("Success").GetBoolean());

        var msgsRes = ParseResult(await ig.iGoss_ConvMessageGetByConversation(new MgRQ_Conversation { ConvId = convId }));
        Assert.Equal(1, msgsRes.GetProperty("Data").GetArrayLength());

        // Add + Process + Search Work
        var workAdd = ParseResult(await ig.iGoss_WorkAdd(new MgRQ_Conversation { ConvId = convId, Work = new IgossWork { Name = "Task Test Wave3", ConvId = convId } }, null));
        var workId = workAdd.GetProperty("Data").GetProperty("WorkId").GetInt64();
        var workProc = ParseResult(await ig.iGoss_WorkProcess(new MgRQ_Conversation { Id = workId, WorkStatuses = "Finished" }));
        Assert.Equal("Finished", workProc.GetProperty("Data").GetProperty("Status").GetString());

        // Save + Search KB & Shortcut
        var kbRes = ParseResult(await ig.iGoss_KBSave(new MgRQ_Conversation { KB = new IgossKB { Title = "KB Wave3", CategoryId = 1, Detail = "Chi tiết" } }, null));
        Assert.True(kbRes.GetProperty("Success").GetBoolean());
        var kbSearch = ParseResult(await ig.iGoss_KBSearch(new MgRQ_Conversation { Keyword = "Wave3" }));
        Assert.Equal(1, kbSearch.GetProperty("Data").GetProperty("ItemCount").GetInt64());

        var iconSave = ParseResult(await ig.iGoss_AssistantMenuIconSave(new MgRQ_Conversation { WAUserCode = "kien", url = "/img/bot.png" }));
        Assert.Equal("/img/bot.png", iconSave.GetProperty("Data").GetString());
    }

    // ========================================================================
    // C. Wave 3 Tests: DMSController (34 actions)
    // ========================================================================

    [Fact]
    public async Task DMS_CalcPrm_OrderSaveApprove_PaymentProcess_AndAuthGuards()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        // Private endpoint thiếu Bearer -> Authorize is false
        var noAuthDms = AttachAuth(new DMSController(db, cfg), bearerToken: null);
        var deny = ParseResult(await noAuthDms.WA_Ord_OrderSO_Get(new MgRQ_Ord_OrderSO()));
        Assert.False(deny.GetProperty("Success").GetBoolean());

        // Public WA_MstSv_ProductCenter_ApiUrl_Get không cần Bearer
        var pub = ParseResult(await noAuthDms.WA_MstSv_ProductCenter_ApiUrl_Get(new MgRQ_MstSv_Sys_User { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        Assert.True(pub.GetProperty("Success").GetBoolean());

        var dms = AttachAuth(new DMSController(db, cfg));

        // 1. Tính KM tự động
        var calc = ParseResult(await dms.WA_Ord_Order_CalcPrm(new MgRQ_Ord_Order
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Ord_Order = new MgOrd_OrderCalcDto { CustomerCodeSys = "CUS001" },
            Lst_Ord_OrderDtl = new() { new MgOrd_OrderLineDto { ProductCode = "PRD001", Qty = 3, UnitPrice = 100000, VATRate = 10 } }
        }, null));
        Assert.True(calc.GetProperty("Success").GetBoolean());
        Assert.Equal(30000.0, calc.GetProperty("Data").GetProperty("Ord_Order").GetProperty("TotalValDiscount").GetDouble());

        // 2. Tạo & Duyệt đơn SO + chặn duyệt lại
        var saveSo = ParseResult(await dms.WA_Ord_OrderSO_Save(new MgRQ_Ord_OrderSO
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Ord_OrderSO = new OrdOrderSO { CustomerCodeSys = "CUS001", CustomerName = "Test DMS" },
            Lst_Ord_OrderSODtl = new() { new OrdOrderSODtl { ProductCode = "PRD001", QtyOrd = 2, QtyAppr = 2, UPOrd = 100000, UPAppr = 100000 } }
        }, null));
        Assert.True(saveSo.GetProperty("Success").GetBoolean());
        var soNo = saveSo.GetProperty("Data").GetProperty("Lst_Ord_OrderSO")[0].GetProperty("OrderSONoSys").GetString()!;

        var apprSo = ParseResult(await dms.WA_Ord_OrderSO_Approve(new MgRQ_Ord_OrderSO { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", orderSONoSys = soNo }, null));
        Assert.True(apprSo.GetProperty("Success").GetBoolean());

        var reAppr = ParseResult(await dms.WA_Ord_OrderSO_Approve(new MgRQ_Ord_OrderSO { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", orderSONoSys = soNo }, null));
        Assert.False(reAppr.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.DMS_Ord_OrderSO_Approve, reAppr.GetProperty("ErrorData").GetProperty("ErrorCode").GetString());

        // 3. Tạo & Xử lý thanh toán cập nhật TotalValPmt trên SO
        var savePmt = ParseResult(await dms.WA_Pmt_PaymentOrder_Save(new MgRQ_Pmt_PaymentOrder
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Pmt_PaymentOrder = new PmtPaymentOrder { OrderNoSys = soNo, PmtVal = 120000, PmtMethodType = "CASH" }
        }, null, null));
        var pmtNo = savePmt.GetProperty("Data").GetProperty("Lst_Pmt_PaymentOrder")[0].GetProperty("PmtOrdNoSys").GetString()!;

        var procPmt = ParseResult(await dms.WA_Pmt_PaymentOrder_Process(new MgRQ_Pmt_PaymentOrder { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", pmtOrdNoSys = pmtNo }, null));
        Assert.True(procPmt.GetProperty("Success").GetBoolean());

        var soAfter = await db.OrdOrderSOs.AsNoTracking().FirstAsync(x => x.OrderSONoSys == soNo);
        Assert.Equal(120000.0, soAfter.TotalValPmt);
        Assert.Equal(80000.0, soAfter.TotalValRemain);

        // 4. Bảng giá theo điều kiện
        var priceRes = ParseResult(await dms.WA_Mst_PrdPrice_GetByListCondition(JsonSerializer.Serialize(new { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", productCode = "PRD001" })));
        Assert.True(priceRes.GetProperty("Success").GetBoolean(), priceRes.ToString());
        Assert.True(priceRes.GetProperty("Data").GetProperty("Lst_Mst_PrdPriceDtl").GetArrayLength() >= 1, priceRes.ToString());
    }

    // ========================================================================
    // D. Wave 3 Tests: QContractController (24 actions)
    // ========================================================================

    [Fact]
    public async Task QContract_FullWorkflow_SaveCheckerSignSendMail_Dashboard_AndLogin()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _ = db; await using var __ = conn;

        var pubQc = AttachAuth(new QContractController(db, cfg), bearerToken: null);

        // Private endpoint thiếu Bearer -> fail
        var deny = ParseResult(await pubQc.WA_Contract_Contract_Get(new MgRQ_Contract_Contract()));
        Assert.False(deny.GetProperty("Success").GetBoolean());

        // Public GetWithoutLogin -> pass
        var pubGet = ParseResult(await pubQc.WA_Contract_Contract_GetWithoutLogin(new MgRQ_Contract_Contract { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", contractCode = "HD20260001" }));
        Assert.True(pubGet.GetProperty("Success").GetBoolean());

        // Login âm (sai pass) -> MgErr.QContract_User_Login; Login dương -> pass
        var badLogin = ParseResult(await pubQc.WA_MstSv_Sys_User_Login(new MgRQ_MstSv_Sys_User
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            MstSv_Sys_User = new SysUserAccount { UserCode = "kien", UserPassword = "WRONG" }
        }));
        Assert.False(badLogin.GetProperty("Success").GetBoolean());
        Assert.Equal(MgErr.QContract_User_Login, badLogin.GetProperty("ErrorData").GetProperty("ErrorCode").GetString());

        var okLogin = ParseResult(await pubQc.WA_MstSv_Sys_User_Login(new MgRQ_MstSv_Sys_User
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            MstSv_Sys_User = new SysUserAccount { UserCode = "kien", UserPassword = "123" }
        }));
        Assert.True(okLogin.GetProperty("Success").GetBoolean());

        var qc = AttachAuth(new QContractController(db, cfg));

        // 1. Lưu hợp đồng mới + Checker + Party
        var saveRes = ParseResult(await qc.WA_Contract_Contract_Save(new MgRQ_Contract_Contract
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Contract_Contract = new ContractContract { ContractName = "HĐ Wave3 Test", ContractType = "SALES", ValContract = 10000000, ValExchange = 10000000 },
            Lst_Contract_Checker = new() { new ContractChecker { UserCode = "kien", Idx = 1, FlagChecker = "1", FlagCheck = "0" } },
            Lst_Contract_ContractParty = new() { new ContractContractParty { PartyCode = "PARTY_B", CustomerName = "Khách Test", CustomerEmail = "test@vinacore.vn" } }
        }));
        Assert.True(saveRes.GetProperty("Success").GetBoolean());
        var code = saveRes.GetProperty("Data").GetProperty("Lst_Contract_Contract")[0].GetProperty("ContractCode").GetString()!;

        // 2. Checker Accept -> APPROVED
        var chkRes = ParseResult(await qc.WA_Contract_Checker_Accept(new MgRQ_Contract_Checker
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            Contract_Checker = new ContractChecker { ContractCode = code, UserCode = "kien" }
        }));
        Assert.Equal("APPROVED", chkRes.GetProperty("Data").GetProperty("Lst_Contract_Contract")[0].GetProperty("ContractStatus").GetString());

        // 3. ESign + SendMail -> SIGNED + lịch sử gửi
        var signRes = ParseResult(await qc.WA_Contract_SaveAndSignAndSendMail(new MgESignModel
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
            ContractModel = new MgContractModelDto { ContractCode = code, ContractFileVersion = "v3" }
        }, "+7", "0"));
        Assert.Equal("SIGNED", signRes.GetProperty("Data").GetProperty("Contract_Contract").GetProperty("ContractStatus").GetString());

        var histRes = ParseResult(await qc.WA_Contract_SendHist_Get(new MgRQ_Contract_SendHist { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Contractcode = code }));
        Assert.True(histRes.GetProperty("Data").GetProperty("Lst_Contract_SendHist").GetArrayLength() >= 1);

        // 4. Dashboard aggregation
        var dashRes = ParseResult(await qc.WA_Rpt_ContractForDashboard_Get(new MgRQ_Rpt_ContractForDashboard { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        Assert.True(dashRes.GetProperty("Data").GetProperty("TotalContracts").GetInt32() >= 2);
    }
}
