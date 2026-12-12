using System.Security.Cryptography;
using System.Text;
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
/// Kiểm thử đơn vị toàn diện cho các bản vá Wave 1 Auditor + Wave 2 (EQRController &amp; QRBrandController),
/// bao gồm xác thực JWT RS256/HS256, MigrateSqliteAutoAsync idempotent, guard nghiệp vụ, tồn kho &amp; Lot/Serial.
/// </summary>
public class Wave1And2Tests
{
    private static readonly JsonSerializerOptions PascalOpts = new() { PropertyNamingPolicy = null, PropertyNameCaseInsensitive = true };

    private static (AppDbContext db, IConfiguration cfg, SqliteConnection conn) CreateEnv(Dictionary<string, string?>? extraCfg = null, bool seed = true)
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        db.Database.EnsureCreated();
        if (seed)
        {
            Seeder.SeedAsync(db).GetAwaiter().GetResult();
        }
        var dict = new Dictionary<string, string?>
        {
            ["Biz_GwUserCode"] = "GW_USER",
            ["Biz_GwPassword"] = "GW_PASSWORD",
            ["MbGAccessToken"] = "",
            ["ProductCenterApiUrl"] = "https://pim.test.local"
        };
        if (extraCfg != null)
            foreach (var kv in extraCfg) dict[kv.Key] = kv.Value;

