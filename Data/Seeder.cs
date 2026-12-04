using System.Data;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniGate.Models;

namespace MiniGate.Data;

public static class Seeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        await MigrateSqliteAutoAsync(db);
        await MigratePostgresAsync(db);

        if (!await db.Orgs.AnyAsync(o => o.Id == TenantContext.DefaultOrgId))
        {
            db.Orgs.Add(new Org { Id = TenantContext.DefaultOrgId, Name = "Demo Gate", ApiKey = TenantContext.DefaultApiKey });
            await db.SaveChangesAsync();
        }

        // Tuyến trỏ tới CHÍNH các dịch vụ fleet. UPSERT theo Prefix (idempotent).
        var desired = new (string Name, string Prefix, string Url, bool Auth)[]
        {
            ("Identity (SSO/OIDC)", "sso", "https://minisso.onrender.com", false),
            ("Product Center (PIM)", "pim", "https://minipim.onrender.com", false),
            ("Warehouse (WMS)", "wms", "https://miniwms.onrender.com", false),
            ("E-Invoice", "invoice", "https://qinvoicelite.onrender.com", false),
            ("Anti-counterfeit Stamp", "stamp", "https://ministamp.onrender.com", false),
            ("Traceability (nguồn gốc)", "trace", "https://minitrace.onrender.com", false),
            ("Car Service (RO)", "service", "https://miniservice-hytf.onrender.com", false),
            ("Showroom (bán xe)", "showroom", "https://minishowroom.onrender.com", false),
            ("Insurance (bảo hiểm)", "insurance", "https://miniinsurance.onrender.com", false),
            ("Contract (bảo mật)", "contract", "https://minicontract-512u.onrender.com", true),
            ("HR (nhân sự)", "hr", "https://minihr-kz1i.onrender.com", false),
            ("Reconcile (đối soát công nợ)", "reconcile", "https://minireconcile.onrender.com", false),
            ("Promo (khuyến mãi/quay thưởng)", "promo", "https://minipromo-zoq3.onrender.com", false),
            ("Origin (truy xuất GS1 theo lô)", "origin", "https://miniorigin-huug.onrender.com", false),
            ("T-VAN (truyền HĐĐT tới TCT)", "tvan", "https://minitvan-tk.onrender.com", false),
            ("Sign (cổng ký số RSA)", "sign", "https://minisign-9tjk.onrender.com", false),
            ("Geo (danh mục hành chính 2025)", "geo", "https://minigeo-fz3y.onrender.com", false),
            ("Notify (thông báo đa kênh)", "notify", "https://mininotify-yw4g.onrender.com", false),
            ("Loyalty (hội viên/điểm)", "loyalty", "https://miniloyalty-pj9w.onrender.com", false),
            ("CSKH (chăm sóc khách hàng)", "cskh", "https://minicskh-4pir.onrender.com", false),
            ("Payment (VNPay/MoMo)", "pay", "https://minipay-mje6.onrender.com", false),
            ("Vehicle (sổ đăng ký xe VIN)", "vehicle", "https://minivehicle.onrender.com", false),
            ("Parts (phụ tùng + đặt hàng ĐL)", "parts", "https://miniparts.onrender.com", false),
            ("Booking (đặt lịch dịch vụ)", "booking", "https://minibooking.onrender.com", false),
            ("Form (phôi/ấn chỉ)", "form", "https://miniform.onrender.com", false),
            ("RBAC (phân quyền Sys_Access)", "rbac", "https://minirbac.onrender.com", false),
            ("Pricing (bảng giá)", "pricing", "https://minipricing.onrender.com", false),
            ("Sales (hợp đồng bán xe)", "sales", "https://minisales.onrender.com", false),
            ("HTC (2010.HTC port màn 1:1)", "htc", "https://minihtc.onrender.com", false),
        };
        var existing = await db.Routes.ToDictionaryAsync(r => r.Prefix);
        var changed = false;
        foreach (var d in desired)
        {
            if (existing.TryGetValue(d.Prefix, out var r))
            {
                if (r.UpstreamBaseUrl != d.Url) { r.UpstreamBaseUrl = d.Url; changed = true; }
            }
            else
            {
                db.Routes.Add(new GwRoute { Name = d.Name, Prefix = d.Prefix, UpstreamBaseUrl = d.Url, RequireAuth = d.Auth, IsActive = true });
                changed = true;
            }
        }
        if (changed) await db.SaveChangesAsync();

        if (!await db.Clients.AnyAsync())
        {
            db.Clients.Add(new ApiClient { Name = "Mobile App Demo", ApiKey = "gk_demo_mobile", RateLimitPerMin = 60 });
            await db.SaveChangesAsync();
        }

        await SeedMobileGateDataAsync(db);
    }

    /// <summary>
    /// Bẫy #28: EnsureCreated() là NO-OP khi DB SQLite cũ đã tồn tại.
    /// Tự động tạo bảng/index thiếu từ EF model và ALTER TABLE ADD COLUMN cho cột mới (idempotent).
    /// </summary>
    public static async Task MigrateSqliteAutoAsync(AppDbContext db)
    {
        if (!db.Database.IsSqlite()) return;
        var conn = db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open) await conn.OpenAsync();

        // 1. Tạo các bảng & index còn thiếu từ script EF Core
        var existingTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table'";
            await using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync()) existingTables.Add(rdr.GetString(0));
        }

        var script = db.Database.GenerateCreateScript();
        var statements = script.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var raw in statements)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            var stmt = raw;
            if (stmt.StartsWith("CREATE TABLE ", StringComparison.OrdinalIgnoreCase))
            {
                stmt = Regex.Replace(stmt, @"^CREATE TABLE\s+", "CREATE TABLE IF NOT EXISTS ", RegexOptions.IgnoreCase);
            }
            else if (stmt.StartsWith("CREATE UNIQUE INDEX ", StringComparison.OrdinalIgnoreCase))
            {
                stmt = Regex.Replace(stmt, @"^CREATE UNIQUE INDEX\s+", "CREATE UNIQUE INDEX IF NOT EXISTS ", RegexOptions.IgnoreCase);
            }
            else if (stmt.StartsWith("CREATE INDEX ", StringComparison.OrdinalIgnoreCase))
            {
                stmt = Regex.Replace(stmt, @"^CREATE INDEX\s+", "CREATE INDEX IF NOT EXISTS ", RegexOptions.IgnoreCase);
            }
            try { await db.Database.ExecuteSqlRawAsync(stmt); } catch { }
        }

        // 2. Bổ sung cột còn thiếu trên các bảng đã tồn tại từ trước
        foreach (var entityType in db.Model.GetEntityTypes())
        {
            var tableName = entityType.GetTableName();
            if (string.IsNullOrWhiteSpace(tableName) || !existingTables.Contains(tableName)) continue;

            var existingCols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = $"PRAGMA table_info(\"{tableName}\")";
                await using var rdr = await cmd.ExecuteReaderAsync();
                while (await rdr.ReadAsync()) existingCols.Add(rdr.GetString(1));
            }

            foreach (var prop in entityType.GetProperties())
            {
                var colName = prop.GetColumnName();
                if (string.IsNullOrWhiteSpace(colName) || existingCols.Contains(colName)) continue;
                var clr = Nullable.GetUnderlyingType(prop.ClrType) ?? prop.ClrType;
                string colDef = clr == typeof(int) || clr == typeof(long) || clr == typeof(bool)
                    ? "INTEGER NOT NULL DEFAULT 0"
                    : clr == typeof(double) || clr == typeof(decimal) || clr == typeof(float)
                        ? "REAL NOT NULL DEFAULT 0"
                        : "TEXT NOT NULL DEFAULT ''";
#pragma warning disable EF1002
                try { await db.Database.ExecuteSqlRawAsync($"ALTER TABLE \"{tableName}\" ADD COLUMN \"{colName}\" {colDef}"); } catch { }
#pragma warning restore EF1002
            }
        }
    }

    public static async Task MigratePostgresAsync(AppDbContext db)
    {
        if (!db.Database.IsNpgsql()) return;
        var def = TenantContext.DefaultOrgId;
        var tables = new[] { "Routes", "Clients", "Logs" };
        var sql = new List<string>
        {
            "CREATE TABLE IF NOT EXISTS minigate.\"Orgs\" (\"Id\" uuid PRIMARY KEY, \"Name\" text NOT NULL DEFAULT '', \"ApiKey\" text NOT NULL DEFAULT '', \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Orgs_ApiKey\" ON minigate.\"Orgs\" (\"ApiKey\")",
        };
        foreach (var t in tables) sql.Add($"ALTER TABLE minigate.\"{t}\" ADD COLUMN IF NOT EXISTS \"OrgId\" uuid NOT NULL DEFAULT '{def}'");
        foreach (var s in sql) try { await db.Database.ExecuteSqlRawAsync(s); } catch { }

        // Tạo bảng mới nếu thiếu từ GenerateCreateScript cho Postgres (tôn trọng block DO $EF$ / $$)
        var script = db.Database.GenerateCreateScript();
        foreach (var raw in SplitPgStatements(script))
        {
            var stmt = raw;
            if (stmt.StartsWith("CREATE TABLE ", StringComparison.OrdinalIgnoreCase))
                stmt = Regex.Replace(stmt, @"^CREATE TABLE\s+", "CREATE TABLE IF NOT EXISTS ", RegexOptions.IgnoreCase);
            else if (stmt.StartsWith("CREATE UNIQUE INDEX ", StringComparison.OrdinalIgnoreCase))
                stmt = Regex.Replace(stmt, @"^CREATE UNIQUE INDEX\s+", "CREATE UNIQUE INDEX IF NOT EXISTS ", RegexOptions.IgnoreCase);
            else if (stmt.StartsWith("CREATE INDEX ", StringComparison.OrdinalIgnoreCase))
                stmt = Regex.Replace(stmt, @"^CREATE INDEX\s+", "CREATE INDEX IF NOT EXISTS ", RegexOptions.IgnoreCase);
            try { await db.Database.ExecuteSqlRawAsync(stmt); } catch { }
        }

        // Bổ sung cột còn thiếu trên các bảng Postgres đã tồn tại từ trước (idempotent)
        foreach (var entityType in db.Model.GetEntityTypes())
        {
            var tableName = entityType.GetTableName();
            if (string.IsNullOrWhiteSpace(tableName)) continue;
            var schema = entityType.GetSchema() ?? "minigate";
            foreach (var prop in entityType.GetProperties())
            {
                var colName = prop.GetColumnName();
                if (string.IsNullOrWhiteSpace(colName)) continue;
                var clr = Nullable.GetUnderlyingType(prop.ClrType) ?? prop.ClrType;
                string pgColDef;
                if (clr == typeof(Guid)) pgColDef = $"uuid NOT NULL DEFAULT '{def}'";
                else if (clr == typeof(int) || clr == typeof(long)) pgColDef = "bigint NOT NULL DEFAULT 0";
                else if (clr == typeof(bool)) pgColDef = "boolean NOT NULL DEFAULT false";
                else if (clr == typeof(double) || clr == typeof(decimal) || clr == typeof(float)) pgColDef = "double precision NOT NULL DEFAULT 0";
                else if (clr == typeof(DateTime)) pgColDef = "timestamp NOT NULL DEFAULT now()";
                else pgColDef = "text NOT NULL DEFAULT ''";
#pragma warning disable EF1002
                try { await db.Database.ExecuteSqlRawAsync($"ALTER TABLE \"{schema}\".\"{tableName}\" ADD COLUMN IF NOT EXISTS \"{colName}\" {pgColDef}"); } catch { }
#pragma warning restore EF1002
            }
        }
    }

    /// <summary>Tách lệnh SQL Postgres không cắt nhầm dấu ';' bên trong block DO $tag$ ... $tag$.</summary>
    private static List<string> SplitPgStatements(string script)
    {
        var result = new List<string>();
        var current = new System.Text.StringBuilder();
        string? dollarTag = null;
        for (int i = 0; i < script.Length; i++)
        {
            if (script[i] == '$')
            {
                var m = Regex.Match(script[i..], @"^\$[A-Za-z0-9_]*\$");
                if (m.Success)
                {
                    if (dollarTag == null) dollarTag = m.Value;
                    else if (dollarTag == m.Value) dollarTag = null;
                    current.Append(m.Value);
                    i += m.Value.Length - 1;
                    continue;
                }
            }
            if (script[i] == ';' && dollarTag == null)
            {
                var s = current.ToString().Trim();
                if (s.Length > 0) result.Add(s);
                current.Clear();
            }
            else
            {
                current.Append(script[i]);
            }
        }
        var tail = current.ToString().Trim();
        if (tail.Length > 0) result.Add(tail);
        return result;
    }

    private static async Task SeedMobileGateDataAsync(AppDbContext db)
    {
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        const string netId = "DEMO";
        const string orgStr = "1001";

        if (!await db.MstSvNetworks.AnyAsync())
        {
            db.MstSvNetworks.AddRange(
                new MstSvNetwork
                {
                    NetworkID = "DEMO", NetworkName = "Mạng Demo MobileGate", GroupNetworkID = "GRP01",
                    WSUrlAddr = "https://miniwms.onrender.com", WSUrlAddrNew = "https://miniwms.onrender.com",
                    DefaultVersion = "2.0.0", MinVersion = "1.5.0", FlagActive = "1", MST = "0101234567",
                    LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new MstSvNetwork
                {
                    NetworkID = "DEMO_OFF", NetworkName = "Mạng Tạm Ngừng", GroupNetworkID = "GRP01",
                    WSUrlAddr = "https://miniwms.onrender.com", DefaultVersion = "1.0.0", MinVersion = "1.0.0",
                    FlagActive = "0", MST = "0109999999", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                });
        }

        if (!await db.MstDevices.AnyAsync())
        {
            db.MstDevices.Add(new MstDevice
            {
                DeviceID = "DEV-PDA-001", DeviceCode = "PDA01", DeviceName = "Máy quét kho Zebra TC21",
                DeviceDescription = "Zebra TC21 Handheld Scanner",
                NetworkID = netId, OrgID = orgStr, OSVersion = "Android 13", AppVersion = "2.1.0",
                FlagActive = "1", Remark = "Thiết bị kiểm kho & quét tem", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        if (!await db.MstInventories.AnyAsync())
        {
            db.MstInventories.AddRange(
                new MstInventory
                {
                    InvCode = "KHO_TONG", InvCodeParent = "", InvBUCode = "KHO_TONG", InvBUPattern = "KHO_TONG/",
                    InvLevel = "1", InvLevelType = "ROOT", InvType = "MAIN", InvName = "Kho Tổng Hà Nội",
                    InvAddress = "KCN Thăng Long, Đông Anh, Hà Nội", InvContactName = "Nguyễn Văn Kho",
                    InvContactPhone = "0901234567", InvContactEmail = "kho.hn@idocnet.vn",
                    FlagActive = "1", FlagIn_Out = "1", Remark = "Kho nhập xuất chính", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new MstInventory
                {
                    InvCode = "KHO_HCM", InvCodeParent = "KHO_TONG", InvBUCode = "KHO_HCM", InvBUPattern = "KHO_TONG/KHO_HCM/",
                    InvLevel = "2", InvLevelType = "BRANCH", InvType = "SUB", InvName = "Kho Chi Nhánh TP.HCM",
                    InvAddress = "KCN Tân Bình, TP.HCM", InvContactName = "Trần Thị Miền Nam",
                    InvContactPhone = "0907654321", InvContactEmail = "kho.hcm@idocnet.vn",
                    FlagActive = "1", FlagIn_Out = "1", Remark = "Kho phân phối miền Nam", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                });
        }

        if (!await db.MstInvOutTypes.AnyAsync())
        {
            db.MstInvOutTypes.AddRange(
                new MstInvOutType { OrgID = orgStr, NetworkID = netId, InvOutType = "OUT_SALE", InvOutTypeName = "Xuất bán hàng", FlagActive = "1", FlagStatistic = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstInvOutType { OrgID = orgStr, NetworkID = netId, InvOutType = "OUT_MOVE", InvOutTypeName = "Xuất điều chuyển nội bộ", FlagActive = "1", FlagStatistic = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstInvOutType { OrgID = orgStr, NetworkID = netId, InvOutType = "OUT_WARR", InvOutTypeName = "Xuất bảo hành", FlagActive = "1", FlagStatistic = "0", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }

        if (!await db.MstProductGroups.AnyAsync())
        {
            db.MstProductGroups.AddRange(
                new MstProductGroup { OrgID = orgStr, NetworkID = netId, ProductGrpCode = "GRP_PT", ProductGrpBUCode = "GRP_PT", ProductGrpBUPattern = "GRP_PT/", ProductGrpName = "Phụ tùng chính hãng", ProductGrpLevel = "1", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstProductGroup { OrgID = orgStr, NetworkID = netId, ProductGrpCode = "GRP_DN", ProductGrpBUCode = "GRP_DN", ProductGrpBUPattern = "GRP_DN/", ProductGrpName = "Dầu nhớt & Hóa chất", ProductGrpLevel = "1", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }

        if (!await db.MstProducts.AnyAsync())
        {
            db.MstProducts.AddRange(
                new MstProduct
                {
                    OrgID = orgStr, NetworkID = netId, ProductCode = "PRD001", ProductCodeUser = "LOC-DAU-01",
                    ProductCodeBase = "PRD001", ProductCodeRoot = "PRD001", ProductLevelSys = "ROOTPRD",
                    ProductType = "PRODUCT", ProductGrpCode = "GRP_PT", ProductName = "Lọc dầu động cơ Hyundai chính hãng",
                    ProductNameEN = "Hyundai Genuine Oil Filter", ProductBarCode = "8936000000011",
                    FlagLot = "1", FlagSerial = "0", UnitCode = "CAI", ValConvert = 1, FlagBuy = "1", FlagSell = "1",
                    UPBuy = 120000, UPSell = 185000, QtyMinSt = 10, QtyMaxSt = 500, FlagActive = "1",
                    CreateDTimeUTC = nowUtc, CreateBy = "SYSTEM", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new MstProduct
                {
                    OrgID = orgStr, NetworkID = netId, ProductCode = "PRD002", ProductCodeUser = "AC-QUY-12V",
                    ProductCodeBase = "PRD002", ProductCodeRoot = "PRD002", ProductLevelSys = "ROOTPRD",
                    ProductType = "PRODUCT", ProductGrpCode = "GRP_PT", ProductName = "Ắc quy khô 12V-60Ah",
                    ProductNameEN = "Dry Battery 12V 60Ah", ProductBarCode = "8936000000028",
                    FlagLot = "0", FlagSerial = "1", UnitCode = "BINH", ValConvert = 1, FlagBuy = "1", FlagSell = "1",
                    UPBuy = 1250000, UPSell = 1650000, QtyMinSt = 5, QtyMaxSt = 100, FlagActive = "1",
                    CreateDTimeUTC = nowUtc, CreateBy = "SYSTEM", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                });
        }

        if (!await db.MstCustomers.AnyAsync())
        {
            db.MstCustomers.AddRange(
                new MstCustomer
                {
                    OrgID = orgStr, NetworkID = netId, CustomerCodeSys = "CUS001", CustomerCode = "DL-HANOI-01",
                    CustomerName = "Đại lý Ô tô Thành Công Hà Nội", CustomerPhoneNo = "02438889999",
                    CustomerAddress = "Số 18 Phạm Hùng, Cầu Giấy, Hà Nội", TaxCode = "0101122334", MST = "0101122334",
                    FlagDealer = "1", FlagSupplier = "0", FlagEndUser = "1", FlagActive = "1",
                    CreateDTimeUTC = nowUtc, CreateBy = "SYSTEM", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new MstCustomer
                {
                    OrgID = orgStr, NetworkID = netId, CustomerCodeSys = "SUP001", CustomerCode = "NCC-MOBIS",
                    CustomerName = "Nhà cung cấp Hyundai Mobis VN", CustomerPhoneNo = "02437776666",
                    CustomerAddress = "KCN Quế Võ, Bắc Ninh", TaxCode = "2300998877", MST = "2300998877",
                    FlagDealer = "0", FlagSupplier = "1", FlagEndUser = "0", FlagActive = "1",
                    CreateDTimeUTC = nowUtc, CreateBy = "SYSTEM", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                });
        }

        if (!await db.InvInventoryBalances.AnyAsync())
        {
            db.InvInventoryBalances.AddRange(
                new InvInventoryBalance { OrgID = orgStr, NetworkID = netId, InvCode = "KHO_TONG", ProductCode = "PRD001", QtyTotalOK = 150, QtyAvailOK = 150, LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new InvInventoryBalance { OrgID = orgStr, NetworkID = netId, InvCode = "KHO_TONG", ProductCode = "PRD002", QtyTotalOK = 40, QtyAvailOK = 40, LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new InvInventoryBalance { OrgID = orgStr, NetworkID = netId, InvCode = "KHO_HCM", ProductCode = "PRD001", QtyTotalOK = 60, QtyAvailOK = 60, LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }

        if (!await db.InvInventoryBalanceLots.AnyAsync())
        {
            db.InvInventoryBalanceLots.Add(new InvInventoryBalanceLot
            {
                OrgID = orgStr, NetworkID = netId, InvCode = "KHO_TONG", ProductCode = "PRD001",
                ProductLotNo = "LOT-2026-01", QtyTotalOK = 150, QtyAvailOK = 150,
                ProductionDate = "2026-01-15", ExpiredDate = "2028-01-15", ValDateExpired = "2028-01-15",
                LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        if (!await db.InvInventoryBalanceSerials.AnyAsync())
        {
            db.InvInventoryBalanceSerials.AddRange(
                new InvInventoryBalanceSerial { OrgID = orgStr, NetworkID = netId, InvCode = "KHO_TONG", ProductCode = "PRD002", SerialNo = "SN-AQ-2026-0001", ProductLotNo = "LOT-AQ-01", BlockStatus = "0", FlagNG = "0", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new InvInventoryBalanceSerial { OrgID = orgStr, NetworkID = netId, InvCode = "KHO_TONG", ProductCode = "PRD002", SerialNo = "SN-AQ-2026-0002", ProductLotNo = "LOT-AQ-01", BlockStatus = "0", FlagNG = "0", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }

        if (!await db.InvFInventoryIns.AnyAsync())
        {
            db.InvFInventoryIns.Add(new InvFInventoryIn
            {
                IF_InvInNo = "IFIN20260001", NetworkID = netId, OrgID = orgStr, InvInType = "IN_BUY",
                InvCodeIn = "KHO_TONG", CustomerCode = "SUP001", mct_CustomerCode = "NCC-MOBIS",
                mct_CustomerName = "Nhà cung cấp Hyundai Mobis VN", mii_InvCode = "KHO_TONG", mii_InvName = "Kho Tổng Hà Nội",
                TotalValIn = 12000000, TotalValInDesc = 0, TotalValInAfterDesc = 12000000,
                IF_InvInStatus = "APPROVE", Remark = "Nhập lô phụ tùng định kỳ tháng 1",
                CreateDTimeUTC = nowUtc, CreateBy = "kien", ApprDTimeUTC = nowUtc, ApprBy = "kien",
                LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.InvFInventoryInDtls.Add(new InvFInventoryInDtl
            {
                IF_InvInNo = "IFIN20260001", InvCodeInActual = "KHO_TONG", ProductCode = "PRD001", NetworkID = netId,
                Qty = 100, UPIn = 120000, ValInvIn = 12000000, ValInAfterDesc = 12000000, UnitCode = "CAI",
                IF_InvInStatusDtl = "APPROVE", mp_ProductCodeUser = "LOC-DAU-01", mp_ProductName = "Lọc dầu động cơ Hyundai chính hãng",
                mp_FlagLot = "1", mii_InvCode = "KHO_TONG", mii_InvName = "Kho Tổng Hà Nội", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }

        if (!await db.InvFInventoryOuts.AnyAsync())
        {
            db.InvFInventoryOuts.Add(new InvFInventoryOut
            {
                IF_InvOutNo = "IFOUT20260001", NetworkID = netId, OrgID = orgStr, InvOutType = "OUT_SALE",
                InvCodeOut = "KHO_TONG", CustomerCode = "CUS001", mct_CustomerCode = "DL-HANOI-01",
                mct_CustomerName = "Đại lý Ô tô Thành Công Hà Nội", mii_InvCode = "KHO_TONG", mii_InvName = "Kho Tổng Hà Nội",
                TotalValOut = 3700000, TotalValOutAfterDesc = 3700000, IF_InvOutStatus = "PENDING",
                ProfileStatus = "NEW", Remark = "Xuất phụ tùng cho Đại lý Hà Nội",
                CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.InvFInventoryOutDtls.Add(new InvFInventoryOutDtl
            {
                IF_InvOutNo = "IFOUT20260001", InvCodeOutActual = "KHO_TONG", ProductCode = "PRD001", ProductCodeRoot = "PRD001",
                NetworkID = netId, Qty = 20, UPOut = 185000, ValOut = 3700000, ValOutAfterDesc = 3700000, UnitCode = "CAI",
                IF_InvOutStatusDtl = "PENDING", mp_ProductCodeUser = "LOC-DAU-01", mp_ProductName = "Lọc dầu động cơ Hyundai chính hãng",
                QtyInv = 150, mii_InvCode = "KHO_TONG", mii_InvName = "Kho Tổng Hà Nội", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }

        if (!await db.InvFInvAudits.AnyAsync())
        {
            db.InvFInvAudits.Add(new InvFInvAudit
            {
                IF_InvAudNo = "IFAUD20260001", NetworkID = netId, OrgID = orgStr, InvCodeAudit = "KHO_TONG",
                IF_InvAuditStatus = "PENDING", Remark = "Kiểm kê định kỳ quý I",
                CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.InvFInvAuditDtls.Add(new InvFInvAuditDtl
            {
                IF_InvAudNo = "IFAUD20260001", InvCodeInit = "KHO_TONG", InvCodeActual = "KHO_TONG",
                ProductCode = "PRD001", QtyInit = 150, QtyActual = 148, UnitCode = "CAI",
                InventoryAction = "OUT", FlagExist = "1", FlagAudit = "1", IF_InvAuditStatusDtl = "PENDING",
                mp_ProductCode = "PRD001", mp_ProductCodeUser = "LOC-DAU-01", mp_ProductName = "Lọc dầu động cơ Hyundai chính hãng",
                LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }

        if (!await db.InvFMoveOrds.AnyAsync())
        {
            db.InvFMoveOrds.Add(new InvFMoveOrd
            {
                IF_MONo = "IFMO20260001", NetworkID = netId, OrgID = orgStr, MoveOrdType = "MOVE",
                InvCodeOut = "KHO_TONG", InvCodeIn = "KHO_HCM", IF_MOStatus = "PENDING",
                Remark = "Điều chuyển 10 lọc dầu vào Kho HCM", CreateDTimeUTC = nowUtc, CreateBy = "kien",
                LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.InvFMoveOrdDtls.Add(new InvFMoveOrdDtl
            {
                IF_MONo = "IFMO20260001", InvCodeOut = "KHO_TONG", InvCodeIn = "KHO_HCM",
                ProductCode = "PRD001", NetworkID = netId, OrgID = orgStr, Qty = 10, UnitCode = "CAI",
                IF_MOStatusDtl = "PENDING", mp_ProductCode = "PRD001", mp_ProductCodeUser = "LOC-DAU-01",
                mp_ProductName = "Lọc dầu động cơ Hyundai chính hãng", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }

        if (!await db.SerRODocs.AnyAsync())
        {
            db.SerRODocs.Add(new SerRODoc
            {
                RONoSys = "RO-SYS-2026-001", RONo = "RO-2026-0001", NetworkID = netId, OrgID = orgStr,
                PlateNo = "30K-123.45", CustomerCodeSys = "CUS001", CustomerCode = "DL-HANOI-01",
                CustomerName = "Đại lý Ô tô Thành Công Hà Nội", ROStatus = "REPAIR", FlagRORepair = "1",
                CheckInDTimeUTC = nowUtc, Remark = "Bảo dưỡng định kỳ 20.000km", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        if (!await db.DmsOrderDocs.AnyAsync())
        {
            db.DmsOrderDocs.AddRange(
                new DmsOrderDoc { OrderCategory = "DL", OrderNoSys = "ORD-DL-001", OrderNo = "DL2026001", OrderType = "ORDERDL", NetworkID = netId, OrgID = orgStr, CustomerCodeSys = "CUS001", CustomerCode = "DL-HANOI-01", CustomerName = "Đại lý Ô tô Thành Công Hà Nội", ProductCode = "PRD001", ProductCodeUser = "LOC-DAU-01", ProductName = "Lọc dầu động cơ Hyundai chính hãng", QtyAppr = 50, QtyInvOutAvail = 30, OrderStatus = "APPROVE", CreateDTimeUTC = nowUtc, ApprDTimeUTC = nowUtc, LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new DmsOrderDoc { OrderCategory = "SR", OrderNoSys = "ORD-SR-001", OrderNo = "SR2026001", OrderType = "ORDERSR", NetworkID = netId, OrgID = orgStr, CustomerCodeSys = "CUS001", CustomerCode = "DL-HANOI-01", CustomerName = "Đại lý Ô tô Thành Công Hà Nội", ProductCode = "PRD002", ProductCodeUser = "AC-QUY-12V", ProductName = "Ắc quy khô 12V-60Ah", QtyAppr = 10, QtyInvOutAvail = 10, OrderStatus = "APPROVE", CreateDTimeUTC = nowUtc, ApprDTimeUTC = nowUtc, LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new DmsOrderDoc { OrderCategory = "SO", OrderNoSys = "ORD-SO-001", OrderNo = "SO2026001", OrderType = "ORDERSO", NetworkID = netId, OrgID = orgStr, CustomerCodeSys = "CUS001", CustomerCode = "DL-HANOI-01", CustomerName = "Đại lý Ô tô Thành Công Hà Nội", ProductCode = "PRD001", ProductCodeUser = "LOC-DAU-01", ProductName = "Lọc dầu động cơ Hyundai chính hãng", QtyAppr = 25, QtyInvOutAvail = 25, OrderStatus = "APPROVE", CreateDTimeUTC = nowUtc, ApprDTimeUTC = nowUtc, LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }

        // ─── InBrand Seed Data ───
        if (!await db.InvGenTimesList.AnyAsync())
        {
            db.InvGenTimesList.Add(new InvGenTimes
            {
                GenTimesNo = "GT20260001", NetworkID = netId, OrgID = orgStr, PrintTempCode = "TMP_QR_01",
                ConfigDomain = "https://inbrand.vn/check", QRType = "QR", FlagMap = "1", Qty = 1000,
                ProductCode = "PRD001", ProductionLotNo = "LOT-2026-01", ProductionDate = "2026-01-15",
                ShiftInCode = "CA1", UserKCS = "kcs01", Remark = "Lô sinh tem QR đợt 1",
                CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }

        if (!await db.InvInventoryVerifiedIDs.AnyAsync())
        {
            db.InvInventoryVerifiedIDs.AddRange(
                new InvInventoryVerifiedID
                {
                    IDNo = "TEM2026000001", NetworkID = netId, OrgID = orgStr, InvCode = "KHO_TONG",
                    ProductCode = "PRD001", mp_ProductCodeUser = "LOC-DAU-01", mp_ProductName = "Lọc dầu động cơ Hyundai chính hãng",
                    ProductionLotNo = "LOT-2026-01", ProductionDate = "2026-01-15", ShiftInCode = "CA1", UserKCS = "kcs01",
                    BoxNo = "BOX2026001", CanNo = "CAN2026001", SecretNo = "PIN888999",
                    FlagMap = "1", FlagBox = "1", FlagCan = "1", FlagUI = "1", FlagSales = "0", FlagNG = "0",
                    IDType = "ID", StampCode = "ST-0001", StampType = "QR_PIN",
                    InvInDTime = nowUtc, InvBy = "kien", CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
                },
                new InvInventoryVerifiedID
                {
                    IDNo = "TEM2026000002", NetworkID = netId, OrgID = orgStr, InvCode = "KHO_TONG",
                    ProductCode = "PRD001", mp_ProductCodeUser = "LOC-DAU-01", mp_ProductName = "Lọc dầu động cơ Hyundai chính hãng",
                    ProductionLotNo = "LOT-2026-01", ProductionDate = "2026-01-15", ShiftInCode = "CA1", UserKCS = "kcs01",
                    BoxNo = "BOX2026001", CanNo = "", SecretNo = "PIN123456",
                    FlagMap = "1", FlagBox = "1", FlagCan = "0", FlagUI = "1", FlagSales = "0", FlagNG = "0",
                    IDType = "ID", StampCode = "ST-0002", StampType = "QR_PIN",
                    InvInDTime = nowUtc, InvBy = "kien", CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
                },
                new InvInventoryVerifiedID
                {
                    IDNo = "TEM2026000003", NetworkID = netId, OrgID = orgStr, InvCode = "KHO_TONG",
                    ProductCode = "PRD002", mp_ProductCodeUser = "AC-QUY-12V", mp_ProductName = "Ắc quy khô 12V-60Ah",
                    ProductionLotNo = "LOT-AQ-01", ProductionDate = "2026-01-20", ShiftInCode = "CA2", UserKCS = "kcs02",
                    BoxNo = "", CanNo = "", SecretNo = "PIN654321",
                    FlagMap = "0", FlagBox = "0", FlagCan = "0", FlagUI = "1", FlagSales = "0", FlagNG = "0",
                    IDType = "ID", StampCode = "ST-0003", StampType = "QR_PIN",
                    InvInDTime = nowUtc, InvBy = "kien", CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
                });
        }

        if (!await db.MapIDInBoxes.AnyAsync())
        {
            db.MapIDInBoxes.AddRange(
                new MapIDInBox
                {
                    BoxNo = "BOX2026001", IDNo = "TEM2026000001", NetworkID = netId, OrgID = orgStr,
                    InvCode = "KHO_TONG", ProductCode = "PRD001", ProductCodeUser = "LOC-DAU-01",
                    ProductName = "Lọc dầu động cơ Hyundai chính hãng", FlagActive = "1",
                    CreateTmpDTime = nowUtc, CreateTmpBy = "kien", MobileScanDTime = nowUtc,
                    LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
                },
                new MapIDInBox
                {
                    BoxNo = "BOX2026001", IDNo = "TEM2026000002", NetworkID = netId, OrgID = orgStr,
                    InvCode = "KHO_TONG", ProductCode = "PRD001", ProductCodeUser = "LOC-DAU-01",
                    ProductName = "Lọc dầu động cơ Hyundai chính hãng", FlagActive = "1",
                    CreateTmpDTime = nowUtc, CreateTmpBy = "kien", MobileScanDTime = nowUtc,
                    LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
                });
        }

        if (!await db.MapBlocks.AnyAsync())
        {
            db.MapBlocks.Add(new MapBlock
            {
                BoxNo = "BOX2026001", NetworkID = netId, OrgID = orgStr, ProductCode = "PRD001",
                InvCode = "KHO_TONG", ShiftCode = "CA1", LotCode = "LOT-2026-01", BlockType = "THUNG_20",
                BlockLocalID = "BLK-001", Qty = 20, QtyVerified = 2, FlagActive = "1",
                mp_ProductCodeUser = "LOC-DAU-01", mp_ProductName = "Lọc dầu động cơ Hyundai chính hãng",
                CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }

        // ─── Wave 2 Seed Data: EQR & QRBrand ───
        if (!await db.InvFBrokenStamps.AnyAsync())
        {
            db.InvFBrokenStamps.Add(new InvFBrokenStamp
            {
                IF_BSNo = "BS20260001", NetworkID = netId, OrgID = orgStr, WorkShopCode = "KHO_TONG",
                Qty = 100, QtyVerify = 1, IF_BSStatus = "APPROVE",
                CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.InvFBrokenStampDtls.Add(new InvFBrokenStampDtl
            {
                IF_BSNo = "BS20260001", OrgID = orgStr, IDNo = "TEM-HONG-0001", NetworkID = netId,
                LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }

        if (!await db.MstNNTs.AnyAsync())
        {
            db.MstNNTs.Add(new MstNNT
            {
                MST = "0101234567", OrgID = orgStr, NetworkID = netId, NNTFullName = "Công ty Cổ phần Công nghệ idocNet",
                DLCode = "DL-IDOCNET-01", NNTAddress = "Tầng 6, Tòa nhà AC, Duy Tân, Cầu Giấy, Hà Nội",
                NNTPhone = "02439998888", PresentBy = "Nguyễn Văn A", ContactName = "Kiên Trần",
                ContactPhone = "0901234567", ContactEmail = "support@idocnet.com", Website = "https://idocnet.com",
                FlagActive = "1", RegisterStatus = "APPROVED", TCTStatus = "ACTIVE",
                CreateDTimeUTC = nowUtc, CreateBy = "SYSTEM", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        if (!await db.InvoiceInvoices.AnyAsync())
        {
            db.InvoiceInvoices.Add(new InvoiceInvoice
            {
                InvoiceCode = "INV20260001", MST = "0101234567", NetworkID = netId, OrgID = orgStr,
                RefNo = "IFOUT20260001", FormNo = "1/001", Sign = "C26TID", InvoiceNo = "0000123",
                InvoiceDateUTC = nowUtc, CustomerNNTCode = "CUS001", CustomerNNTName = "Đại lý Ô tô Thành Công Hà Nội",
                CustomerNNTAddress = "Số 18 Phạm Hùng, Cầu Giấy, Hà Nội", CustomerMST = "0101122334",
                TotalValInvoice = 3700000, TotalValVAT = 370000, TotalValPmt = 4070000,
                InvoicePDFFilePath = "/api/v1/eqr/invoice/INV20260001/pdf", InvoiceFilePathFull = "https://qinvoicelite.onrender.com/pdf/INV20260001.pdf",
                NNTFullName = "Công ty Cổ phần Công nghệ idocNet", InvoiceStatus = "ISSUED",
                CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.InvoiceInvoiceDtls.Add(new InvoiceInvoiceDtl
            {
                InvoiceCode = "INV20260001", Idx = 1, NetworkID = netId, SpecCode = "PRD001",
                SpecName = "Lọc dầu động cơ Hyundai chính hãng", ProductID = "PRD001",
                ProductName = "Lọc dầu động cơ Hyundai chính hãng", UnitCode = "CAI", UnitName = "Cái",
                UnitPrice = 185000, Qty = 20, ValInvoice = 3700000, ValTax = 370000,
                InventoryCode = "KHO_TONG", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }

        if (!await db.DvpPackBlockSamePrds.AnyAsync())
        {
            db.DvpPackBlockSamePrds.Add(new DvpPackBlockSamePrd
            {
                BlockNo = "BLK-SAME-001", NetworkID = netId, OrgID = orgStr, BlockType = "PALLET_20",
                ProductCode = "PRD001", Qty = 20, QtySerial = 2, InvCode = "KHO_TONG", InvLocalCode = "A1-01",
                LotNo = "LOT-2026-01", FlagActive = "1", mp_ProductCode = "PRD001",
                mp_ProductName = "Lọc dầu động cơ Hyundai chính hãng", mp_ProductCodeBase = "PRD001", mp_ProductCodeUser = "LOC-DAU-01",
                CreateDTime = nowUtc, CreateBy = "kien", LUDTime = nowUtc, LUBy = "kien", LogLUDTime = nowUtc, LogLUBy = "kien"
            });
            db.DvpPackIdInBoxes.AddRange(
                new DvpPackIdInBox { IDNo = "TEM2026000001", IDNo_User = "TEM-01", NetworkID = netId, OrgID = orgStr, InvCode = "KHO_TONG", BlockNo = "BLK-SAME-001", BlockType = "PALLET_20", ProductCode = "PRD001", ProductCodeUser = "LOC-DAU-01", FlagActive = "1", CreateTmpDTime = nowUtc, CreateTmpBy = "kien", LogLUDTime = nowUtc, LogLUBy = "kien" },
                new DvpPackIdInBox { IDNo = "TEM2026000002", IDNo_User = "TEM-02", NetworkID = netId, OrgID = orgStr, InvCode = "KHO_TONG", BlockNo = "BLK-SAME-001", BlockType = "PALLET_20", ProductCode = "PRD001", ProductCodeUser = "LOC-DAU-01", FlagActive = "1", CreateTmpDTime = nowUtc, CreateTmpBy = "kien", LogLUDTime = nowUtc, LogLUBy = "kien" }
            );
        }

        if (!await db.DvpPackBlockMixPrds.AnyAsync())
        {
            db.DvpPackBlockMixPrds.Add(new DvpPackBlockMixPrd
            {
                BlockMixNo = "BLK-MIX-001", NetworkID = netId, OrgID = orgStr, BlockType = "MIX_PALLET",
                InvCode = "KHO_TONG", InvLocalCode = "B1-01", LotNo = "LOT-2026-01", FlagActive = "1",
                Remark = "Block hỗn hợp nhiều phụ tùng", CreateDTime = nowUtc, CreateBy = "kien", LUDTime = nowUtc, LUBy = "kien", LogLUDTime = nowUtc, LogLUBy = "kien"
            });
        }

        if (!await db.InvFProductionSessions.AnyAsync())
        {
            db.InvFProductionSessions.Add(new InvFProductionSession
            {
                IF_PSNo = "PS20260001", NetworkID = netId, OrgID = orgStr, ShiftCode = "CA1",
                LotCode = "LOT-2026-01", ProductCode = "PRD001", QtyInput = 100, QtyVerified = 2,
                FlagActive = "1", CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.MapBlockBySessions.Add(new MapBlockBySession
            {
                BlockNo = "BLK-SAME-001", MMSTBSNo = "TBS20260001", NetworkID = netId, OrgID = orgStr,
                IF_PSNo = "PS20260001", ProductCode = "PRD001", InvCode = "KHO_TONG", BlockType = "PALLET_20",
                BlockSize = 20, BlockLocalID = "LINE-01", QtyInput = 20, QtyVerified = 2, FlagForgive = "0",
                LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }

        if (!await db.InvFFrmOuts.AnyAsync())
        {
            db.InvFFrmOuts.Add(new InvFFrmOut
            {
                IF_FONo = "FO20260001", NetworkID = netId, OrgID = orgStr, QRCodeVersion = "1.0",
                IF_InvOutNoUser = "LXK-2026-001", InvOutDateUser = nowUtc[..10], CustomerCode = "DL-HANOI-01",
                CustomerCodeSys = "CUS001", CustomerName = "Đại lý Ô tô Thành Công Hà Nội",
                MarketAreaCode = "MB", MarketAreaName = "Miền Bắc", InvCode = "KHO_TONG", InvName = "Kho Tổng Hà Nội",
                InvOutType = "OUT_SALE", TransportType = "XE_TAI", LicensePlates = "29C-888.99",
                FOutStatus = "PENDING", Remark = "Lệnh xuất kho EQR mẫu", CreateDTimeUTC = nowUtc, CreateBy = "kien",
                LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.InvFFrmOutDtls.Add(new InvFFrmOutDtl
            {
                IF_FONo = "FO20260001", OrgID = orgStr, ProductCodeUser = "LOC-DAU-01", ProductCode = "PRD001",
                ProductName = "Lọc dầu động cơ Hyundai chính hãng", UnitCode = "CAI", Qty = 10, ValConvert = 1,
                FlagProduct = "1", FOutStatusDtl = "PENDING", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }

        if (!await db.ModeSupporterConfigs.AnyAsync())
        {
            db.ModeSupporterConfigs.Add(new ModeSupporterConfig
            {
                ParamCode = "SUPPORTER_PWD", ParamDesc = "Mật khẩu mở chế độ kỹ thuật viên EQR",
                ParamValue = "ENABLED", SupporterPassword = "support@2026", NetworkID = netId, OrgID = orgStr, FlagActive = "1"
            });
        }

        if (!await db.RptSvNDStorePoints.AnyAsync())
        {
            db.RptSvNDStorePoints.Add(new RptSvNDStorePoint
            {
                PhoneNumber = "0901234567", ProgramNoSys = "PRG-LOYALTY-01", OrgID = orgStr, ProgramNo = "TICHDIEM2026",
                NetworkID = netId, UserID = "kien", TotalValPoint = 1500, TotalValPointUsed = 300,
                TotalValPointExpired = 0, TotalValPointAvail = 1200, ExpiryDTime = "2027-12-31",
                FlagActive = "1", FlagGift = "1", MST = "0101234567", NNTFullName = "Công ty Cổ phần Công nghệ idocNet",
                ProductCode = "PRD001", OrgID_PD = orgStr, LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
            db.RptSvNDStorePointDtls.Add(new RptSvNDStorePointDtl
            {
                PhoneNumber = "0901234567", ProgramNoSys = "PRG-LOYALTY-01", OrgID = orgStr, ProductID = "PRD001",
                NetworkID = netId, WarrantyNo = "WR-0001", WarrantyDTimeUTC = nowUtc, WarrantyBy = "kien",
                ValPoint = 1500, ContentType = "Tích điểm do xác thực sản phẩm", mlp_ProgramNo = "TICHDIEM2026",
                mlpdl_ProductCodeUser = "LOC-DAU-01", mlpdl_ProductName = "Lọc dầu động cơ Hyundai chính hãng",
                LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        if (!await db.RptSvNDExchangePoints.AnyAsync())
        {
            db.RptSvNDExchangePoints.Add(new RptSvNDExchangePoint
            {
                ExchangeNo = "EXC20260001", OrgID = orgStr, NetworkID = netId, PhoneNumber = "0901234567",
                UserID = "kien", ValUsedPoint = 300, MST = "0101234567", NNTFullName = "Công ty Cổ phần Công nghệ idocNet",
                ContentType = "Sử dụng điểm để đổi quà tặng", CreateDTimeUTC = nowUtc, CreateBy = "kien",
                FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.RptSvNDExchangePointInstProducts.Add(new RptSvNDExchangePointInstProduct
            {
                ExchangeNo = "EXC20260001", ProductCode = "PRD001", OrgID_PD = orgStr, NetworkID = netId,
                Qty = 1, ValPoint = 300, peppdt_ProductCodeUser = "LOC-DAU-01",
                peppdt_ProductName = "Lọc dầu động cơ Hyundai chính hãng", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.RptSvNDExchangePointInstPrograms.Add(new RptSvNDExchangePointInstProgram
            {
                ExchangeNo = "EXC20260001", ProgramNoSys = "PRG-LOYALTY-01", OrgID_PG = orgStr,
                NetworkID = netId, ValPoint = 300, LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }

        if (!await db.MstRatingStandards.AnyAsync())
        {
            db.MstRatingStandards.AddRange(
                new MstRatingStandard { RateStandardNo = "STD_QUALITY", NetworkID = netId, RateStandardName = "Chất lượng sản phẩm", RateStandardDesc = "Độ bền & hoàn thiện", ProductCode = "PRD001", OrgID_PD = orgStr, PointValue = 0.6, FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstRatingStandard { RateStandardNo = "STD_SERVICE", NetworkID = netId, RateStandardName = "Dịch vụ bảo hành", RateStandardDesc = "Tốc độ hỗ trợ đại lý", ProductCode = "PRD001", OrgID_PD = orgStr, PointValue = 0.4, FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }

        if (!await db.RptSvNDProductRatings.AnyAsync())
        {
            db.RptSvNDProductRatings.Add(new RptSvNDProductRating
            {
                ProductCode = "PRD001", OrgID_PD = orgStr, NetworkID = netId, ProductCodeUser = "LOC-DAU-01",
                ProductName = "Lọc dầu động cơ Hyundai chính hãng", RatingQty = 1, RatingTotalValue = 4.8,
                CreateDTimeUTC = nowUtc, CreateBy = "kien", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.RptSvNDRatingTimes.Add(new RptSvNDRatingTimes
            {
                RatingNo = "RT20260001", OrgID = orgStr, NetworkID = netId, ProductCode = "PRD001", OrgID_PD = orgStr,
                ProductCodeUser = "LOC-DAU-01", ProductName = "Lọc dầu động cơ Hyundai chính hãng",
                UserID = "kien", AccountId = "kien", UserName = "Kien", RatingTotalValue = 4.8,
                Comment = "Sản phẩm chính hãng, lọc sạch tốt", CreateDTimeUTC = nowUtc, CreateBy = "kien",
                FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.RptSvNDRatingTimesInstStandards.Add(new RptSvNDRatingTimesInstStandard
            {
                RatingNo = "RT20260001", RateStandardNo = "STD_QUALITY", NetworkID = netId, RatingStandardValue = 5,
                mrsd_RateStandardName = "Chất lượng sản phẩm", mrsipd_PointValue = 0.6, LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }

        if (!await db.RptSvNDUserRegisterTopics.AnyAsync())
        {
            db.RptSvNDUserRegisterTopics.Add(new RptSvNDUserRegisterTopic
            {
                RegisterTopicID = "TOP20260001", UserID = "kien", TopicType = "WARRANTY",
                DataValue1 = "PRD001", TopicKey = "topic_warranty_prd001", rsndurt_TopicID = "WARRANTY_ALERT",
                LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }

        if (!await db.MstNotifyUpdVersions.AnyAsync())
        {
            db.MstNotifyUpdVersions.Add(new MstNotifyUpdVersion
            {
                NotifyNo = "VER_2_1_0", NetworkID = netId, OrgID = orgStr, NotifyName = "Cập nhật QRBrand v2.1.0",
                NotifyContent = "Bổ sung quét block DVP & tích điểm QRBrand.", LinkUpdUrl = "https://inbrand.vn/app/download",
                MinVersion = "1.5.0", LatestVersion = "2.1.0", FlagNewVersion = "1", FlagForcedUpdate = "0",
                FlagStrongForcedUpdate = "0", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        await db.SaveChangesAsync();
    }
}
