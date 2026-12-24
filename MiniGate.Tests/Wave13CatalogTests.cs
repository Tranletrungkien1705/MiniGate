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

public class Wave13CatalogTests
{
    private static (AppDbContext db, IConfiguration cfg, SqliteConnection conn) CreateEnv()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var orgCtx = new TenantContext { OrgId = TenantContext.DefaultOrgId };
        var db = new AppDbContext(opts, orgCtx);
        db.Database.EnsureCreated();
        Seeder.SeedAsync(db).GetAwaiter().GetResult();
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

    private static T AttachAuth<T>(T ctrl, string token = "gk_demo_mobile") where T : Controller
    {
        var http = new DefaultHttpContext();
        http.Request.Method = "POST";
        http.Request.Headers["Authorization"] = $"Bearer {token}";
        http.Request.Headers["OrgId"] = "1001";
        ctrl.ControllerContext = new ControllerContext { HttpContext = http };
        return ctrl;
    }

    private static JsonElement ParseResult(IActionResult res)
    {
        var val = (res as JsonResult)?.Value ?? (res as ObjectResult)?.Value
            ?? throw new InvalidOperationException($"Unexpected result: {res.GetType().Name}");
        return JsonDocument.Parse(JsonSerializer.Serialize(val)).RootElement;
    }