        var cfg = new ConfigurationBuilder().AddInMemoryCollection(dict).Build();
        return (db, cfg, conn);
    }

    private static T AttachAuth<T>(T ctrl, string? bearerToken = "Bearer gk_demo_mobile", string orgId = "7368001000", string netId = "7368001000") where T : Controller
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

    private static string B64Url(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string SignHs256(string secret, long expOffsetSec = 3600)
    {
        var hdr = B64Url(Encoding.UTF8.GetBytes("{\"alg\":\"HS256\",\"typ\":\"JWT\"}"));
        var exp = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + expOffsetSec;
        var pay = B64Url(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { sub = "u1", unique_name = "testuser", exp })));
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var sig = B64Url(hmac.ComputeHash(Encoding.ASCII.GetBytes($"{hdr}.{pay}")));
        return $"{hdr}.{pay}.{sig}";
    }

    private static (string Jwt, string JwksJson) CreateRs256JwtAndJwks(long expOffsetSec = 3600)
    {
        using var rsa = RSA.Create(2048);
        var pub = rsa.ExportParameters(false);
        var kid = "test-kid-1";
        var jwks = JsonSerializer.Serialize(new
        {
            keys = new[]
            {
                new { kty = "RSA", kid, use = "sig", alg = "RS256", n = B64Url(pub.Modulus!), e = B64Url(pub.Exponent!) }
            }
        });
        var hdr = B64Url(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { alg = "RS256", typ = "JWT", kid })));
        var exp = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + expOffsetSec;
        var pay = B64Url(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { sub = "kien", name = "Kien", exp })));
        var input = Encoding.ASCII.GetBytes($"{hdr}.{pay}");
        var sig = B64Url(rsa.SignData(input, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
        return ($"{hdr}.{pay}.{sig}", jwks);
    }

    // ────────────────────────────────────────────────────────────────────────
    // 1. Bảo mật JWT + Gateway Auth + MigrateSqliteAutoAsync
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task JwtVerification_RejectsForgedExpired_AcceptsValidRs256AndHs256()
    {
        var (validRsJwt, jwksJson) = CreateRs256JwtAndJwks(3600);
        var (expiredRsJwt, _) = CreateRs256JwtAndJwks(-300);
        var secret = "super-secret-minigate-test-key-32bytes!!";
        var validHsJwt = SignHs256(secret, 3600);
        var tamperedHsJwt = validHsJwt[..^4] + "ABCD";
        var unsignedAlgNone = $"{B64Url(Encoding.UTF8.GetBytes("{\"alg\":\"none\"}"))}." +
                              $"{B64Url(Encoding.UTF8.GetBytes($"{{\"sub\":\"hacker\",\"exp\":{DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 3600}}}"))}.sig";

        var (db, cfg, conn) = CreateEnv(new() { ["Jwt:JwksJson"] = jwksJson, ["Jwt:HmacSecret"] = secret });
        using (conn)
        {
            // Forged alg=none -> fail
            var cBad1 = AttachAuth(new InventoryController(db, cfg), $"Bearer {unsignedAlgNone}");
            var rBad1 = ParseResult(await cBad1.WA_Mst_Inventory_Get(new MgRQ_Mst_Inventory { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
            Assert.False(rBad1.GetProperty("Success").GetBoolean());

            // Tampered HS256 -> fail
            var cBad2 = AttachAuth(new InventoryController(db, cfg), $"Bearer {tamperedHsJwt}");
            var rBad2 = ParseResult(await cBad2.WA_Mst_Inventory_Get(new MgRQ_Mst_Inventory { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
            Assert.False(rBad2.GetProperty("Success").GetBoolean());

            // Expired RS256 -> fail
            var cBad3 = AttachAuth(new InventoryController(db, cfg), $"Bearer {expiredRsJwt}");
            var rBad3 = ParseResult(await cBad3.WA_Mst_Inventory_Get(new MgRQ_Mst_Inventory { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
            Assert.False(rBad3.GetProperty("Success").GetBoolean());

            // Valid HS256 -> pass
            var cOkHs = AttachAuth(new InventoryController(db, cfg), $"Bearer {validHsJwt}");
            var rOkHs = ParseResult(await cOkHs.WA_Mst_Inventory_Get(new MgRQ_Mst_Inventory { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
            Assert.True(rOkHs.GetProperty("Success").GetBoolean());

            // Valid RS256 -> pass
            var cOkRs = AttachAuth(new EQRController(db, cfg), $"Bearer {validRsJwt}");
            var rOkRs = ParseResult(await cOkRs.WA_Inv_GenTimes_Get(new MgRQ_Inv_GenTimes { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
            Assert.True(rOkRs.GetProperty("Success").GetBoolean());
        }
    }

    [Fact]
    public async Task InventorySeq_ChecksGatewayAuthentication()
    {
        var (db, cfg, conn) = CreateEnv();
        using (conn)
        {
            var ctrl = AttachAuth(new InventoryController(db, cfg));
            var bad = ParseResult(await ctrl.WA_InventoryInNo_GetSeq(new MgWARQBase { GwUserCode = "WRONG", GwPassword = "GW_PASSWORD" }));
            Assert.False(bad.GetProperty("Success").GetBoolean());
            Assert.Equal(MgErr.CmSys_GatewayAuthenticateFailed, bad.GetProperty("ErrorData").GetProperty("ErrorCode").GetString());

            var ok = ParseResult(await ctrl.WA_InventoryInNo_GetSeq(new MgWARQBase { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
            Assert.True(ok.GetProperty("Success").GetBoolean());
        }
    }

    [Fact]
    public async Task MigrateSqliteAutoAsync_CreatesMissingTablesAndColumnsIdempotently()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        using (conn)
        {
            // Giả lập DB cũ chỉ có bảng MstDevices thiếu cột DeviceDescription và thiếu toàn bộ bảng Wave 2
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "CREATE TABLE MstDevices (Id INTEGER PRIMARY KEY AUTOINCREMENT, OrgId TEXT NOT NULL, DeviceID TEXT NOT NULL);";
                cmd.ExecuteNonQuery();
            }

            var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
            var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });

            await Seeder.MigrateSqliteAutoAsync(db);
            // Chạy lần 2 phải idempotent không lỗi
            await Seeder.MigrateSqliteAutoAsync(db);

            // Xác nhận cột DeviceDescription đã được ALTER ADD vào MstDevices
            var cols = new List<string>();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "PRAGMA table_info('MstDevices')";
                using var rd = cmd.ExecuteReader();
                while (rd.Read()) cols.Add(rd.GetString(1));
            }
            Assert.Contains("DeviceDescription", cols);

            // Xác nhận các bảng Wave 2 mới đã được tạo
            var tables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table'";
                using var rd = cmd.ExecuteReader();
                while (rd.Read()) tables.Add(rd.GetString(0));
            }
            Assert.Contains("MstNNTs", tables);
            Assert.Contains("InvFFrmOuts", tables);
            Assert.Contains("RptSvNDStorePoints", tables);
            Assert.Contains("EltsEtemQueryLogs", tables);
        }
    }

    // ────────────────────────────────────────────────────────────────────────
    // 2. Vá lỗi Wave 1 Auditor (InventoryController + InBrandController)
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task InventoryOut_Appr_RejectsGroupedMultiLineOverdraw()
    {
        var (db, cfg, conn) = CreateEnv();
        using (conn)
        {
            // Thiết lập tồn kho chính xác 10 cho (KHO_TONG, SP_OVER)
            db.InvInventoryBalances.Add(new InvInventoryBalance { InvCode = "KHO_TONG", ProductCode = "SP_OVER", QtyTotalOK = 10, QtyAvailOK = 10, NetworkID = "7368001000", OrgID = "7368001000" });
            await db.SaveChangesAsync();

            var ctrl = AttachAuth(new InventoryController(db, cfg));
            var saveRes = ParseResult(await ctrl.WA_InvF_InventoryOut_Save(new MgRQ_InvF_InventoryOut
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
                InvF_InventoryOut = new InvFInventoryOut { IF_InvOutNo = "PX_OVER_01", InvCodeOut = "KHO_TONG", InvOutType = "XUATBAN" },
                Lst_InvF_InventoryOutDtl = new()
                {
                    new() { InvCodeOutActual = "KHO_TONG", ProductCode = "SP_OVER", Qty = 6, UnitCode = "CAI" },
                    new() { InvCodeOutActual = "KHO_TONG", ProductCode = "SP_OVER", Qty = 6, UnitCode = "CAI" }
                }
            }, null));
            Assert.True(saveRes.GetProperty("Success").GetBoolean());

            // 6 + 6 = 12 > 10 => PHẢI lỗi thiếu tồn kho (mỗi dòng riêng <= 10 nhưng gom tổng vượt tồn)
            var jsonBody = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", invOutNo = "PX_OVER_01" }));
            ctrl.ControllerContext.HttpContext.Request.ContentType = "application/json";
            ctrl.ControllerContext.HttpContext.Request.Body = new MemoryStream(jsonBody);
            var apprRes = ParseResult(await ctrl.WA_InvF_InventoryOut_Appr("PX_OVER_01", "test", "ADMIN"));
            Assert.False(apprRes.GetProperty("Success").GetBoolean());
            Assert.Equal(MgErr.InvF_InventoryOut_InsufficientStock, apprRes.GetProperty("ErrorData").GetProperty("ErrorCode").GetString());
        }
    }

    [Fact]
    public async Task MoveOrd_SaveAndAppr_PreservesAndMovesLotsAndSerials()
    {
        var (db, cfg, conn) = CreateEnv();
        using (conn)
        {
            db.InvInventoryBalances.Add(new InvInventoryBalance { InvCode = "KHO_A", ProductCode = "SP_M", QtyTotalOK = 20, QtyAvailOK = 20, NetworkID = "7368001000", OrgID = "7368001000" });
            db.InvInventoryBalanceLots.Add(new InvInventoryBalanceLot { InvCode = "KHO_A", ProductCode = "SP_M", ProductLotNo = "LOT_M1", QtyTotalOK = 10, QtyAvailOK = 10, NetworkID = "7368001000" });
            db.InvInventoryBalanceSerials.Add(new InvInventoryBalanceSerial { InvCode = "KHO_A", ProductCode = "SP_M", SerialNo = "SER_M1", ProductLotNo = "LOT_M1", NetworkID = "7368001000" });
            await db.SaveChangesAsync();

            var ctrl = AttachAuth(new InventoryController(db, cfg));
            var saveRes = ParseResult(await ctrl.WA_InvF_MoveOrd_Save(new MgRQ_InvF_MoveOrd
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
                InvF_MoveOrd = new InvFMoveOrd { IF_MONo = "MO_TEST_01", InvCodeOut = "KHO_A", InvCodeIn = "KHO_B", Remark = "Dieu chuyen Lot Serial" },
                Lst_InvF_MoveOrdDtl = new() { new() { ProductCode = "SP_M", Qty = 4, UnitCode = "CAI" } },
                Lst_InvF_MoveOrdInstLot = new() { new() { ProductCode = "SP_M", ProductLotNo = "LOT_M1", Qty = 4 } },
                Lst_InvF_MoveOrdInstSerial = new() { new() { ProductCode = "SP_M", SerialNo = "SER_M1", ProductLotNo = "LOT_M1" } }
            }, null));
            Assert.True(saveRes.GetProperty("Success").GetBoolean());
            Assert.Single(await db.InvFMoveOrdInstLots.Where(x => x.IF_MONo == "MO_TEST_01").ToListAsync());
            Assert.Single(await db.InvFMoveOrdInstSerials.Where(x => x.IF_MONo == "MO_TEST_01").ToListAsync());

            var apprRes = ParseResult(await ctrl.WA_InvF_MoveOrd_Appr(new MgRQ_InvF_MoveOrd
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
                InvF_MoveOrd = new InvFMoveOrd { IF_MONo = "MO_TEST_01" }
            }));
            Assert.True(apprRes.GetProperty("Success").GetBoolean());

            var lotOut = await db.InvInventoryBalanceLots.FirstAsync(x => x.InvCode == "KHO_A" && x.ProductLotNo == "LOT_M1");
            var lotIn = await db.InvInventoryBalanceLots.FirstAsync(x => x.InvCode == "KHO_B" && x.ProductLotNo == "LOT_M1");
            var ser = await db.InvInventoryBalanceSerials.FirstAsync(x => x.SerialNo == "SER_M1");
            Assert.Equal(6, lotOut.QtyTotalOK);
            Assert.Equal(4, lotIn.QtyTotalOK);
            Assert.Equal("KHO_B", ser.InvCode);
        }
    }

    [Fact]
    public async Task InvAudit_Appr_UpdatesBalanceLotAndSerial()
    {
        var (db, cfg, conn) = CreateEnv();
        using (conn)
        {
            db.InvInventoryBalances.Add(new InvInventoryBalance { InvCode = "KHO_AUD", ProductCode = "SP_AUD", QtyTotalOK = 10, QtyAvailOK = 10 });
            db.InvInventoryBalanceLots.Add(new InvInventoryBalanceLot { InvCode = "KHO_AUD", ProductCode = "SP_AUD", ProductLotNo = "LOT_A1", QtyTotalOK = 10, QtyAvailOK = 10 });
            await db.SaveChangesAsync();

            var ctrl = AttachAuth(new InventoryController(db, cfg));
            var saveRes = ParseResult(await ctrl.WA_InvF_InvAudit_Save(new MgRQ_InvF_InvAudit
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
                InvF_InvAudit = new InvFInvAudit { IF_InvAudNo = "AUD_TEST_01", InvCodeAudit = "KHO_AUD" },
                Lst_InvF_InvAuditDtl = new() { new() { ProductCode = "SP_AUD", InvCodeActual = "KHO_AUD", QtyInit = 10, QtyActual = 8 } },
                Lst_InvF_InvAuditInstLot = new() { new() { ProductCode = "SP_AUD", InvCodeActual = "KHO_AUD", ProductLotNo = "LOT_A1", QtyInit = 10, QtyActual = 8 } },
                Lst_InvF_InvAuditInstSerial = new() { new() { ProductCode = "SP_AUD", InvCodeActual = "KHO_AUD", SerialNo = "SER_AUD_NEW", ProductLotNo = "LOT_A1", FlagExist = "1" } }
            }, null));
            Assert.True(saveRes.GetProperty("Success").GetBoolean());

            var apprRes = ParseResult(await ctrl.WA_InvF_InvAudit_Appr(new MgRQ_InvF_InvAudit
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
                invAudNo = "AUD_TEST_01"
            }));
            Assert.True(apprRes.GetProperty("Success").GetBoolean());

            var bal = await db.InvInventoryBalances.FirstAsync(x => x.InvCode == "KHO_AUD" && x.ProductCode == "SP_AUD");
            var lot = await db.InvInventoryBalanceLots.FirstAsync(x => x.InvCode == "KHO_AUD" && x.ProductLotNo == "LOT_A1");
            var ser = await db.InvInventoryBalanceSerials.FirstOrDefaultAsync(x => x.InvCode == "KHO_AUD" && x.SerialNo == "SER_AUD_NEW");
            Assert.Equal(8, bal.QtyTotalOK);
            Assert.Equal(8, lot.QtyTotalOK);
            Assert.NotNull(ser);
        }
    }

    [Fact]
    public async Task InventoryIn_Save_PreservesOmittedFieldsAndSupportsFlagIsDelete()
    {
        var (db, cfg, conn) = CreateEnv();
        using (conn)
        {
            var ctrl = AttachAuth(new InventoryController(db, cfg));
            var r1 = ParseResult(await ctrl.WA_InvF_InventoryIn_Save(new MgRQ_InvF_InventoryIn
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
                InvF_InventoryIn = new InvFInventoryIn { IF_InvInNo = "PN_PRESERVE_01", InvCodeIn = "KHO_TONG", CustomerCode = "NCC01", Remark = "Goc", InvInDesc = "Mo ta goc", InvFCFInCode01 = "F01" },
                Lst_InvF_InventoryInDtl = new() { new() { ProductCode = "SP001", InvCodeInActual = "KHO_TONG", Qty = 5, UnitCode = "CAI" } }
            }, null));
            Assert.True(r1.GetProperty("Success").GetBoolean());

            // Partial update không truyền CustomerCode/InvInDesc/InvFCFInCode01 -> không bị wipe
            var r2 = ParseResult(await ctrl.WA_InvF_InventoryIn_Save(new MgRQ_InvF_InventoryIn
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
                InvF_InventoryIn = new InvFInventoryIn { IF_InvInNo = "PN_PRESERVE_01", InvCodeIn = "KHO_TONG", Remark = "Da sua" }
            }, null));
            Assert.True(r2.GetProperty("Success").GetBoolean());
            var saved = await db.InvFInventoryIns.FirstAsync(x => x.IF_InvInNo == "PN_PRESERVE_01");
            Assert.Equal("NCC01", saved.CustomerCode);
            Assert.Equal("Mo ta goc", saved.InvInDesc);
            Assert.Equal("F01", saved.InvFCFInCode01);
            Assert.Equal("Da sua", saved.Remark);

            // FlagIsDelete = "1" -> xóa phiếu PENDING
            var rDel = ParseResult(await ctrl.WA_InvF_InventoryIn_Save(new MgRQ_InvF_InventoryIn
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
                FlagIsDelete = "1",
                InvF_InventoryIn = new InvFInventoryIn { IF_InvInNo = "PN_PRESERVE_01" }
            }, null));
            Assert.True(rDel.GetProperty("Success").GetBoolean());
            Assert.Null(await db.InvFInventoryIns.FirstOrDefaultAsync(x => x.IF_InvInNo == "PN_PRESERVE_01"));
        }
    }

    [Fact]
    public async Task InBrand_PublicPin_BoxDuplicate_And_CanonicalBrokenStamp()
    {
        var (db, cfg, conn) = CreateEnv();
        using (conn)
        {
            db.InvInventoryVerifiedIDs.AddRange(
                new InvInventoryVerifiedID { IDNo = "ID_PIN_01", SecretNo = "PIN999", ProductCode = "SP001", InvCode = "KHO_TONG", FlagUI = "1", Status = "IN" },
                new InvInventoryVerifiedID { IDNo = "ID_BOX_DUP", SecretNo = "PIN888", ProductCode = "SP001", InvCode = "KHO_TONG", BoxNo = "BOX_A", FlagBox = "1" }
            );
            db.MapIDInBoxes.Add(new MapIDInBox { BoxNo = "BOX_A", IDNo = "ID_BOX_DUP", ProductCode = "SP001", FlagActive = "1" });
            db.MapIDInBoxes.Add(new MapIDInBox { BoxNo = "BOX_B", IDNo = "ID_PIN_01", ProductCode = "SP001", FlagActive = "1" });
            await db.SaveChangesAsync();

            // 1. Public PIN call WITHOUT Authorization header -> MUST succeed for valid PIN, fail for invalid PIN
            var pubCtrl = AttachAuth(new InBrandController(db, cfg), bearerToken: null);
            var badPin = ParseResult(await pubCtrl.WA_RptSv_InvID_UpdWarrantyDateStartFromPIN(new MgRQ_InvID_UpdWarrantyDateStartFromPIN
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", idNo = "ID_PIN_01", pin = "WRONG"
            }));
            Assert.False(badPin.GetProperty("Success").GetBoolean());
            Assert.Equal(MgErr.InBrand_InvalidPIN, badPin.GetProperty("ErrorData").GetProperty("ErrorCode").GetString());

            var okPin = ParseResult(await pubCtrl.WA_RptSv_InvID_UpdWarrantyDateStartFromPIN(new MgRQ_InvID_UpdWarrantyDateStartFromPIN
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", idNo = "ID_PIN_01", pin = "PIN999", phoneNoUser = "0909998887"
            }));
            Assert.True(okPin.GetProperty("Success").GetBoolean());

            // 2. Map_IDInBox_Upd duplicate check across active boxes + uses real netId (not "DEMO")
            var authCtrl = AttachAuth(new InBrandController(db, cfg), "Bearer gk_demo_mobile", "7368001000", "NET_REAL");
            var dupRes = ParseResult(await authCtrl.WA_Map_IDInBox_Upd(new MgRQ_Map_IDInBox
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", BoxNo = "BOX_B",
                Lst_Map_IDInBox = new() { new() { IDNo = "ID_BOX_DUP", BoxNo = "BOX_B" } }
            }, null));
            Assert.False(dupRes.GetProperty("Success").GetBoolean());
            Assert.Equal(MgErr.InBrand_DuplicateIDInBox, dupRes.GetProperty("ErrorData").GetProperty("ErrorCode").GetString());

            // 3. BrokenStamp_Save writes canonical InvFBrokenStamp + InvFBrokenStampDtl + FlagNG=1
            var bsRes = ParseResult(await authCtrl.WA_InvF_BrokenStamp_Save(new MgRQ_InvF_BrokenStamp
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
                InvF_BrokenStamp = new InvFBrokenStamp { IF_BSNo = "BS_UNIT_01", WorkShopCode = "XUONG_A" },
                Lst_IDNo = new() { "ID_PIN_01" }
            }, null));
            Assert.True(bsRes.GetProperty("Success").GetBoolean());
            var bsHdr = await db.InvFBrokenStamps.FirstAsync(x => x.IF_BSNo == "BS_UNIT_01");
            Assert.Equal("XUONG_A", bsHdr.WorkShopCode);
            Assert.Equal(1, bsHdr.QtyVerify);
            Assert.Single(await db.InvFBrokenStampDtls.Where(x => x.IF_BSNo == "BS_UNIT_01").ToListAsync());
            var ngStamp = await db.InvInventoryVerifiedIDs.FirstAsync(x => x.IDNo == "ID_PIN_01");
            Assert.Equal("1", ngStamp.FlagNG);
        }
    }

    // ────────────────────────────────────────────────────────────────────────
    // 3. Wave 2: EQRController
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task EQR_GenTimes_AddMulti_CanBox_And_OutInv_Guard()
    {
        var (db, cfg, conn) = CreateEnv();
        using (conn)
        {
            var ctrl = AttachAuth(new EQRController(db, cfg));

            var gtSeeded = await db.InvGenTimesList.FirstAsync();
            var gtRes = ParseResult(await ctrl.WA_Inv_GenTimes_Get(new MgRQ_Inv_GenTimes { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
            Assert.True(gtRes.GetProperty("Success").GetBoolean());

            // Thêm lô tem mới gắn với đợt sinh tem hợp lệ
            var addRes = ParseResult(await ctrl.WA_Inv_InventoryVerifiedID_AddMulti_ForGenInvFIn(new MgRQ_Inv_InventoryVerifiedID
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", ProductCode = gtSeeded.ProductCode, InvCode = "KHO_TONG", GenTimesNo = gtSeeded.GenTimesNo,
                Lst_Inv_InventoryVerifiedID = new()
                {
                    new() { IDNo = "EQR_NEW_1", ProductCode = gtSeeded.ProductCode, InvCode = "KHO_TONG", BoxNo = "BOX_U1", FlagUI = "1" },
                    new() { IDNo = "EQR_NOT_IN", ProductCode = gtSeeded.ProductCode, InvCode = "KHO_TONG", FlagUI = "0" }
                }
            }));
            Assert.True(addRes.GetProperty("Success").GetBoolean());

            // Đánh dấu FlagUI="0" cho EQR_NOT_IN để test guard OutInv
            var stNotIn = await db.InvInventoryVerifiedIDs.FirstAsync(x => x.IDNo == "EQR_NOT_IN");
            stNotIn.FlagUI = "0"; stNotIn.Status = "WAIT";
            await db.SaveChangesAsync();

            var outFail = ParseResult(await ctrl.WA_Inv_InventoryVerifiedID_OutInv(new MgRQ_Inv_InventoryVerifiedID_OutInv
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
                Lst_Inv_InventoryVerifiedID = new() { new() { IDNo = "EQR_NOT_IN" } }
            }));
            Assert.False(outFail.GetProperty("Success").GetBoolean());
            Assert.Equal(MgErr.InvID_NotIN, outFail.GetProperty("ErrorData").GetProperty("ErrorCode").GetString());

            // UpdCanFromBox ghép lon vào thùng
            var canRes = ParseResult(await ctrl.WA_Inv_InventoryVerifiedID_UpdCanFromBox(new MgRQ_Inv_InventoryVerifiedID
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
                Lst_Inv_InventoryVerifiedID = new() { new() { IDNo = "EQR_NEW_1", CanNo = "CAN_U1", BoxNo = "BOX_U1" } }
            }));
            Assert.True(canRes.GetProperty("Success").GetBoolean());
            var st = await db.InvInventoryVerifiedIDs.FirstAsync(x => x.IDNo == "EQR_NEW_1");
            Assert.Equal("CAN_U1", st.CanNo);
            Assert.Equal("BOX_U1", st.BoxNo);
        }
    }

    [Fact]
    public async Task EQR_PackBlocks_ProductionSession_Supporter_FrmOut_Invoice()
    {
        var (db, cfg, conn) = CreateEnv();
        using (conn)
        {
            db.InvInventoryVerifiedIDs.Add(new InvInventoryVerifiedID { IDNo = "EQR_BLK_1", ProductCode = "SP001", InvCode = "KHO_TONG", FlagUI = "1", Status = "IN" });
            await db.SaveChangesAsync();

            var ctrl = AttachAuth(new EQRController(db, cfg));

            // 1. Pack Block SamePrd Add -> Upd -> GetAllByIDNo
            var blkAdd = ParseResult(await ctrl.WA_Pack_Block_SamePrd_Add(new MgRQ_DVP_Pack_Block_SamePrd
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
                Pack_Block_SamePrd = new DvpPackBlockSamePrd { BlockNo = "BLKS_U1", ProductCode = "SP001", InvCode = "KHO_TONG", Qty = 10 },
                Lst_Pack_IDInBox = new() { new() { IDNo = "EQR_BLK_1" } }
            }, null));
            Assert.True(blkAdd.GetProperty("Success").GetBoolean());

            var blkById = ParseResult(await ctrl.WA_Pack_Block_SamePrd_GetAllByIDNo(new MgRQ_DVP_Pack_Block_SamePrd
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", IDNo = "EQR_BLK_1"
            }));
            Assert.True(blkById.GetProperty("Success").GetBoolean());
            Assert.True(blkById.GetProperty("Data").GetProperty("Lst_Pack_Block_SamePrd").GetArrayLength() >= 1);

            // 2. Pack Block MixPrd Add
            var mixAdd = ParseResult(await ctrl.WA_Pack_Block_MixPrd_Add(new MgRQ_DVP_Pack_Block_MixPrd
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
                Pack_Block_MixPrd = new DvpPackBlockMixPrd { BlockMixNo = "BLKM_U1", InvCode = "KHO_TONG", BlockType = "MIX" }
            }, null));
            Assert.True(mixAdd.GetProperty("Success").GetBoolean());

            // 3. Production Session + Map_BlockBySession
            var psAdd = ParseResult(await ctrl.WA_InvF_ProductionSession_Add(new MgRQ_InvF_ProductionSession
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD",
                InvF_ProductionSession = new InvFProductionSession { IF_PSNo = "PS_U1", ShiftCode = "CA1", LotCode = "LOT_U1", ProductCode = "SP001", QtyInput = 5 },
                Lst_InvF_ProductionSessionDtl = new() { new() { IDNo = "EQR_BLK_1" } }
            }, null));
            Assert.True(psAdd.GetProperty("Success").GetBoolean());

            // 4. ModeSupporter CheckInfo
            var supFail = ParseResult(await ctrl.WA_ModeSupporter_CheckInfo(new MgRQ_ModeSupporter { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", SupporterPassword = "WRONG" }, null));
            Assert.False(supFail.GetProperty("Success").GetBoolean());
            var supOk = ParseResult(await ctrl.WA_ModeSupporter_CheckInfo(new MgRQ_ModeSupporter { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", SupporterPassword = "support@2026" }, null));
            Assert.True(supOk.GetProperty("Success").GetBoolean());

            // 5. InvF_FrmOut Get + UpdateStatus + UpdPrdDTime + NNT + Invoice + LinkPDF
            var foSeeded = await db.InvFFrmOuts.FirstAsync();
            var foUpd = ParseResult(await ctrl.WA_InvF_FrmOut_UpdateStatus(new MgRQ_InvF_FrmOut
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", IF_FONo = foSeeded.IF_FONo, FOutStatus = "DONE"
            }, null));
            Assert.True(foUpd.GetProperty("Success").GetBoolean());
            Assert.Equal("DONE", (await db.InvFFrmOuts.FirstAsync(x => x.IF_FONo == foSeeded.IF_FONo)).FOutStatus);

            var prdTimeRes = ParseResult(await ctrl.WA_Inv_InventoryVerifiedID_UpdPrdDTime(new MgRQ_Inv_InventoryVerifiedID
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", IDNo = "EQR_BLK_1", strProductionDTimeUTC = "2026-12-01 08:00:00"
            }));
            Assert.True(prdTimeRes.GetProperty("Success").GetBoolean());

            var nntRes = ParseResult(await ctrl.WA_Mst_NNT_Get(new MgRQ_Mst_NNT { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }, null));
            Assert.True(nntRes.GetProperty("Success").GetBoolean());
            Assert.True(nntRes.GetProperty("Data").GetProperty("Lst_Mst_NNT").GetArrayLength() >= 1);

            var invSeeded = await db.InvoiceInvoices.FirstAsync();
            var pdfRes = ParseResult(await ctrl.WA_GetLinkPDFMobile(invSeeded.InvoiceCode));
            Assert.True(pdfRes.GetProperty("Success").GetBoolean());
            Assert.False(string.IsNullOrEmpty(pdfRes.GetProperty("Data").GetProperty("LinkPDF").GetString()));
        }
    }

    // ────────────────────────────────────────────────────────────────────────
    // 4. Wave 2: QRBrandController
    // ────────────────────────────────────────────────────────────────────────

    [Fact]
    public async Task QRBrand_Rating_StorePoint_Etem_BoxOps_NotifyVersion()
    {
        var (db, cfg, conn) = CreateEnv();
        using (conn)
        {
            db.InvInventoryVerifiedIDs.Add(new InvInventoryVerifiedID { IDNo = "QR_U1", ProductCode = "SP001", InvCode = "KHO_TONG", FlagUI = "1", Status = "IN", SecretNo = "PIN111" });
            await db.SaveChangesAsync();

            var ctrl = AttachAuth(new QRBrandController(db, cfg));

            // 1. GetStatusQR + ProductCenter URL + NotifyUpdVersion
            var qrRes = ParseResult(await ctrl.WA_Inv_InvVerifiedID_GetStatusQR(new MgRQ_Inv_InvVerifiedID_GetStatusQR { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", IDNo = "QR_U1" }));
            Assert.True(qrRes.GetProperty("Success").GetBoolean());

            var urlRes = ParseResult(await ctrl.WA_MstSv_ProductCenter_ApiUrl_Get(new MgWARQBase { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
            Assert.True(urlRes.GetProperty("Success").GetBoolean());

            var verRes = ParseResult(await ctrl.WA_Mst_NotifyUpdVersion_Get(new MgRQ_Mst_NotifyUpdVersion { GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD" }));
            Assert.True(verRes.GetProperty("Success").GetBoolean());

            // 2. StorePoint Summary + ExchangePoint
            var spSeeded = await db.RptSvNDStorePoints.FirstAsync();
            var ptRes = ParseResult(await ctrl.WA_RptSvND_StorePoint_SummaryGet(new MgRQ_RptSvND_StorePoint { UserId = spSeeded.UserID }));
            Assert.True(ptRes.GetProperty("Success").GetBoolean());
            var exRes = ParseResult(await ctrl.WA_RptSvND_ExchangePoint_Get(new MgRQ_RptSvND_ExchangePoint { UserId = spSeeded.UserID }));
            Assert.True(exRes.GetProperty("Success").GetBoolean());

            // 3. RatingTimes Add & Update recalculates ProductRating
            var rtAdd = ParseResult(await ctrl.WA_RptSvND_RatingTimes_Add(new MgRQ_RptSvND_RatingTimes
            {
                ProductCode = "SP_RATE_NEW", UserId = "U_R1", RatingTotalValue = 4.0, Comment = "Tot"
            }));
            Assert.True(rtAdd.GetProperty("Success").GetBoolean());
            var ratingNo = rtAdd.GetProperty("Data").GetProperty("Lst_RptSvND_RatingTimes")[0].GetProperty("RatingNo").GetString()!;

            var rtUpd = ParseResult(await ctrl.WA_RptSvND_RatingTimes_Update(new MgRQ_RptSvND_RatingTimes
            {
                RatingNo = ratingNo, RatingTotalValue = 5.0, Comment = "Rat tot"
            }, null));
            Assert.True(rtUpd.GetProperty("Success").GetBoolean());

            var prAgg = await db.RptSvNDProductRatings.FirstAsync(x => x.ProductCode == "SP_RATE_NEW");
            Assert.Equal(1, prAgg.RatingQty);
            Assert.Equal(5.0, prAgg.RatingTotalValue);

            // 4. eTEM Search increments QueryCount
            var et1 = ParseResult(await ctrl.WA_ELTS_eTEM_Search(new MgRQ_ELTS_eTEM_Search { URI = "QR_U1", FlagIncreaseQueryCount = "1", PhoneNumber = "0912345678" }));
            Assert.True(et1.GetProperty("Success").GetBoolean());
            var et2 = ParseResult(await ctrl.WA_ELTS_eTEM_Search(new MgRQ_ELTS_eTEM_Search { URI = "QR_U1", FlagIncreaseQueryCount = "1", PhoneNumber = "0912345678" }));
            Assert.True(et2.GetProperty("Success").GetBoolean());
            var logCount = await db.EltsEtemQueryLogs.CountAsync(x => x.IDNo == "QR_U1");
            Assert.Equal(2, logCount);

            // 5. BoxAdd -> BoxGet -> OutByBox -> Merge / Del
            var boxAdd = ParseResult(await ctrl.WA_Inv_InventoryVerifiedID_BoxAdd(new MgRQ_Inv_InventoryVerifiedID
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", IDNo = "QR_U1", BoxNo = "BOX_QR_1"
            }));
            Assert.True(boxAdd.GetProperty("Success").GetBoolean());

            var boxGet = ParseResult(await ctrl.WA_Inv_InventoryVerifiedID_BoxGet(new MgRQ_Inv_InventoryVerifiedID
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", BoxNo = "BOX_QR_1"
            }));
            Assert.True(boxGet.GetProperty("Success").GetBoolean());
            Assert.Single(boxGet.GetProperty("Data").GetProperty("Lst_Inv_InventoryVerifiedID").EnumerateArray());

            var outBox = ParseResult(await ctrl.WA_Inv_InventoryVerifiedID_OutByBox(new MgRQ_Inv_InventoryVerifiedID_OutInv
            {
                GwUserCode = "GW_USER", GwPassword = "GW_PASSWORD", BoxNo = "BOX_QR_1", CustomerCode = "KH_VIP"
            }));
            Assert.True(outBox.GetProperty("Success").GetBoolean());
            var qrOut = await db.InvInventoryVerifiedIDs.FirstAsync(x => x.IDNo == "QR_U1");
            Assert.Equal("OUT", qrOut.Status);
            Assert.Equal("1", qrOut.FlagSales);
        }
    }
}