    [Fact]
    public async Task QuenMatKhau_SaiMaNamLan_ThiMaBiHuy_VaMatKhauMoiDuocBam()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _db = db;
        await using var _conn = conn;
        var ctrl = AttachAuth(new GatewayCoreController(db, cfg));
        var user = new InosUserProfile { UserCode = "quen01", Email = "quen01@example.test", FlagActive = "1", FlagDeleted = "0" };
        db.InosUserProfiles.Add(user);
        await db.SaveChangesAsync();
        async Task<bool> Reset(string code) => ParseResult(await ctrl.Inos_ResetPassword(new MgRQ_InosUser
        {
            GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Email = user.Email, Code = code, Password = "MatKhauMoi1"
        })).GetProperty("Success").GetBoolean();
        Task Send() => ctrl.Inos_SendForgotPassword(new MgRQ_InosUser { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", UserCode = user.UserCode });

        await Send();
        var code = user.VerificationCode;
        for (var i = 0; i < 5; i++) Assert.False(await Reset("sai"));
        Assert.False(await Reset(code));

        await Send();
        Assert.True(await Reset(user.VerificationCode));
        Assert.NotEqual("MatKhauMoi1", user.Password);
        Assert.True(MiniGate.Services.MgPasswordHelper.Verify(user.Password, "MatKhauMoi1"));
    }

    [Fact]
    public async Task Wave13_Model_Spec_SpecPrice_ProductID_And_MobileCatalogSync_Work()
    {
        var (db, cfg, conn) = CreateEnv();
        await using var _db = db;
        await using var _conn = conn;

        // 1. MstModel CRUD + anti-wipe
        var mdlCtrl = AttachAuth(new MstModelController(db, cfg));
        var mGet = ParseResult(await mdlCtrl.WA_Mst_Model_Get(new MgRQ_Mst_Model { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
        Assert.True(mGet.GetProperty("Success").GetBoolean());
        Assert.True(mGet.GetProperty("Data").GetProperty("Lst_Mst_Model").GetArrayLength() >= 4);

        var mCreate = ParseResult(await mdlCtrl.WA_Mst_Model_Create(new MgRQ_Mst_Model
        {
            GwUserCode = "GW_USER",
            GwPassword = "GW_PASSWORD",
            Mst_Model = new MstModel { ModelCode = "MDL-TEST-01", ModelName = "Zebra Test Series", BrandCode = "BR-HYUNDAI", Remark = "Keep" }
        }));
        Assert.True(mCreate.GetProperty("Success").GetBoolean());

        var mUpd = ParseResult(await mdlCtrl.WA_Mst_Model_Update(new MgRQ_Mst_Model
        {
            GwUserCode = "GW_USER",
            GwPassword = "GW_PASSWORD",
            Ft_Cols_Upd = "Mst_Model.ModelName",
            Mst_Model = new MstModel { ModelCode = "MDL-TEST-01", ModelName = "Zebra Test Updated", Remark = "ShouldNotWipe" }
        }));
        Assert.True(mUpd.GetProperty("Success").GetBoolean());
        var dbModel = await db.MstModels.AsNoTracking().FirstAsync(x => x.ModelCode == "MDL-TEST-01");
        Assert.Equal("Zebra Test Updated", dbModel.ModelName);
        Assert.Equal("Keep", dbModel.Remark);

        // Ảnh phải nằm trên máy chủ (trước đây chỉ lưu trong trình duyệt) và không bị xóa khi sửa cột khác.
        foreach (var (cols, media) in new[] { ("Mst_Model.MediaUrls", "/api/v1/vina-media/file/a1"), ("Mst_Model.ModelName", "") })
            ParseResult(await mdlCtrl.WA_Mst_Model_Update(new MgRQ_Mst_Model
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", Ft_Cols_Upd = cols,
                Mst_Model = new MstModel { ModelCode = "MDL-TEST-01", ModelName = "Zebra Test Updated", MediaUrls = media }
            }));
        Assert.Equal("/api/v1/vina-media/file/a1", (await db.MstModels.AsNoTracking().FirstAsync(x => x.ModelCode == "MDL-TEST-01")).MediaUrls);

        // 2. MstSpec CRUD + Exist_Active + CheckListDB
        var specCtrl = AttachAuth(new MstSpecController(db, cfg));
        Assert.True(ParseResult(await specCtrl.WA_Mst_Spec_Add(new MgRQ_Mst_Spec
        {
            GwUserCode = "GW_USER",
            GwPassword = "GW_PASSWORD",
            Mst_Spec = new MstSpec { SpecCode = "SPEC-TEST-01", SpecName = "Spec Test", ModelCode = "MDL-TEST-01", DefaultUnitCode = "CAI" }
        })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await specCtrl.WA_Mst_Spec_Upd(new MgRQ_Mst_Spec
        {
            GwUserCode = "GW_USER",
            GwPassword = "GW_PASSWORD",
            Mst_Spec = new MstSpec { SpecCode = "SPEC-TEST-01", Color = "Xanh" }
        })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await specCtrl.WA_Mst_Spec_Exist_Active_Get(new MgRQ_Mst_Spec { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" })).GetProperty("Data").GetProperty("Lst_Mst_Spec").GetArrayLength() >= 5);
        Assert.True(ParseResult(await specCtrl.WA_Mst_Spec_CheckListDB(new MgRQ_Mst_Spec { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", specCode = "SPEC-TEST-01" })).GetProperty("Data").GetProperty("Lst_Mst_Spec").GetArrayLength() == 1);

        // 3. MstSpecPrice CRUD
        var priceCtrl = AttachAuth(new MstSpecPriceController(db, cfg));
        Assert.True(ParseResult(await priceCtrl.WA_Mst_SpecPrice_Create(new MgRQ_Mst_SpecPrice
        {
            GwUserCode = "GW_USER",
            GwPassword = "GW_PASSWORD",
            Mst_SpecPrice = new MstSpecPrice { SpecCode = "SPEC-TEST-01", UnitCode = "CAI", BuyPrice = 500000, SellPrice = 750000 }
        })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await priceCtrl.WA_Mst_SpecPrice_Update(new MgRQ_Mst_SpecPrice
        {
            GwUserCode = "GW_USER",
            GwPassword = "GW_PASSWORD",
            Mst_SpecPrice = new MstSpecPrice { SpecCode = "SPEC-TEST-01", UnitCode = "CAI", SellPrice = 800000 }
        })).GetProperty("Success").GetBoolean());

        // 4. PrdProductID CRUD + CheckListDB
        var pidCtrl = AttachAuth(new PrdProductIDController(db, cfg));
        Assert.True(ParseResult(await pidCtrl.WA_Prd_ProductID_Create(new MgRQ_Prd_ProductID
        {
            GwUserCode = "GW_USER",
            GwPassword = "GW_PASSWORD",
            Prd_ProductID = new PrdProductID { ProductID = "PID-TEST-999", SpecCode = "SPEC-TEST-01", LOTNo = "LOT-T9" }
        })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await pidCtrl.WA_Prd_ProductID_CheckListDB(new MgRQ_Prd_ProductID { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", productID = "PID-TEST-999" })).GetProperty("Data").GetProperty("Lst_Prd_ProductID").GetArrayLength() == 1);

        // 5. Mobile Catalog Sync
        var pcCtrl = AttachAuth(new MGProductCenterController(db, cfg));
        var syncRes = ParseResult(await pcCtrl.SyncCatalog(new MgRQ_MobileCatalogSync { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", DeviceCode = "PDA-TEST" }));
        Assert.True(syncRes.GetProperty("Success").GetBoolean());
        var counts = syncRes.GetProperty("Data").GetProperty("Counts");
        Assert.True(counts.GetProperty("Models").GetInt32() >= 5);
        Assert.True(counts.GetProperty("Specs").GetInt32() >= 5);
        Assert.True(counts.GetProperty("SpecPrices").GetInt32() >= 5);
        Assert.True(counts.GetProperty("ProductIDs").GetInt32() >= 4);

        // Cleanup deletes
        Assert.True(ParseResult(await pidCtrl.WA_Prd_ProductID_Delete(new MgRQ_Prd_ProductID { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", productID = "PID-TEST-999" })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await priceCtrl.WA_Mst_SpecPrice_Delete(new MgRQ_Mst_SpecPrice { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", specCode = "SPEC-TEST-01" })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await specCtrl.WA_Mst_Spec_Del(new MgRQ_Mst_Spec { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", specCode = "SPEC-TEST-01" })).GetProperty("Success").GetBoolean());
        Assert.True(ParseResult(await mdlCtrl.WA_Mst_Model_Delete(new MgRQ_Mst_Model { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", modelCode = "MDL-TEST-01" })).GetProperty("Success").GetBoolean());
    }
}
