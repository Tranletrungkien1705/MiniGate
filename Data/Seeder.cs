using System.Data;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniGate.Models;

namespace MiniGate.Data;

/// <summary>
/// Bộ khởi tạo và nâng cấp lược đồ tự động (SQLite + Neon Postgres) cùng dữ liệu mẫu doanh nghiệp cho MiniGate.
/// </summary>
public static class Seeder
{
    /// <summary>
    /// Thực thi tạo bảng, di trú cột thiếu an toàn (bẫy #28) và nạp dữ liệu mẫu idempotent cho Gateway &amp; MobileGate.
    /// </summary>
    public static async Task SeedAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        await VinaCore.Data.VinaEfSchemaHealer.EnsureSchemaAsync(db);
        await MigrateSqliteAutoAsync(db);
        await MigratePostgresAsync(db);
        await EnsureAppAccessPoliciesAsync(db);

        if (!await db.Orgs.AnyAsync(o => o.Id == TenantContext.DefaultOrgId))
        {
            db.Orgs.Add(new Org { Id = TenantContext.DefaultOrgId, Name = "Demo Gate", ApiKey = TenantContext.SeedKey(TenantContext.DefaultApiKey) });
            await db.SaveChangesAsync();
        }

        // Tuyến trỏ tới CHÍNH các dịch vụ fleet. UPSERT theo Prefix (idempotent).
        // URL KHÔNG còn viết cứng: đọc từ biến môi trường GATE_UPSTREAM_<PREFIX> (vd GATE_UPSTREAM_PIM).
        // Thiếu cấu hình -> bỏ qua tuyến đó (không seed URL đoán), quản trị viên khai báo qua màn hình Tuyến.
        var desired = new (string Name, string Prefix, bool Auth)[]
        {
            ("Identity (SSO/OIDC)", "sso", false), ("Product Center (PIM)", "pim", false),
            ("Warehouse (WMS)", "wms", false), ("E-Invoice", "invoice", false),
            ("Anti-counterfeit Stamp", "stamp", false), ("Traceability (nguồn gốc)", "trace", false),
            ("Car Service (RO)", "service", false), ("Showroom (bán xe)", "showroom", false),
            ("Insurance (bảo hiểm)", "insurance", false), ("Contract (bảo mật)", "contract", true),
            ("HR (nhân sự)", "hr", false), ("Reconcile (đối soát công nợ)", "reconcile", false),
            ("Promo (khuyến mãi/quay thưởng)", "promo", false), ("Origin (truy xuất GS1 theo lô)", "origin", false),
            ("T-VAN (truyền HĐĐT tới TCT)", "tvan", false), ("Sign (cổng ký số RSA)", "sign", false),
            ("Geo (danh mục hành chính 2025)", "geo", false), ("Notify (thông báo đa kênh)", "notify", false),
            ("Loyalty (hội viên/điểm)", "loyalty", false), ("CSKH (chăm sóc khách hàng)", "cskh", false),
            ("Payment (VNPay/MoMo)", "pay", false), ("Vehicle (sổ đăng ký xe VIN)", "vehicle", false),
            ("Parts (phụ tùng + đặt hàng ĐL)", "parts", false), ("Booking (đặt lịch dịch vụ)", "booking", false),
            ("Form (phôi/ấn chỉ)", "form", false), ("RBAC (phân quyền Sys_Access)", "rbac", false),
            ("Pricing (bảng giá)", "pricing", false), ("Sales (hợp đồng bán xe)", "sales", false),
            ("HTC (2010.HTC port màn 1:1)", "htc", false),
        };
        var existing = await db.Routes.ToDictionaryAsync(r => r.Prefix);
        var changed = false;
        foreach (var d in desired)
        {
            var url = Environment.GetEnvironmentVariable("GATE_UPSTREAM_" + d.Prefix.ToUpperInvariant());
            if (string.IsNullOrWhiteSpace(url)) continue;
            url = url.Trim().TrimEnd('/');
            if (existing.TryGetValue(d.Prefix, out var r))
            {
                if (r.UpstreamBaseUrl != url) { r.UpstreamBaseUrl = url; changed = true; }
            }
            else
            {
                db.Routes.Add(new GwRoute { Name = d.Name, Prefix = d.Prefix, UpstreamBaseUrl = url, RequireAuth = d.Auth, IsActive = true });
                changed = true;
            }
        }
        if (changed) await db.SaveChangesAsync();

        // API Clients doanh nghiệp (7 clients, idempotent theo ApiKey + bổ sung lifecycle/quota)
        var desiredClients = new (string Name, string ApiKey, int Rate, string Partner, string Plan, string Scopes, int Quota, int Used)[]
        {
            ("Mobile App Demo (Android/iOS)", "gk_demo_mobile", 60, "VinaCore Mobile App", "ENTERPRISE", "*", 100000, 12840),
            ("Hệ thống ERP & Kế toán Bravo Sync", "gk_erp_bravo_sync", 120, "Bravo ERP Software", "ENTERPRISE", "sso,pim,wms,invoice,reconcile,trace", 250000, 48910),
            ("Cổng Đại lý DMS Toàn Quốc", "gk_dms_dealer_portal", 180, "Hệ thống Đại lý Toàn quốc", "ENTERPRISE", "*", 300000, 91450),
            ("Dịch vụ Ký số QContract ESign", "gk_qcontract_esign", 90, "QContract Digital Sign", "STANDARD", "contract,sign,sso,notify", 80000, 21340),
            ("Máy quét PDA Kho & Tem InBrand", "gk_inbrand_pda_scanner", 240, "InBrand Logistics Ops", "ENTERPRISE", "wms,stamp,trace,origin,pim", 500000, 146200),
            ("Máy tính tiền & Hóa đơn POS", "gk_qinvoicelite_pos", 150, "POS Qinvoice Network", "STANDARD", "invoice,tvan,sign,pay", 120000, 64320),
            ("Tổng đài CSKH iGoss Omnichannel", "gk_cskh_igoss_omnichannel", 100, "iGoss Contact Center", "FREE", "cskh,notify,loyalty,booking", 25000, 18900)
        };
        var existingClients = await db.Clients.ToDictionaryAsync(c => c.ApiKey, StringComparer.OrdinalIgnoreCase);
        var addedOrUpdatedClients = false;
        foreach (var dc in desiredClients)
        {
            if (existingClients.TryGetValue(dc.ApiKey, out var existingC))
            {
                if (string.IsNullOrWhiteSpace(existingC.PartnerName))
                {
                    existingC.PartnerName = dc.Partner;
                    existingC.PlanCode = dc.Plan;
                    existingC.Status = string.IsNullOrWhiteSpace(existingC.Status) ? (existingC.IsActive ? "ACTIVE" : "SUSPENDED") : existingC.Status;
                    existingC.AllowedScopes = string.IsNullOrWhiteSpace(existingC.AllowedScopes) ? dc.Scopes : existingC.AllowedScopes;
                    if (existingC.DailyQuota <= 0) existingC.DailyQuota = dc.Quota;
                    if (existingC.DailyUsed == 0) existingC.DailyUsed = dc.Used;
                    existingC.ExpiresAt ??= DateTime.Now.AddYears(1);
                    existingC.LastUsedAt ??= DateTime.Now.AddMinutes(-5);
                    addedOrUpdatedClients = true;
                }
                continue;
            }
            // Ngoài máy phát triển khóa được sinh ngẫu nhiên nên nhận ra bản ghi đã nạp bằng tên.
            if (existingClients.Values.Any(c => c.Name == dc.Name)) continue;
            db.Clients.Add(new ApiClient
            {
                Name = dc.Name,
                ApiKey = TenantContext.SeedKey(dc.ApiKey),
                RateLimitPerMin = dc.Rate,
                IsActive = true,
                PartnerName = dc.Partner,
                PlanCode = dc.Plan,
                Status = "ACTIVE",
                AllowedScopes = dc.Scopes,
                DailyQuota = dc.Quota,
                DailyUsed = dc.Used,
                ExpiresAt = DateTime.Now.AddYears(1),
                LastUsedAt = DateTime.Now.AddMinutes(-12),
                CreatedAt = DateTime.Now.AddDays(-14)
            });
            addedOrUpdatedClients = true;
        }
        if (addedOrUpdatedClients) await db.SaveChangesAsync();

        // Nhật ký lưu lượng qua cổng 7 ngày gần nhất (36 bản ghi, idempotent khi bảng Logs trống)
        if (!await db.Logs.AnyAsync())
        {
            var baseDay = DateTime.Now.Date;
            var seedLogs = new (int DayOffset, int HourOffset, string Route, string Client, string Method, string Path, string Upstream, int Status, long Latency)[]
            {
                (-6, 9,  "Identity (SSO/OIDC)", "Mobile App Demo (Android/iOS)", "GET", "/gw/sso/healthz", "https://minisso-pw2f.onrender.com/healthz", 200, 28),
                (-6, 10, "Warehouse (WMS)", "Máy quét PDA Kho & Tem InBrand", "POST", "/gw/wms/api/v1/inventory/in", "https://miniwms.onrender.com/api/v1/inventory/in", 200, 74),
                (-6, 14, "E-Invoice", "Máy tính tiền & Hóa đơn POS", "POST", "/gw/invoice/api/v1/issue", "https://qinvoicelite.onrender.com/api/v1/issue", 201, 142),
                (-6, 16, "Anti-counterfeit Stamp", "Máy quét PDA Kho & Tem InBrand", "GET", "/gw/stamp/verify/TEM2026000001", "https://ministamp.onrender.com/verify/TEM2026000001", 200, 39),
                (-5, 8,  "Product Center (PIM)", "Cổng Đại lý DMS Toàn Quốc", "GET", "/gw/pim/api/products", "https://minipim.onrender.com/api/products", 200, 52),
                (-5, 11, "Car Service (RO)", "Hệ thống ERP & Kế toán Bravo Sync", "POST", "/gw/service/api/ro/checkin", "https://miniservice-hytf.onrender.com/api/ro/checkin", 200, 96),
                (-5, 13, "Contract (bảo mật)", "Dịch vụ Ký số QContract ESign", "POST", "/gw/contract/api/sign", "https://minicontract-512u.onrender.com/api/sign", 200, 164),
                (-5, 15, "Contract (bảo mật)", "anonymous", "GET", "/gw/contract/api/list", "", 401, 6),
                (-5, 17, "Showroom (bán xe)", "Cổng Đại lý DMS Toàn Quốc", "GET", "/gw/showroom/api/leads", "https://minishowroom.onrender.com/api/leads", 200, 63),
                (-4, 9,  "E-Invoice", "Máy tính tiền & Hóa đơn POS", "POST", "/gw/invoice/api/v1/issue", "https://qinvoicelite.onrender.com/api/v1/issue", 200, 128),
                (-4, 10, "T-VAN (truyền HĐĐT tới TCT)", "Máy tính tiền & Hóa đơn POS", "POST", "/gw/tvan/api/send-tct", "https://minitvan-tk.onrender.com/api/send-tct", 200, 215),
                (-4, 11, "Sign (cổng ký số RSA)", "Dịch vụ Ký số QContract ESign", "POST", "/gw/sign/api/rsa/sign", "https://minisign-9tjk.onrender.com/api/rsa/sign", 200, 112),
                (-4, 14, "Warehouse (WMS)", "Máy quét PDA Kho & Tem InBrand", "GET", "/gw/wms/api/v1/balance", "https://miniwms.onrender.com/api/v1/balance", 200, 44),
                (-4, 16, "CSKH (chăm sóc khách hàng)", "Tổng đài CSKH iGoss Omnichannel", "POST", "/gw/cskh/api/tickets", "https://minicskh-4pir.onrender.com/api/tickets", 201, 88),
                (-3, 8,  "Identity (SSO/OIDC)", "Cổng Đại lý DMS Toàn Quốc", "POST", "/gw/sso/token", "https://minisso-pw2f.onrender.com/token", 200, 47),
                (-3, 10, "Payment (VNPay/MoMo)", "Cổng Đại lý DMS Toàn Quốc", "POST", "/gw/pay/api/vnpay/ipn", "https://minipay-mje6.onrender.com/api/vnpay/ipn", 200, 134),
                (-3, 12, "Booking (đặt lịch dịch vụ)", "Mobile App Demo (Android/iOS)", "POST", "/gw/booking/api/slots", "https://minibooking.onrender.com/api/slots", 200, 67),
                (-3, 15, "Origin (truy xuất GS1 theo lô)", "Mobile App Demo (Android/iOS)", "GET", "/gw/origin/api/gs1/LOT-2026-01", "https://miniorigin-huug.onrender.com/api/gs1/LOT-2026-01", 404, 31),
                (-3, 18, "Traceability (nguồn gốc)", "Hệ thống ERP & Kế toán Bravo Sync", "GET", "/gw/trace/api/events", "https://minitrace.onrender.com/api/events", 200, 58),
                (-2, 9,  "E-Invoice", "Máy tính tiền & Hóa đơn POS", "POST", "/gw/invoice/api/v1/issue", "https://qinvoicelite.onrender.com/api/v1/issue", 200, 119),
                (-2, 11, "Warehouse (WMS)", "Máy quét PDA Kho & Tem InBrand", "POST", "/gw/wms/api/v1/inventory/out", "https://miniwms.onrender.com/api/v1/inventory/out", 200, 81),
                (-2, 13, "Anti-counterfeit Stamp", "Mobile App Demo (Android/iOS)", "GET", "/gw/stamp/verify/TEM2026000002", "https://ministamp.onrender.com/verify/TEM2026000002", 200, 36),
                (-2, 15, "Reconcile (đối soát công nợ)", "Hệ thống ERP & Kế toán Bravo Sync", "POST", "/gw/reconcile/api/sync", "https://minireconcile.onrender.com/api/sync", 502, 285),
                (-2, 17, "Reconcile (đối soát công nợ)", "Hệ thống ERP & Kế toán Bravo Sync", "POST", "/gw/reconcile/api/sync", "https://minireconcile.onrender.com/api/sync", 200, 148),
                (-1, 8,  "Identity (SSO/OIDC)", "Mobile App Demo (Android/iOS)", "GET", "/gw/sso/.well-known/jwks.json", "https://minisso-pw2f.onrender.com/.well-known/jwks.json", 200, 22),
                (-1, 10, "Product Center (PIM)", "Hệ thống ERP & Kế toán Bravo Sync", "GET", "/gw/pim/api/specs", "https://minipim.onrender.com/api/specs", 200, 49),
                (-1, 12, "Loyalty (hội viên/điểm)", "Mobile App Demo (Android/iOS)", "POST", "/gw/loyalty/api/points/add", "https://miniloyalty-pj9w.onrender.com/api/points/add", 200, 72),
                (-1, 14, "Notify (thông báo đa kênh)", "Tổng đài CSKH iGoss Omnichannel", "POST", "/gw/notify/api/push", "https://mininotify-yw4g.onrender.com/api/push", 200, 61),
                (-1, 16, "Contract (bảo mật)", "Dịch vụ Ký số QContract ESign", "POST", "/gw/contract/api/verify", "https://minicontract-512u.onrender.com/api/verify", 429, 9),
                (-1, 19, "Sales (hợp đồng bán xe)", "Cổng Đại lý DMS Toàn Quốc", "GET", "/gw/sales/api/orders", "https://minisales.onrender.com/api/orders", 200, 77),
                (0, 8,   "Identity (SSO/OIDC)", "Mobile App Demo (Android/iOS)", "GET", "/gw/sso/healthz", "https://minisso-pw2f.onrender.com/healthz", 200, 18),
                (0, 9,   "E-Invoice", "Máy tính tiền & Hóa đơn POS", "POST", "/gw/invoice/api/v1/issue", "https://qinvoicelite.onrender.com/api/v1/issue", 200, 108),
                (0, 10,  "Warehouse (WMS)", "Máy quét PDA Kho & Tem InBrand", "GET", "/gw/wms/api/v1/inventory/in", "https://miniwms.onrender.com/api/v1/inventory/in", 200, 41),
                (0, 11,  "Anti-counterfeit Stamp", "Máy quét PDA Kho & Tem InBrand", "POST", "/gw/stamp/api/box-map", "https://ministamp.onrender.com/api/box-map", 200, 56),
                (0, 12,  "CSKH (chăm sóc khách hàng)", "Tổng đài CSKH iGoss Omnichannel", "GET", "/gw/cskh/api/conversations", "https://minicskh-4pir.onrender.com/api/conversations", 200, 45),
                (0, 13,  "Geo (danh mục hành chính 2025)", "Cổng Đại lý DMS Toàn Quốc", "GET", "/gw/geo/api/provinces", "https://minigeo-fz3y.onrender.com/api/provinces", 503, 240)
            };
            foreach (var sl in seedLogs)
            {
                db.Logs.Add(new RequestLog
                {
                    OrgId = TenantContext.DefaultOrgId,
                    RouteName = sl.Route,
                    ClientName = sl.Client,
                    Method = sl.Method,
                    Path = sl.Path,
                    UpstreamUrl = sl.Upstream,
                    StatusCode = sl.Status,
                    LatencyMs = sl.Latency,
                    At = baseDay.AddDays(sl.DayOffset).AddHours(sl.HourOffset)
                });
            }
            await db.SaveChangesAsync();
        }

        await SeedMobileGateDataAsync(db);
        await SeedWave13CatalogAsync(db);
        await SeedGatewayEnterpriseAsync(db);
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
            try { await db.Database.ExecuteSqlRawAsync(stmt); } catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("[VinaCore] Suppressed error: {0}", ex.Message); }
        }

        // 2. Bổ sung cột còn thiếu trên các bảng đã tồn tại từ trước
        foreach (var entityType in db.Model.GetEntityTypes())
        {
            var tableName = entityType.GetTableName();
            if (string.IsNullOrWhiteSpace(tableName) || !existingTables.Contains(tableName)) continue;
            if (!System.Text.RegularExpressions.Regex.IsMatch(tableName, "^[A-Za-z0-9_]+$"))
                throw new InvalidOperationException($"Invalid SQLite table identifier: '{tableName}'");

            var existingCols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = string.Concat("PRAGMA table_info(\"", tableName, "\")");
                await using var rdr = await cmd.ExecuteReaderAsync();
                while (await rdr.ReadAsync()) existingCols.Add(rdr.GetString(1));
            }

            foreach (var prop in entityType.GetProperties())
            {
                var colName = prop.GetColumnName();
                if (string.IsNullOrWhiteSpace(colName) || existingCols.Contains(colName)) continue;
                if (!System.Text.RegularExpressions.Regex.IsMatch(colName, "^[A-Za-z0-9_]+$"))
                    throw new InvalidOperationException($"Invalid SQLite column identifier: '{colName}'");
                var clr = Nullable.GetUnderlyingType(prop.ClrType) ?? prop.ClrType;
                string colDef = clr == typeof(int) || clr == typeof(long) || clr == typeof(bool)
                    ? "INTEGER NOT NULL DEFAULT 0"
                    : clr == typeof(double) || clr == typeof(decimal) || clr == typeof(float)
                        ? "REAL NOT NULL DEFAULT 0"
                        : "TEXT NOT NULL DEFAULT ''";
                var alterSql = string.Concat("ALTER TABLE \"", tableName, "\" ADD COLUMN \"", colName, "\" ", colDef);
#pragma warning disable EF1002
                try { await db.Database.ExecuteSqlRawAsync(alterSql); } catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("[VinaCore] Suppressed error: {0}", ex.Message); }
#pragma warning restore EF1002
            }
        }
    }

    public static async Task MigratePostgresAsync(AppDbContext db)
    {
        if (!db.Database.IsNpgsql()) return;
        var def = TenantContext.DefaultOrgId;
        var conn = db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open) await conn.OpenAsync();

        static async Task ExecDdlAsync(System.Data.Common.DbConnection c, string commandText)
        {
            try
            {
                await using var cmd = c.CreateCommand();
                cmd.CommandText = commandText;
                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("[VinaCore] Suppressed error: {0}", ex.Message); }
        }

        var tables = new[] { "Routes", "Clients", "Logs" };
        var sql = new List<string>
        {
            "CREATE TABLE IF NOT EXISTS minigate.\"Orgs\" (\"Id\" uuid PRIMARY KEY, \"Name\" text NOT NULL DEFAULT '', \"ApiKey\" text NOT NULL DEFAULT '', \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Orgs_ApiKey\" ON minigate.\"Orgs\" (\"ApiKey\")",
        };
        foreach (var t in tables) sql.Add($"ALTER TABLE minigate.\"{t}\" ADD COLUMN IF NOT EXISTS \"OrgId\" uuid NOT NULL DEFAULT '{def}'");
        foreach (var s in sql) await ExecDdlAsync(conn, s);

        // Tạo bảng mới nếu thiếu từ GenerateCreateScript cho Postgres qua ADO.NET DbCommand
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
            await ExecDdlAsync(conn, stmt);
        }

        // Bổ sung cột còn thiếu trên các bảng Postgres đã tồn tại từ trước (idempotent via DbCommand)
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
                await ExecDdlAsync(conn, $"ALTER TABLE \"{schema}\".\"{tableName}\" ADD COLUMN IF NOT EXISTS \"{colName}\" {pgColDef}");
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
                    InvContactPhone = "0901234567", InvContactEmail = "kho.hn@vinacore.vn",
                    FlagActive = "1", FlagIn_Out = "1", Remark = "Kho nhập xuất chính", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new MstInventory
                {
                    InvCode = "KHO_HCM", InvCodeParent = "KHO_TONG", InvBUCode = "KHO_HCM", InvBUPattern = "KHO_TONG/KHO_HCM/",
                    InvLevel = "2", InvLevelType = "BRANCH", InvType = "SUB", InvName = "Kho Chi Nhánh TP.HCM",
                    InvAddress = "KCN Tân Bình, TP.HCM", InvContactName = "Trần Thị Miền Nam",
                    InvContactPhone = "0907654321", InvContactEmail = "kho.hcm@vinacore.vn",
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

        if (!await db.InvFInventoryIns.AnyAsync(x => x.IF_InvInNo == "IFIN20260002"))
        {
            db.InvFInventoryIns.Add(new InvFInventoryIn
            {
                IF_InvInNo = "IFIN20260002", NetworkID = netId, OrgID = orgStr, InvInType = "IN_BUY",
                InvCodeIn = "KHO_HCM", CustomerCode = "SUP001", mct_CustomerCode = "NCC-MOBIS",
                mct_CustomerName = "Nhà cung cấp Hyundai Mobis VN", mii_InvCode = "KHO_HCM", mii_InvName = "Kho Chi Nhánh TP.HCM",
                TotalValIn = 25000000, TotalValInDesc = 0, TotalValInAfterDesc = 25000000,
                IF_InvInStatus = "PENDING", Remark = "Nhập ắc quy khô phân phối miền Nam",
                CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.InvFInventoryInDtls.Add(new InvFInventoryInDtl
            {
                IF_InvInNo = "IFIN20260002", InvCodeInActual = "KHO_HCM", ProductCode = "PRD002", NetworkID = netId,
                Qty = 20, UPIn = 1250000, ValInvIn = 25000000, ValInAfterDesc = 25000000, UnitCode = "BINH",
                IF_InvInStatusDtl = "PENDING", mp_ProductCodeUser = "AC-QUY-12V", mp_ProductName = "Ắc quy khô 12V-60Ah",
                mp_FlagSerial = "1", mii_InvCode = "KHO_HCM", mii_InvName = "Kho Chi Nhánh TP.HCM", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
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
                ConfigDomain = "https://vinacore.vn/check", QRType = "QR", FlagMap = "1", Qty = 1000,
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

        if (!await db.InvInventoryVerifiedIDs.AnyAsync(x => x.IDNo == "TEM2026000004"))
        {
            db.InvInventoryVerifiedIDs.AddRange(
                new InvInventoryVerifiedID
                {
                    IDNo = "TEM2026000004", NetworkID = netId, OrgID = orgStr, InvCode = "KHO_HCM",
                    ProductCode = "PRD001", mp_ProductCodeUser = "LOC-DAU-01", mp_ProductName = "Lọc dầu động cơ Hyundai chính hãng",
                    ProductionLotNo = "LOT-2026-02", ProductionDate = "2026-02-05", ShiftInCode = "CA1", UserKCS = "kcs01",
                    BoxNo = "BOX2026002", CanNo = "", SecretNo = "PIN778899",
                    FlagMap = "1", FlagBox = "1", FlagCan = "0", FlagUI = "1", FlagSales = "1", FlagNG = "0",
                    IDType = "ID", StampCode = "ST-0004", StampType = "QR_PIN",
                    InvInDTime = nowUtc, InvBy = "kien", CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
                },
                new InvInventoryVerifiedID
                {
                    IDNo = "TEM2026000005", NetworkID = netId, OrgID = orgStr, InvCode = "KHO_TONG",
                    ProductCode = "PRD002", mp_ProductCodeUser = "AC-QUY-12V", mp_ProductName = "Ắc quy khô 12V-60Ah",
                    ProductionLotNo = "LOT-AQ-02", ProductionDate = "2026-02-10", ShiftInCode = "CA2", UserKCS = "kcs02",
                    BoxNo = "", CanNo = "", SecretNo = "PIN445566",
                    FlagMap = "0", FlagBox = "0", FlagCan = "0", FlagUI = "1", FlagSales = "0", FlagNG = "0",
                    IDType = "ID", StampCode = "ST-0005", StampType = "QR_PIN",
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
                MST = "0101234567", OrgID = orgStr, NetworkID = netId, NNTFullName = "Công ty Cổ phần Công nghệ VinaCore",
                DLCode = "DL-VINACORE-01", NNTAddress = "Tầng 6, Tòa nhà AC, Duy Tân, Cầu Giấy, Hà Nội",
                NNTPhone = "02439998888", PresentBy = "Nguyễn Văn A", ContactName = "Kiên Trần",
                ContactPhone = "0901234567", ContactEmail = "support@vinacore.vn", Website = "https://vinacore.vn",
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
                NNTFullName = "Công ty Cổ phần Công nghệ VinaCore", InvoiceStatus = "ISSUED",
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

        if (!await db.InvoiceInvoices.AnyAsync(x => x.InvoiceCode == "INV20260002"))
        {
            db.InvoiceInvoices.Add(new InvoiceInvoice
            {
                InvoiceCode = "INV20260002", MST = "0101234567", NetworkID = netId, OrgID = orgStr,
                RefNo = "SO20260002", FormNo = "1/001", Sign = "C26TID", InvoiceNo = "0000124",
                InvoiceDateUTC = nowUtc, CustomerNNTCode = "CUS001", CustomerNNTName = "Công ty TNHH Auto Minh Phát",
                CustomerNNTAddress = "Số 88 Giải Phóng, Hoàng Mai, Hà Nội", CustomerMST = "0109988776",
                TotalValInvoice = 5550000, TotalValVAT = 555000, TotalValPmt = 6105000,
                InvoicePDFFilePath = "/api/v1/eqr/invoice/INV20260002/pdf", InvoiceFilePathFull = "https://qinvoicelite.onrender.com/pdf/INV20260002.pdf",
                NNTFullName = "Công ty Cổ phần Công nghệ VinaCore", InvoiceStatus = "ALLOCATED",
                CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.InvoiceInvoiceDtls.Add(new InvoiceInvoiceDtl
            {
                InvoiceCode = "INV20260002", Idx = 1, NetworkID = netId, SpecCode = "PRD001",
                SpecName = "Lọc dầu động cơ Hyundai chính hãng", ProductID = "PRD001",
                ProductName = "Lọc dầu động cơ Hyundai chính hãng", UnitCode = "CAI", UnitName = "Cái",
                UnitPrice = 185000, Qty = 30, ValInvoice = 5550000, ValTax = 555000,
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
                FlagActive = "1", FlagGift = "1", MST = "0101234567", NNTFullName = "Công ty Cổ phần Công nghệ VinaCore",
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
                UserID = "kien", ValUsedPoint = 300, MST = "0101234567", NNTFullName = "Công ty Cổ phần Công nghệ VinaCore",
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
                NotifyContent = "Bổ sung quét block DVP & tích điểm QRBrand.", LinkUpdUrl = "https://vinacore.vn/app/download",
                MinVersion = "1.5.0", LatestVersion = "2.1.0", FlagNewVersion = "1", FlagForcedUpdate = "0",
                FlagStrongForcedUpdate = "0", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        await db.SaveChangesAsync();
        await SeedWave3DataAsync(db, nowUtc, netId, orgStr);
    }

    private static async Task SeedWave3DataAsync(AppDbContext db, string nowUtc, string netId, string orgStr)
    {
        // --- iGoss seed ---
        if (!await db.IgossConvTypes.AnyAsync())
        {
            db.IgossConvTypes.AddRange(
                new IgossConvType { TypeId = 1, Name = "Hỗ trợ kỹ thuật", NameCustomer = "Hỗ trợ kỹ thuật", IsSystem = true, IsActive = true, OrgID = orgStr },
                new IgossConvType { TypeId = 2, Name = "Tư vấn bán hàng", NameCustomer = "Tư vấn mua hàng", IsSystem = true, IsActive = true, OrgID = orgStr }
            );
        }
        if (!await db.IgossConvStatuses.AnyAsync())
        {
            db.IgossConvStatuses.AddRange(
                new IgossConvStatus { StatusId = 1, IgossOrgId = 1001, Name = "Mở", NameCustomer = "Đang tiếp nhận", IsSystem = true, IsActive = true, OrgID = orgStr },
                new IgossConvStatus { StatusId = 2, IgossOrgId = 1001, Name = "Đang xử lý", NameCustomer = "Đang xử lý", IsSystem = true, IsActive = true, OrgID = orgStr },
                new IgossConvStatus { StatusId = 3, IgossOrgId = 1001, Name = "Hoàn thành", NameCustomer = "Đã giải quyết", IsSystem = true, IsActive = true, OrgID = orgStr }
            );
        }
        if (!await db.IgossConvPriorities.AnyAsync())
        {
            db.IgossConvPriorities.AddRange(
                new IgossConvPriority { PriorityId = 1, Name = "Bình thường", NameCustomer = "Bình thường", IsSystem = true, IsActive = true },
                new IgossConvPriority { PriorityId = 2, Name = "Khẩn cấp", NameCustomer = "Ưu tiên cao", IsSystem = true, IsActive = true }
            );
        }
        if (!await db.IgossConvChannels.AnyAsync())
        {
            db.IgossConvChannels.AddRange(
                new IgossConvChannel { ChannelId = 1, IgossOrgId = 1001, Name = "Mobile App", NameCustomer = "Ứng dụng Mobile", IsSystem = true, IsActive = true, OrgID = orgStr },
                new IgossConvChannel { ChannelId = 2, IgossOrgId = 1001, Name = "Zalo OA", NameCustomer = "Zalo", IsSystem = true, IsActive = true, OrgID = orgStr }
            );
        }
        if (!await db.IgossConvSources.AnyAsync())
        {
            db.IgossConvSources.Add(new IgossConvSource { SourceId = 1, IgossOrgId = 1001, Name = "MobileGate App", NameCustomer = "MobileGate", IsSystem = true, IsActive = true, OrgID = orgStr });
        }
        if (!await db.IgossUsers.AnyAsync())
        {
            db.IgossUsers.Add(new IgossUserEntity { UserId = 101, Name = "Kiên Nguyễn", Email = "kien@vinacore.vn", Phone = "0901234567", IsAdmin = true, OrgID = orgStr });
        }
        if (!await db.IgossTeams.AnyAsync())
        {
            db.IgossTeams.Add(new IgossTeam { TeamId = 1, Name = "Đội Hỗ trợ Kỹ thuật", MembersJson = "[101]", OrgID = orgStr });
        }
        if (!await db.IgossCompanies.AnyAsync())
        {
            db.IgossCompanies.Add(new IgossCompany { CompanyId = 1, IgossOrgId = 1001, Name = "Công ty Cổ phần Công nghệ VinaCore", TaxCode = "0101234567", OrgID = orgStr });
        }
        if (!await db.IgossCustomers.AnyAsync())
        {
            db.IgossCustomers.Add(new IgossCustomer { CustomerId = 1, IgossOrgId = 1001, CompanyId = 1, Code = "CUS-IG-01", Name = "Đại lý Minh Phát", Email = "minhphat@dealer.vn", PhoneNo = "0901234567", Address = "123 Giải Phóng, Hà Nội", CreateDTime = nowUtc, UpdateDTime = nowUtc, OrgID = orgStr });
        }
        if (!await db.IgossProducts.AnyAsync())
        {
            db.IgossProducts.Add(new IgossProduct { ProductId = 1, IgossOrgId = 1001, Code = "LOC-DAU-01", Name = "Lọc dầu động cơ Hyundai chính hãng", GroupCode = "GRP_PT", BrandName = "HYUNDAI", IsActive = true, OrgID = orgStr });
        }
        if (!await db.IgossConversations.AnyAsync())
        {
            db.IgossConversations.Add(new IgossConversation
            {
                ConvId = 1001, IgossOrgId = 1001, Title = "Hỗ trợ kích hoạt bảo hành tem QRBrand",
                LastMessageId = 1, LastMessageSumary = "Xin chào, vui lòng kiểm tra mã tem PRD001-0001 giúp tôi.",
                CustomerId = 1, ProductId = 1, TypeId = 1, SourceId = 1, ChannelId = 1, PriorityId = 2, StatusId = 1,
                PicId = 101, TeamId = 1, CreatorId = 101, Tags = "QRBrand,Bảo hành",
                CreateDTime = nowUtc, UpdateDTime = nowUtc, OrgID = orgStr
            });
            db.IgossConvMessages.Add(new IgossConvMessage
            {
                MsgId = 1, ConvId = 1001, IgossOrgId = 1001, MsgType = "Msg", ChannelId = 1,
                Detail = "Xin chào, vui lòng kiểm tra mã tem PRD001-0001 giúp tôi.",
                Description = "Yêu cầu kiểm tra tem", MsgDTime = nowUtc, UserId = 101,
                IsIncoming = true, IsPin = true, Status = "Sent", CreateDTime = nowUtc, UpdateDTime = nowUtc, OrgID = orgStr
            });
        }
        if (!await db.IgossWorkTypes.AnyAsync())
        {
            db.IgossWorkTypes.Add(new IgossWorkType { WorkTypeId = 1, Name = "Xử lý yêu cầu hỗ trợ" });
        }
        if (!await db.IgossWorkflowTypes.AnyAsync())
        {
            db.IgossWorkflowTypes.Add(new IgossWorkflowType { WorkflowTypeId = 1, Name = "Quy trình CSKH chuẩn" });
        }
        if (!await db.IgossWorkUnits.AnyAsync())
        {
            db.IgossWorkUnits.Add(new IgossWorkUnit { WorkUnitId = 1, TypeId = 1, GroupId = 1, Name = "Kiểm tra serial & đối soát", StdTime = 30 });
        }
        if (!await db.IgossWorkFlows.AnyAsync())
        {
            db.IgossWorkFlows.Add(new IgossWorkFlow { WorkflowId = 1, IgossOrgId = 1001, TypeId = 1, Name = "Quy trình Tiếp nhận & Xử lý", Description = "Chuẩn CSKH 2 bước", ProductId = 1, IsActive = true, OrgID = orgStr });
        }
        if (!await db.IgossWorks.AnyAsync())
        {
            db.IgossWorks.Add(new IgossWork { WorkId = 5001, IgossOrgId = 1001, ConvId = 1001, TypeId = 1, WUId = 1, Idx = 1, Name = "Kiểm tra serial tem PRD001-0001", Description = "Đối chiếu nhật ký quét tem trên hệ thống", Status = "Open", Priority = "Normal", UserId = 101, TeamId = 1, StdTime = 30, CreateDTime = nowUtc, UpdateDTime = nowUtc, OrgID = orgStr });
            db.IgossWorkMsgs.Add(new IgossWorkMsg { SessionId = 1, WorkId = 5001, Idx = 1, Detail = "Đã tiếp nhận và kiểm tra log quét.", UserId = 101, UserFullName = "Kiên Nguyễn", UserEmail = "kien@vinacore.vn", Date = nowUtc[..10], Time = nowUtc[11..], CreateDTime = nowUtc, OrgID = orgStr });
        }
        if (!await db.IgossKBCategories.AnyAsync())
        {
            db.IgossKBCategories.Add(new IgossKBCategory { CategoryId = 1, Name = "Hướng dẫn InBrand & EQR", Enabled = true, OrgID = orgStr });
        }
        if (!await db.IgossKBs.AnyAsync())
        {
            db.IgossKBs.Add(new IgossKB { KBId = 1, CategoryId = 1, Title = "Quy trình đóng thùng & ghép block DVP", Tag = "DVP,Block", Detail = "Quét từng tem lẻ vào hộp, sau đó ghép hộp thành Block.", Status = "Public", CreateUserId = 101, CreateDTime = nowUtc, UpdateDTime = nowUtc, OrgID = orgStr });
        }
        if (!await db.IgossMenuItems.AnyAsync())
        {
            db.IgossMenuItems.Add(new IgossMenuItem { Code = "MNU_CONV", Menu = "MAIN", Title = "Hội thoại CSKH", Url = "/iGoss", ImageUrl = "bi-chat-dots", Idx = 1, OrgID = orgStr });
        }
        if (!await db.IgossUserShortcuts.AnyAsync())
        {
            db.IgossUserShortcuts.Add(new IgossUserShortcut { ShortcutId = 1, IgossOrgId = 1001, UserId = 101, Title = "Tạo hội thoại nhanh", Url = "/iGoss", Type = "Mobile", IsSystem = true, Detail = "Mở màn hình iGoss", OrgID = orgStr });
        }
        if (!await db.IgossAssistantConfigs.AnyAsync())
        {
            db.IgossAssistantConfigs.Add(new IgossAssistantConfig { OrgID = orgStr, UserCode = "kien", IconUrl = "/assets/igoss-assistant.png", UpdateDTime = nowUtc });
        }

        // --- DMS seed ---
        if (!await db.MstBrands.AnyAsync())
        {
            db.MstBrands.Add(new MstBrand { BrandCode = "HYUNDAI", NetworkID = netId, BrandName = "Hyundai Genuine Parts", NetworkBrandCode = "HYUNDAI", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
        }
        if (!await db.MstProductTypes.AnyAsync())
        {
            db.MstProductTypes.Add(new MstProductType { ProductType = "PRODUCT", NetworkID = netId, ProductTypeName = "Hàng hóa vật lý", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
        }
        if (!await db.MstOrderTypes.AnyAsync())
        {
            db.MstOrderTypes.AddRange(
                new MstOrderType { OrderType = "SO", NetworkID = netId, OrderTypeName = "Đơn đặt hàng SO", FlagSellOut = "1", FlagSellDealer = "0", FlagSellDetail = "1", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstOrderType { OrderType = "DL", NetworkID = netId, OrderTypeName = "Đơn hàng đại lý DL", FlagSellOut = "0", FlagSellDealer = "1", FlagSellDetail = "1", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }
        if (!await db.MstPromotionMainTypes.AnyAsync())
        {
            db.MstPromotionMainTypes.Add(new MstPromotionMainType { PRMMainType = "PRODUCT", NetworkID = netId, PRMMainTypeName = "Khuyến mại theo sản phẩm", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
        }
        if (!await db.MstPromotionPrmTypes.AnyAsync())
        {
            db.MstPromotionPrmTypes.Add(new MstPromotionPrmType { PRMPrmType = "DISCOUNT_PERCENT", NetworkID = netId, PRMPrmTypeName = "Chiết khấu phần trăm", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
        }
        if (!await db.PrmPromotions.AnyAsync())
        {
            db.PrmPromotions.Add(new PrmPromotion
            {
                PRMCodeSys = "PRM20260001", NetworkID = netId, CustomerCodeSys = "CUS001", PRMCode = "KM_THANG_12",
                PRMMainType = "PRODUCT", PRMPrdType = "DISCOUNT_PERCENT", PRMName = "Khuyến mại phụ tùng cuối năm",
                BudgetVal = 50000000, EffDTimeStart = "2026-01-01 00:00:00", EffDTimeEnd = "2026-12-31 23:59:59",
                FlagParallel = "1", FlagMulti = "1", FlagAllOrg = "1", FlagAllUserCode = "1", FlagAllCustomerGrp = "1",
                PRMStatus = "APPROVE", FlagShow = "1", CreateDTimeUTC = nowUtc, CreateBy = "SYSTEM",
                LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM", mprmmt_PRMMainType = "PRODUCT", mprmmt_PRMMainTypeName = "Khuyến mại theo sản phẩm",
                mprmpt_PRMPrmType = "DISCOUNT_PERCENT", mprmpt_PRMPrmTypeName = "Chiết khấu phần trăm"
            });
            db.PrmPromotionMains.Add(new PrmPromotionMain { PRMCodeSys = "PRM20260001", Idx = 1, NetworkID = netId, Qty = 2, Amount = 0, TotalValOrd = 0, CurrencyCode = "VND", ExchangeRate = 1, FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
            db.PrmPromotionPrms.Add(new PrmPromotionPrm { PRMCodeSys = "PRM20260001", Idx = 1, NetworkID = netId, Qty = 1, UPDc = 0, UPRateDc = 10, ValOrdRateDc = 10, CurrencyCode = "VND", ExchangeRate = 1, FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
            db.PrmPromotionPrmSpecs.Add(new PrmPromotionPrmSpec { PRMCodeSys = "PRM20260001", Idx = 1, RefCode = "PRD001", RefType = "PRODUCT", U_RefCode = "LOC-DAU-01", U_RefName = "Lọc dầu động cơ Hyundai chính hãng", U_UnitCode = "CAI", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
        }
        if (!await db.MstPrdPrices.AnyAsync())
        {
            db.MstPrdPrices.Add(new MstPrdPrice
            {
                PrdPriceCode = "BG2026_CHUAN", NetworkID = netId, PrdPriceName = "Bảng giá bán buôn 2026",
                EffDateStart = "2026-01-01", EffDateEnd = "2026-12-31", FlagCommon = "1", FlagActive = "1",
                FlagShow = "1", CreateDTimeUTC = nowUtc, CreateBy = "SYSTEM", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
            db.MstPrdPriceDtls.Add(new MstPrdPriceDtl
            {
                PrdPriceCode = "BG2026_CHUAN", ProductCode = "PRD001", ValPrice = 185000, CurrencyCode = "VND", ExchangeRate = 1,
                LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }
        if (!await db.MstIssueVouchers.AnyAsync())
        {
            db.MstIssueVouchers.Add(new MstIssueVoucher
            {
                IssueCodeSys = "ISS20260001", NetworkID = netId, IssueCode = "VC-TET-2026",
                IssueName = "Đợt phát hành Voucher Tri ân 2026", EffDateStart = "2026-01-01", EffDateEnd = "2026-12-31",
                ValIssue = 100000, QtyVoucher = 10, FlagActive = "1", FavorType = "AMOUNT",
                CreateDTimeUTC = nowUtc, CreateBy = "SYSTEM", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
            db.MstIssueVoucherDtls.Add(new MstIssueVoucherDtl
            {
                IssueCodeSys = "ISS20260001", VoucherID = "VCH-2026-0001", NetworkID = netId, IssueCode = "VC-TET-2026",
                IssueName = "Đợt phát hành Voucher Tri ân 2026", IssueStatus = "ACTIVE", FlagActive = "1",
                EffDateStart = "2026-01-01", EffDateEnd = "2026-12-31", UPDc_FavorType = 100000,
                LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }
        if (!await db.OrdOrderSOs.AnyAsync())
        {
            db.OrdOrderSOs.Add(new OrdOrderSO
            {
                OrderSONoSys = "SO20260001", NetworkID = netId, OrderNo = "SO-0001",
                OrderType = "SO", CustomerCodeSys = "CUS001", CustomerCode = "DL001", CustomerName = "Công ty TNHH Auto Minh Phát",
                OrderStatus = "PENDING", TotalValOrderAppr = 1850000, TotalValOrderDc = 0, TotalValReceivables = 2035000,
                TotalValPmt = 0, TotalValRemain = 2035000, CurrencyCode = "VND", ExchangeRate = 1,
                CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.OrdOrderSODtls.Add(new OrdOrderSODtl
            {
                OrderSONoSys = "SO20260001", ProductCode = "PRD001", NetworkID = netId,
                mp_ProductCodeUser = "LOC-DAU-01", ProductName = "Lọc dầu động cơ Hyundai chính hãng", UnitCode = "CAI",
                QtyOrd = 10, QtyAppr = 10, UPOrd = 185000, UPAppr = 185000, TPAppr = 1850000, VATRateCode = "VAT10", VATRate = 10,
                CurrencyCode = "VND", ExchangeRate = 1, OrderStatusDtl = "PENDING", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }
        if (!await db.OrdOrderSOs.AnyAsync(x => x.OrderSONoSys == "SO20260002"))
        {
            db.OrdOrderSOs.Add(new OrdOrderSO
            {
                OrderSONoSys = "SO20260002", NetworkID = netId, OrderNo = "SO-0002",
                OrderType = "SO", CustomerCodeSys = "CUS001", CustomerCode = "DL-HANOI-01", CustomerName = "Đại lý Ô tô Thành Công Hà Nội",
                OrderStatus = "APPROVE", TotalValOrderAppr = 5550000, TotalValOrderDc = 0, TotalValReceivables = 6105000,
                TotalValPmt = 6105000, TotalValRemain = 0, CurrencyCode = "VND", ExchangeRate = 1,
                CreateDTimeUTC = nowUtc, CreateBy = "kien", ApprDTimeUTC = nowUtc, ApprBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.OrdOrderSODtls.Add(new OrdOrderSODtl
            {
                OrderSONoSys = "SO20260002", ProductCode = "PRD001", NetworkID = netId,
                mp_ProductCodeUser = "LOC-DAU-01", ProductName = "Lọc dầu động cơ Hyundai chính hãng", UnitCode = "CAI",
                QtyOrd = 30, QtyAppr = 30, UPOrd = 185000, UPAppr = 185000, TPAppr = 5550000, VATRateCode = "VAT10", VATRate = 10,
                CurrencyCode = "VND", ExchangeRate = 1, OrderStatusDtl = "APPROVE", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }

        if (!await db.OrdOrderDLs.AnyAsync())
        {
            db.OrdOrderDLs.Add(new OrdOrderDL
            {
                OrderDLNoSys = "DL20260001", NetworkID = netId, OrderNo = "DL-0001",
                OrderType = "DL", CustomerCodeSys = "CUS001", CustomerCode = "DL001", CustomerName = "Công ty TNHH Auto Minh Phát",
                OrderStatus = "PENDING", TotalValOrderAppr = 925000, TotalValReceivables = 1017500, TotalValRemain = 1017500,
                CurrencyCode = "VND", ExchangeRate = 1, CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.OrdOrderDLDtls.Add(new OrdOrderDLDtl
            {
                OrderDLNoSys = "DL20260001", ProductCode = "PRD001", NetworkID = netId,
                mp_ProductCodeUser = "LOC-DAU-01", ProductName = "Lọc dầu động cơ Hyundai chính hãng", UnitCode = "CAI",
                QtyOrd = 5, QtyAppr = 5, UPOrd = 185000, UPAppr = 185000, TPAppr = 925000, VATRateCode = "VAT10", VATRate = 10,
                CurrencyCode = "VND", ExchangeRate = 1, OrderStatusDtl = "PENDING", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }
        if (!await db.OrdOrderSRs.AnyAsync())
        {
            db.OrdOrderSRs.Add(new OrdOrderSR
            {
                OrderSRNoSys = "SR20260001", NetworkID = netId, OrderNo = "SR-0001",
                OrderType = "SR", CustomerCodeSys = "CUS001", CustomerCode = "DL001", CustomerName = "Công ty TNHH Auto Minh Phát",
                OrderStatus = "PENDING", TotalValOrderAppr = 370000, TotalValReceivables = 407000, TotalValRemain = 407000,
                CurrencyCode = "VND", ExchangeRate = 1, CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.OrdOrderSRDtls.Add(new OrdOrderSRDtl
            {
                OrderSRNoSys = "SR20260001", ProductCode = "PRD001", NetworkID = netId,
                mp_ProductCodeUser = "LOC-DAU-01", ProductName = "Lọc dầu động cơ Hyundai chính hãng", UnitCode = "CAI",
                QtyOrd = 2, QtyAppr = 2, UPOrd = 185000, UPAppr = 185000, TPAppr = 370000, VATRateCode = "VAT10", VATRate = 10,
                CurrencyCode = "VND", ExchangeRate = 1, OrderStatusDtl = "PENDING", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }
        if (!await db.PmtPaymentOrders.AnyAsync())
        {
            db.PmtPaymentOrders.Add(new PmtPaymentOrder
            {
                PmtOrdNoSys = "PMT20260001", NetworkID = netId, OrderNoSys = "SO20260001", OrderSysType = "SO",
                PmtMethodType = "BANK_TRANSFER", PmtVal = 1000000, CurrencyCode = "VND", ExchangeRate = 1,
                PmtStatus = "PENDING", CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }
        if (!await db.CustomerSales.AnyAsync())
        {
            db.CustomerSales.Add(new CustomerSales { Month = "2026-12", CustomerCodeSys = "CUS001", mc_CustomerCode = "DL001", mc_CustomerName = "Công ty TNHH Auto Minh Phát", SalesLevel0 = 25000000, ValAwardLevel0 = 500000, FlagActive = "1", LogLUDateTime = nowUtc, LogLUBy = "SYSTEM" });
        }
        if (!await db.InosLicOrgSolutions.AnyAsync())
        {
            db.InosLicOrgSolutions.AddRange(
                new InosLicOrgSolution { SolutionCode = "DMS", Name = "Skycic DMS", Domain = "dms.vinacore.vn", UserCode = "kien", FlagCurrentUser = "1" },
                new InosLicOrgSolution { SolutionCode = "QCONTRACT", Name = "VinaCore Hợp đồng điện tử", Domain = "contract.vinacore.vn", UserCode = "kien", FlagCurrentUser = "1" }
            );
        }

        // --- QContract seed ---
        if (!await db.SysUserAccounts.AnyAsync())
        {
            db.SysUserAccounts.Add(new SysUserAccount
            {
                UserCode = "kien", UserName = "Kien Nguyen", UserPassword = TenantContext.SeedKey("123"), EMail = "kien@vinacore.vn",
                PhoneNo = "0901234567", NetworkID = netId, CustomerCodeSys = "CUS001", CustomerCode = "DL001",
                CustomerName = "Công ty TNHH Auto Minh Phát", MST = "0101234567",
                FlagSysAdmin = "1", FlagNNTAdmin = "1", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }
        if (!await db.MstContractTypes.AnyAsync())
        {
            db.MstContractTypes.AddRange(
                new MstContractType { ContractType = "SALES", NetworkID = netId, ContractTypeName = "Hợp đồng mua bán hàng hóa", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstContractType { ContractType = "SERVICE", NetworkID = netId, ContractTypeName = "Hợp đồng cung cấp dịch vụ", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }
        if (!await db.MstCurrencyExes.AnyAsync())
        {
            db.MstCurrencyExes.AddRange(
                new MstCurrencyEx { CurrencyCode = "VND", NetworkID = netId, CurrencyName = "Việt Nam Đồng", BaseCurrencyCode = "VND", BuyRate = 1, SellRate = 1, UpdatedTime = nowUtc, LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCurrencyEx { CurrencyCode = "USD", NetworkID = netId, CurrencyName = "Đô la Mỹ", BaseCurrencyCode = "VND", BuyRate = 25350, SellRate = 25450, UpdatedTime = nowUtc, LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }
        if (!await db.ContractContracts.AnyAsync())
        {
            db.ContractContracts.Add(new ContractContract
            {
                ContractCode = "HD20260001", NetworkID = netId, OrgID = orgStr, ContractNo = "01/2026/HĐMB",
                ContractName = "Hợp đồng cung cấp phụ tùng Hyundai 2026", ContractType = "SALES",
                ContractDateUTC = nowUtc, EffDateStart = "2026-01-01", EffDateEnd = "2026-12-31",
                CurrencyCode = "VND", CurrencyRate = 1, ValContract = 185000000, ValExchange = 185000000, ValRemain = 185000000,
                ContractStatus = "WAITCHECK", EffStatus = "EFFECTIVE", FlagOrgCreate = "1", FlagActive = "1",
                NNTFullName = "Công ty Cổ phần Công nghệ VinaCore", ContactName = "Kiên Nguyễn",
                UserNameCreate = "Kiên Nguyễn", PhoneNoCreate = "0901234567", EMailCreate = "support@vinacore.vn",
                UserCodeCreate = "kien", CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.ContractContractDtls.Add(new ContractContractDtl
            {
                ContractCode = "HD20260001", Idx = 1, SpecCode = "PRD001", NetworkID = netId,
                SpecName = "Lọc dầu động cơ Hyundai chính hãng", UnitCode = "CAI", UnitName = "Cái",
                Qty = 1000, UnitPrice = 185000, ValContract = 185000000, VATRateCode = "VAT10", VATRate = 10, ValTax = 18500000,
                LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.ContractContractParties.Add(new ContractContractParty
            {
                ContractCode = "HD20260001", PartyCode = "PARTY_B", NetworkID = netId,
                CustomerCodeSys = "CUS001", CustomerCode = "DL001", CustomerName = "Công ty TNHH Auto Minh Phát",
                MST = "0109988776", CustomerEmail = "minhphat@dealer.vn", CustomerPhoneNo = "0901234567",
                RepresentName = "Nguyễn Minh Phát", RepresentPosition = "Giám đốc",
                ContractPartyStatus = "PENDING", FlagOrgCreate = "0", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.ContractCheckers.Add(new ContractChecker
            {
                ContractCode = "HD20260001", UserCode = "kien", NetworkID = netId, UserName = "Kien Nguyen",
                Idx = 1, FlagCheck = "0", FlagChecker = "1", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.ContractUserInContracts.Add(new ContractUserInContract
            {
                ContractCode = "HD20260001", UserCode = "kien", UserName = "Kien Nguyen", EMail = "kien@vinacore.vn",
                LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }
        else
        {
            var hd1 = await db.ContractContracts.FirstOrDefaultAsync(x => x.ContractCode == "HD20260001");
            if (hd1 != null && string.IsNullOrWhiteSpace(hd1.NNTFullName))
            {
                hd1.NNTFullName = "Công ty Cổ phần Công nghệ VinaCore";
                hd1.UserNameCreate = "Kiên Nguyễn";
                hd1.PhoneNoCreate = "0901234567";
                hd1.EMailCreate = "support@vinacore.vn";
            }
        }
        if (!await db.ContractContracts.AnyAsync(x => x.ContractCode == "HD20260002"))
        {
            db.ContractContracts.Add(new ContractContract
            {
                ContractCode = "HD20260002", NetworkID = netId, OrgID = orgStr, ContractNo = "02/2026/HĐDV",
                ContractName = "Hợp đồng dịch vụ tích hợp Hóa đơn điện tử Qinvoice", ContractType = "SERVICE",
                ContractDateUTC = nowUtc, EffDateStart = "2026-02-01", EffDateEnd = "2027-01-31",
                CurrencyCode = "VND", CurrencyRate = 1, ValContract = 48000000, ValExchange = 48000000, ValRemain = 0,
                ContractStatus = "SIGNED", EffStatus = "EFFECTIVE", FlagOrgCreate = "1", FlagActive = "1",
                ApprDTimeUTC = nowUtc, ApprBy = "kien", ConfirmDTimeUTC = nowUtc, ConfirmBy = "kien",
                NNTFullName = "Công ty Cổ phần Công nghệ VinaCore", ContactName = "Kiên Nguyễn",
                UserNameCreate = "Kiên Nguyễn", PhoneNoCreate = "0901234567", EMailCreate = "support@vinacore.vn",
                UserCodeCreate = "kien", CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.ContractContractParties.Add(new ContractContractParty
            {
                ContractCode = "HD20260002", PartyCode = "PARTY_B", NetworkID = netId,
                CustomerCodeSys = "CUS001", CustomerCode = "DL-HANOI-01", CustomerName = "Đại lý Ô tô Thành Công Hà Nội",
                MST = "0101122334", CustomerEmail = "ketoan@thanhconghn.vn", CustomerPhoneNo = "02438889999",
                RepresentName = "Trần Quốc Bảo", RepresentPosition = "Phó Giám đốc",
                ContractPartyStatus = "APPROVED", FlagOrgCreate = "0", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.ContractSendHists.Add(new ContractSendHist
            {
                ContractCode = "HD20260002", PartyCode = "PARTY_B", PartyName = "Đại lý Ô tô Thành Công Hà Nội",
                UserName = "kien", DTimeSend = nowUtc, ChannelType = "EMAIL", BulletinType = "EMAIL",
                InfoReceive = "ketoan@thanhconghn.vn", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }
        if (!await db.ContractContracts.AnyAsync(x => x.ContractCode == "HD20260003"))
        {
            db.ContractContracts.Add(new ContractContract
            {
                ContractCode = "HD20260003", NetworkID = netId, OrgID = orgStr, ContractNo = "03/2026/HĐNT",
                ContractName = "Hợp đồng nguyên tắc phân phối Tem chống giả InBrand 2026", ContractType = "SALES",
                ContractDateUTC = nowUtc, EffDateStart = "2026-03-01", EffDateEnd = "2026-12-31",
                CurrencyCode = "VND", CurrencyRate = 1, ValContract = 120000000, ValExchange = 120000000, ValRemain = 120000000,
                ContractStatus = "APPROVED", EffStatus = "EFFECTIVE", FlagOrgCreate = "1", FlagActive = "1",
                ApprDTimeUTC = nowUtc, ApprBy = "kien",
                NNTFullName = "Công ty Cổ phần Công nghệ VinaCore", ContactName = "Kiên Nguyễn",
                UserNameCreate = "Kiên Nguyễn", PhoneNoCreate = "0901234567", EMailCreate = "support@vinacore.vn",
                UserCodeCreate = "kien", CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.ContractContractParties.Add(new ContractContractParty
            {
                ContractCode = "HD20260003", PartyCode = "PARTY_B", NetworkID = netId,
                CustomerCodeSys = "SUP001", CustomerCode = "DL-HCM-02", CustomerName = "Công ty TNHH Phân phối Phương Nam",
                MST = "0309988776", CustomerEmail = "hopdong@phuongnam.vn", CustomerPhoneNo = "02838887777",
                RepresentName = "Lê Hoàng Nam", RepresentPosition = "Giám đốc điều hành",
                ContractPartyStatus = "PENDING", FlagOrgCreate = "0", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }
        if (!await db.SysGroups.AnyAsync())
        {
            db.SysGroups.Add(new SysGroup { GroupCode = "GRP_ADMIN", NetworkID = netId, GroupName = "Quản trị viên hệ thống", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
            db.SysAccesses.Add(new SysAccess { GroupCode = "GRP_ADMIN", ObjectCode = "MNU_QCONTRACT", so_ObjectCode = "MNU_QCONTRACT", so_ObjectName = "Quản lý hợp đồng QContract", so_ServiceCode = "QCONTRACT", so_FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
        }

        // --- Wave 4: Qinvoice seed ---
        if (!await db.MstInvoiceTypes.AnyAsync())
        {
            db.MstInvoiceTypes.AddRange(
                new MstInvoiceType { InvoiceType = "01GTKT", NetworkID = netId, InvoiceTypeName = "Hóa đơn Giá trị gia tăng", TTType = "TT78", FlagActive = "1", Remark = "GTGT điện tử", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstInvoiceType { InvoiceType = "02GTTT", NetworkID = netId, InvoiceTypeName = "Hóa đơn Bán hàng", TTType = "TT78", FlagActive = "1", Remark = "Bán hàng điện tử", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }
        if (!await db.InvoiceLicenses.AnyAsync())
        {
            db.InvoiceLicenses.Add(new InvoiceLicense
            {
                MST = "0101234567", NetworkID = netId, TotalQty = 1000, TotalQtyIssued = 120, TotalQtyUsed = 120, TotalQtyCancel = 5,
                Qty = 880, FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }
        if (!await db.InvoiceInvoiceInputs.AnyAsync())
        {
            db.InvoiceInvoiceInputs.Add(new InvoiceInvoiceInput
            {
                InvoiceCode = "INVIN20260001", MST = "0101234567", NetworkID = netId, FormNo = "1", Sign = "C26TAA",
                InvoiceNo = "0000125", InvoiceDateUTC = nowUtc, CustomerNNTCode = "SUP001", CustomerNNTName = "Nhà cung cấp Hyundai Mobis VN",
                CustomerMST = "2300998877", CurrencyCode = "VND", CurrencyRate = 1,
                TotalValInvoice = 12000000, TotalValVAT = 1200000, TotalValPmt = 13200000,
                InvoiceStatus = "PENDING", NNTFullName = "Công ty CP Công nghệ VinaCore",
                CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.InvoiceInvoiceInputDtls.Add(new InvoiceInvoiceInputDtl
            {
                InvoiceCode = "INVIN20260001", Idx = 1, NetworkID = netId, SpecCode = "PRD001", SpecName = "Lọc dầu động cơ Hyundai chính hãng",
                ProductID = "PRD001", ProductName = "Lọc dầu động cơ Hyundai chính hãng", UnitCode = "CAI", UnitName = "Cái",
                Qty = 100, UnitPrice = 120000, ValInvoice = 12000000, VATRateCode = "VAT10", VATRate = 10, ValTax = 1200000,
                InvoiceDtlStatus = "ACTIVE", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }
        if (!await db.MstSvSysUsers.AnyAsync())
        {
            db.MstSvSysUsers.Add(new MstSvSysUser
            {
                UserCode = "kien", UserName = "Kien Nguyen (MstSv)", UserPassword = TenantContext.SeedKey("123"), UserEmail = "kien@vinacore.vn",
                CreateDTimeUTC = nowUtc, EffDTimeUTC = nowUtc, FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        // --- Wave 4: Approvals seed ---
        if (!await db.MstDataTypes.AnyAsync())
        {
            db.MstDataTypes.AddRange(
                new MstDataType { DataType = "TEXT", NetworkID = netId, DataTypeDesc = "Chuỗi ký tự", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstDataType { DataType = "NUMBER", NetworkID = netId, DataTypeDesc = "Số nguyên / thực", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstDataType { DataType = "DATE", NetworkID = netId, DataTypeDesc = "Ngày tháng", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }
        if (!await db.MstApprovalTypes.AnyAsync())
        {
            db.MstApprovalTypes.AddRange(
                new MstApprovalType { ApprovalType = "SEQUENTIAL", OrgID = orgStr, NetworkID = netId, ApprovalTypeName = "Duyệt tuần tự", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstApprovalType { ApprovalType = "PARALLEL", OrgID = orgStr, NetworkID = netId, ApprovalTypeName = "Duyệt song song", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }
        if (!await db.MstCategoryTemplateTypes.AnyAsync())
        {
            db.MstCategoryTemplateTypes.Add(new MstCategoryTemplateType
            {
                CatTplType = "FINANCE", OrgID = orgStr, NetworkID = netId, CatTplTypeName = "Tài chính & Đề xuất chi", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }
        if (!await db.MstTemplates.AnyAsync())
        {
            db.MstTemplates.Add(new MstTemplate
            {
                TplCodeSys = "TPL20260001", OrgID = orgStr, NetworkID = netId, CatTplType = "FINANCE",
                TplCode = "DX-MUA-SAM", TplName = "Đề xuất mua sắm thiết bị", TplDesc = "Mẫu trình ký mua sắm nội bộ",
                FlagESign = "0", FlagAttachFile = "1", FlagSignFlowIdx = "1", FlagActive = "1", UsedDTime = nowUtc,
                LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
            db.TplDynamicFields.Add(new TplDynamicField
            {
                TplCodeSys = "TPL20260001", Idx = 1, DynamicFieldCodeSys = "DF_AMOUNT", DynamicFieldCode = "SO_TIEN",
                DynamicFieldName = "Số tiền đề xuất (VNĐ)", DataType = "NUMBER", ControlType = "TEXTBOX", FlagNotNull = "1", FlagActive = "1",
                LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
            db.TplSignFlows.Add(new TplSignFlow
            {
                TplCodeSys = "TPL20260001", Idx = 1, OrgID = orgStr, ApprovalType = "SEQUENTIAL", ApproveType = "ALL",
                WorkFlowDesc = "Trưởng bộ phận phê duyệt", mat_ApprovalTypeName = "Duyệt tuần tự", ValidDate = "2026-12-31",
                LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
            db.TplSignFlowUsers.Add(new TplSignFlowUser
            {
                TplCodeSys = "TPL20260001", Idx = 1, UserCode = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }
        if (!await db.ApprvApprovals.AnyAsync())
        {
            db.ApprvApprovals.Add(new ApprvApproval
            {
                ApprvCodeSys = "APV20260001", NetworkID = netId, OrgID = orgStr, ApprvCode = "TT-2026-0001",
                TplCodeSys = "TPL20260001", ApprvName = "Tờ trình mua máy quét mã vạch Zebra TC21",
                ApprvDesc = "Trang bị 5 máy quét cho kho Hà Nội", ApprvStatus = "PENDING",
                mtpl_TplName = "Đề xuất mua sắm thiết bị", mtpl_CatTplType = "FINANCE", mtpl_FlagAttachFile = "1", mtpl_FlagSignFlowIdx = "1",
                CreateDTimeUTC = nowUtc, CreateBy = "kien", LUDTimeUTC = nowUtc, LUBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.ApprvApprovalDynamicFields.Add(new ApprvApprovalDynamicField
            {
                ApprvCodeSys = "APV20260001", TplCodeSys = "TPL20260001", DynamicFieldCodeSys = "DF_AMOUNT",
                NetworkID = netId, OrgID = orgStr, DynamicFieldValue = "25000000", ApprvStatusDF = "PENDING",
                tdf_DynamicFieldCode = "SO_TIEN", tdf_DynamicFieldName = "Số tiền đề xuất (VNĐ)", tdf_DataType = "NUMBER",
                LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.ApprvApprovalWorkFlows.Add(new ApprvApprovalWorkFlow
            {
                ApprvCodeSys = "APV20260001", TplCodeSys = "TPL20260001", Idx = 1, NetworkID = netId, OrgID = orgStr,
                ApprovalType = "SEQUENTIAL", ApprvStatusWF = "PENDING", twf_ApproveType = "ALL", twf_WorkFlowDesc = "Trưởng bộ phận phê duyệt",
                LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.ApprvApprovalWorkFlowUsers.Add(new ApprvApprovalWorkFlowUser
            {
                ApprvCodeSys = "APV20260001", TplCodeSys = "TPL20260001", Idx = 1, UserCodeInit = "kien", UserCodeActual = "kien",
                NetworkID = netId, OrgID = orgStr, ApprvStatusWFUser = "PENDING", twf_ApprovalType = "SEQUENTIAL", twf_ApproveType = "ALL",
                LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }

        // --- Wave 4: SysUser / SysModules / RptSvSysUser seed ---
        if (!await db.SysUserInGroups.AnyAsync())
        {
            db.SysUserInGroups.Add(new SysUserInGroup
            {
                GroupCode = "GRP_ADMIN", UserCode = "kien", MST = "0101234567", su_UserCode = "kien", su_UserName = "Kien Nguyen",
                LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }
        if (!await db.SysSolutions.AnyAsync())
        {
            db.SysSolutions.Add(new SysSolution { SolutionCode = "QINVOICE", SolutionName = "Hóa đơn điện tử Qinvoice", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
        }
        if (!await db.SysObjects.AnyAsync())
        {
            db.SysObjects.AddRange(
                new SysObject { ObjectCode = "MNU_QCONTRACT", ObjectName = "Quản lý hợp đồng QContract", ServiceCode = "QCONTRACT", ObjectType = "MENU", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new SysObject { ObjectCode = "MNU_QINVOICE", ObjectName = "Quản lý hóa đơn Qinvoice", ServiceCode = "QINVOICE", ObjectType = "MENU", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }
        if (!await db.SysObjectInModules.AnyAsync())
        {
            db.SysObjectInModules.Add(new SysObjectInModules { ModuleCode = "MOD_INV_CORE", ObjectCode = "MNU_QINVOICE", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
        }
        if (!await db.SysModules.AnyAsync())
        {
            db.SysModules.AddRange(
                new SysModules
                {
                    ModuleCode = "MOD_INV_CORE", NetworkID = netId, SolutionCode = "QINVOICE", ModuleName = "Phân hệ Hóa đơn lõi",
                    Description = "Lập, ký, phát hành hóa đơn điện tử", QtyInvoice = 5000, ValCapacity = 10, FlagActive = "1", FlagRptSv = "0",
                    ss_SolutionCode = "QINVOICE", ss_SolutionName = "Hóa đơn điện tử Qinvoice", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new SysModules
                {
                    ModuleCode = "MOD_RPTSV_CORE", NetworkID = netId, SolutionCode = "QINVOICE", ModuleName = "Phân hệ Báo cáo ReportServer",
                    Description = "Tổng hợp báo cáo hóa đơn và người dùng", QtyInvoice = 0, ValCapacity = 5, FlagActive = "1", FlagRptSv = "1",
                    ss_SolutionCode = "QINVOICE", ss_SolutionName = "Hóa đơn điện tử Qinvoice", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                }
            );
        }
        if (!await db.RptSvSysUsers.AnyAsync())
        {
            db.RptSvSysUsers.Add(new RptSvSysUser
            {
                UserCode = "rptadmin", NetworkID = netId, DLCode = "DL001", UserName = "Quản trị ReportServer",
                UserPassword = TenantContext.SeedKey("123"), PhoneNo = "0901234567", UserID = "rptadmin", md_DLBUCode = "DL001", md_DLBUPattern = "DL001/",
                FlagSysAdmin = "1", FlagRanking = "1", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
            db.RptSvSysGroups.Add(new RptSvSysGroup { GroupCode = "RPT_ADMIN", GroupName = "Nhóm quản trị ReportServer", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
            db.RptSvSysUserInGroups.Add(new RptSvSysUserInGroup { GroupCode = "RPT_ADMIN", UserCode = "rptadmin", su_UserCode = "rptadmin", su_UserName = "Quản trị ReportServer", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
            db.RptSvSysAccesses.Add(new RptSvSysAccess { GroupCode = "RPT_ADMIN", ObjectCode = "RPT_SUMMARY_01", so_ObjectCode = "RPT_SUMMARY_01", so_ObjectName = "Báo cáo tổng hợp user", so_ServiceCode = "RPTSV", so_FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
        }

        // --- Wave 5: ETemNN, GatewayCore, InBrandApp, InternalNews, InvoiceTempGroup, InvoiceTempInvoice ---
        if (!await db.MstCTEs.AnyAsync())
        {
            db.MstCTEs.AddRange(
                new MstCTE { CTECode = "CTE_PLANTING", NetworkID = netId, CTEDesc = "Gieo trồng & chăm sóc vùng nguyên liệu", TplNWType = "FARM", FlagActive = "1", ELTSCTEId = "elts-cte-planting", TableName = "Mst_CTE", LogLUDTime = nowUtc, LogLUBy = "SYSTEM" },
                new MstCTE { CTECode = "CTE_HARVEST", NetworkID = netId, CTEDesc = "Thu hoạch & đóng gói lô sản phẩm", TplNWType = "FARM", FlagActive = "1", ELTSCTEId = "elts-cte-harvest", TableName = "Mst_CTE", LogLUDTime = nowUtc, LogLUBy = "SYSTEM" }
            );
        }
        if (!await db.MstKDEs.AnyAsync())
        {
            db.MstKDEs.AddRange(
                new MstKDE { KDECode = "KDE_LOT_NO", NetworkID = netId, KDEDesc = "Mã lô sản xuất", DataType = "TEXT", FlagList = "0", FlagQuery = "1", FlagActive = "1", ELTSKDEId = "elts-kde-lot", TableName = "Mst_KDE", LogLUDTime = nowUtc, LogLUBy = "SYSTEM" },
                new MstKDE { KDECode = "KDE_FARM_CODE", NetworkID = netId, KDEDesc = "Mã nông trại / vùng trồng", DataType = "LIST", RefNoList = "FARM_HN01,FARM_DL02", FlagList = "1", FlagQuery = "1", FlagActive = "1", ELTSKDEId = "elts-kde-farm", TableName = "Mst_KDE", LogLUDTime = nowUtc, LogLUBy = "SYSTEM" }
            );
        }
        if (!await db.CteKdes.AnyAsync())
        {
            db.CteKdes.AddRange(
                new CteKde { CTECode = "CTE_PLANTING", KDECode = "KDE_LOT_NO", NetworkID = netId, TplNWType = "FARM", FlagOSOrgView = "1", FlagKey = "1", FlagActive = "1", ELTSCTEKDEId = "elts-ck-1", KDEDesc = "Mã lô sản xuất", mkde_DataType = "TEXT", LogLUDTime = nowUtc, LogLUBy = "SYSTEM" },
                new CteKde { CTECode = "CTE_PLANTING", KDECode = "KDE_FARM_CODE", NetworkID = netId, TplNWType = "FARM", FlagOSOrgView = "1", FlagKey = "0", FlagActive = "1", ELTSCTEKDEId = "elts-ck-2", KDEDesc = "Mã nông trại / vùng trồng", mkde_DataType = "LIST", mkde_RefNoList = "FARM_HN01,FARM_DL02", mkde_FlagList = "1", LogLUDTime = nowUtc, LogLUBy = "SYSTEM" }
            );
        }
        if (!await db.MstFarms.AnyAsync())
        {
            db.MstFarms.AddRange(
                new MstFarm { FarmCode = "FARM_HN01", NetworkID = netId, FarmName = "Nông trại hữu cơ Ba Vì", FlagActive = "1", LogLUDTime = nowUtc, LogLUBy = "SYSTEM" },
                new MstFarm { FarmCode = "FARM_DL02", NetworkID = netId, FarmName = "Vùng trồng VietGAP Đà Lạt", FlagActive = "1", LogLUDTime = nowUtc, LogLUBy = "SYSTEM" }
            );
        }
        if (!await db.MstMasterDatas.AnyAsync())
        {
            db.MstMasterDatas.Add(new MstMasterData { MDCode = "MD_UNIT_KG", NetworkID = netId, TableName = "Mst_Unit", FlagActive = "1", LogLUDTime = nowUtc, LogLUBy = "SYSTEM" });
        }
        if (!await db.MstGLNs.AnyAsync())
        {
            db.MstGLNs.Add(new MstGLN { GLNCode = "8930000001001", GLNName = "Trung tâm đóng gói VinaCore Hà Nội", GPSLat = "21.0285", GPSLong = "105.8542", FlagActive = "1", ELTSGLNId = "elts-gln-1001", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
        }
        if (!await db.MstOrgIDMapGLNs.AnyAsync())
        {
            db.MstOrgIDMapGLNs.Add(new MstOrgIDMapGLN { OrgID = orgStr, GLNCode = "8930000001001", mg_GLNCode = "8930000001001", mg_GLNName = "Trung tâm đóng gói VinaCore Hà Nội", mg_GPSLat = "21.0285", mg_GPSLong = "105.8542", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
        }
        if (!await db.EventEvents.AnyAsync())
        {
            db.EventEvents.Add(new EventEvent
            {
                EventNo = "EVT20260001", NetworkID = netId, OrgID = orgStr, CTECode = "CTE_PLANTING",
                GLNOrgCode = "8930000001001", GLNOrgName = "Trung tâm đóng gói VinaCore Hà Nội", GPSLat = "21.0285", GPSLong = "105.8542",
                EventStatus = "ACTIVE", ELTSEventId = "elts-evt-20260001", CTEDesc = "Gieo trồng & chăm sóc vùng nguyên liệu", OrgName = "Demo Gate", NetworkName = "DEMO",
                BlockChainKeyEventIdCurr = "BC_KEY_20260001", CreateDTimeUTC = nowUtc, CreateBy = "kien", LUDTimeUTC = nowUtc, LUBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.EventEventSpecs.AddRange(
                new EventEventSpec { EventNo = "EVT20260001", CTECode = "CTE_PLANTING", KDECode = "KDE_LOT_NO", NetworkID = netId, KDEValue = "LOT-2026-A01", KDEValueKeys = "LOT-2026-A01", EventStatusSpec = "ACTIVE", ELTSEventId = "elts-evt-20260001", ELTSEventSpecId = "elts-spec-1", KDEDesc = "Mã lô sản xuất", FlagOSOrgView = "1", FlagQuery = "1", ctekde_FlagKey = "1", BlockChainKeyEventIdCurr = "BC_KEY_20260001", LogLUDTimeUTC = nowUtc, LogLUBy = "kien" },
                new EventEventSpec { EventNo = "EVT20260001", CTECode = "CTE_PLANTING", KDECode = "KDE_FARM_CODE", NetworkID = netId, KDEValue = "FARM_HN01", KDEValueKeys = "FARM_HN01", EventStatusSpec = "ACTIVE", ELTSEventId = "elts-evt-20260001", ELTSEventSpecId = "elts-spec-2", KDEDesc = "Mã nông trại / vùng trồng", FlagOSOrgView = "1", FlagQuery = "1", ctekde_FlagKey = "0", BlockChainKeyEventIdCurr = "BC_KEY_20260001", LogLUDTimeUTC = nowUtc, LogLUBy = "kien" }
            );
            db.BlEventLogs.Add(new BlEventLog { key = "BC_KEY_20260001", value = "{\"EventNo\":\"EVT20260001\",\"CTECode\":\"CTE_PLANTING\",\"Lot\":\"LOT-2026-A01\"}", EventNo = "EVT20260001", NetworkID = netId, LogLUDTimeUTC = nowUtc });
        }

        if (!await db.InosUserProfiles.AnyAsync())
        {
            db.InosUserProfiles.Add(new InosUserProfile
            {
                InosUserId = "INOS-1001", UserCode = "kien", Email = "kien@vinacore.vn", Name = "Kien Nguyen", Phone = "0901234567",
                Language = "vi", TimeZone = 7, Password = TenantContext.SeedKey("123"), VerificationCode = "", RefreshToken = TenantContext.SeedKey("rt_demo_kien"), AccessToken = TenantContext.SeedKey("gk_demo_mobile"),
                OrgID = orgStr, NetworkID = netId, FlagActive = "1", FlagDeleted = "0", CreateDTimeUTC = nowUtc, LogLUDTimeUTC = nowUtc
            });
            db.InosFirebaseAccounts.Add(new InosFirebaseAccount { UserCode = "kien", SolutionCode = "INBRAND", FbKey = "fcm_demo_kien_001", FlagActive = "1", OrgID = orgStr, NetworkID = netId, LogLUDTimeUTC = nowUtc });
        }
        if (!await db.MstUserBlackLists.AnyAsync())
        {
            db.MstUserBlackLists.Add(new MstUserBlackList { UserCode = "spam_bot_01", NetworkID = netId, ProviderCode = "LOCAL", UserName = "Blocked Bot", PhoneNo = "0999000000", EMail = "blocked@example.com", UUID = "uuid-blk-01", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
        }

        if (!await db.OrdOrderSOEndUsers.AnyAsync())
        {
            db.OrdOrderSOEndUsers.Add(new OrdOrderSOEndUser
            {
                OrderSOEUNoSys = "SOEU20260001", NetworkID = netId, OrgID = orgStr, UserCodeOwner = "kien",
                OrderStatus = "PENDING", DeliverStatus = "PENDING", InvoiceStatus = "NONE",
                Remark = "Đơn hàng EndUser InBrandApp demo", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }

        if (!await db.MstCategoryNewss.AnyAsync())
        {
            db.MstCategoryNewss.AddRange(
                new MstCategoryNews { CategoryCode = "THONG_BAO", NetworkID = netId, OrgID = orgStr, CategoryName = "Thông báo nội bộ", CategoryDesc = "Các thông báo chung toàn công ty", FlagActive = "1", CreateDTimeUTC = nowUtc, CreateBy = "kien", LUDTimeUTC = nowUtc, LUBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien" },
                new MstCategoryNews { CategoryCode = "SAN_PHAM", NetworkID = netId, OrgID = orgStr, CategoryName = "Tin sản phẩm mới", CategoryDesc = "Cập nhật tính năng MobileGate & Qinvoice", FlagActive = "1", CreateDTimeUTC = nowUtc, CreateBy = "kien", LUDTimeUTC = nowUtc, LUBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien" }
            );
            db.MstInternalNewss.Add(new MstInternalNews
            {
                InternalNewsCode = "NEWS20260001", NetworkID = netId, OrgID = orgStr, CategoryCode = "THONG_BAO",
                NewsTitle = "Ra mắt cổng hóa đơn điện tử TT78 & Truy xuất nguồn gốc eTemNN", PublishDTime = nowUtc,
                NewsDesc = "Triển khai đồng bộ MobileGate V10 trên toàn hệ thống", NewsContent = "<p>Hệ thống đã sẵn sàng phục vụ phát hành hóa đơn và sự kiện CTE/KDE.</p>",
                NewsRecipientType = "ALL", NewsStatus = "PUBLISHED", ViewStatus = "PUBLIC", UserName = "Kien Nguyen", mcn_CategoryName = "Thông báo nội bộ",
                CreateDTimeUTC = nowUtc, CreateBy = "kien", LUDTimeUTC = nowUtc, LUBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.MapUserInNewss.Add(new MapUserInNews { InternalNewsCode = "NEWS20260001", UserID = "kien", NetworkID = netId, OrgID = orgStr, LogLUDTimeUTC = nowUtc, LogLUBy = "kien" });
            db.NewsAttachFiles.Add(new NewsAttachFile { AttachFileCode = "ATT001", Idx = 1, NetworkID = netId, OrgID = orgStr, InternalNewsCode = "NEWS20260001", AttachFileName = "huong_dan_tt78.pdf", AttachFilePath = "/files/huong_dan_tt78.pdf", AttachFileType = "application/pdf", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "kien" });
        }

        if (!await db.InvoiceTempGroups.AnyAsync())
        {
            db.InvoiceTempGroups.Add(new InvoiceTempGroup
            {
                InvoiceTGroupCode = "TG_01GTKT_TT78", MST = "0101234567", VATType = "MULTI",
                InvoiceTGroupName = "Nhóm mẫu Hóa đơn GTGT chuẩn TT78", Spec_Prd_Type = "GOODS", FlagActive = "1", TTType = "TT78"
            });
            db.InvoiceTempGroupFields.Add(new InvoiceTempGroupField
            {
                InvoiceTGroupCode = "TG_01GTKT_TT78", DBFieldName = "InvoiceCF1", NetworkID = netId, TCFType = "INVOICE",
                FlagActive = "1", DBPhysicalType = "NVARCHAR", icf_InvoiceCustomFieldCode = "CF_ORDER_NO", icf_InvoiceCustomFieldName = "Số đơn hàng", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }
        if (!await db.InvoiceTempInvoices.AnyAsync())
        {
            db.InvoiceTempInvoices.Add(new InvoiceTempInvoice
            {
                TInvoiceCode = "TPL_INV_2026_01", NetworkID = netId, MST = "0101234567", PaymentMethodCode = "TM/CK",
                InvoiceType = "01GTKT", TInvoiceName = "Mẫu Hóa đơn GTGT C26TAA", FormNo = "1", Sign = "C26TAA",
                EffDateStart = "2026-01-01", EffDateEnd = "2026-12-31", NNTName = "Công ty TNHH VinaCore", NNTAddress = "Hà Nội",
                InvoiceTGroupCode = "TG_01GTKT_TT78", StartInvoiceNo = 1, EndInvoiceNo = 1000, QtyUsed = 120, QtyCancel = 2,
                TInvoiceStatus = "ISSUED", FlagActive = "1", mit_InvoiceType = "01GTKT", mit_InvoiceTypeName = "Hóa đơn giá trị gia tăng",
                itg_InvoiceTGroupCode = "TG_01GTKT_TT78", itg_InvoiceTGroupName = "Nhóm mẫu Hóa đơn GTGT chuẩn TT78", itg_TTType = "TT78",
                CreateDTimeUTC = nowUtc, CreateBy = "kien", IssuedDTimeUTC = nowUtc, Issuedby = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.InvoiceTempCustomFields.Add(new InvoiceTempCustomField
            {
                TInvoiceCode = "TPL_INV_2026_01", DBFieldName = "InvoiceCF1", NetworkID = netId, TCFType = "INVOICE",
                DisplayName = "Mã đơn đặt hàng", FlagActive = "1", DBPhysicalType = "NVARCHAR", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        // Wave 6 seeds (idempotent)
        if (!await db.InvoiceLicenseCreHists.AnyAsync())
        {
            db.InvoiceLicenseCreHists.Add(new InvoiceLicenseCreHist
            {
                OrgID = orgStr, PackageId = "PKG_QINV_1000", LicStatus = "ACTIVE",
                StartDate = "2026-01-01", EndDate = "2027-01-01", osip_PackageId = "PKG_QINV_1000",
                osip_PackageName = "Gói 1.000 Hóa đơn Qinvoice", osip_Price = 1500000,
                osip_Subscription = "YEARLY", ModuleQtyInvoice = 1000
            });
        }

        if (!await db.InvoiceCustomFields.AnyAsync())
        {
            db.InvoiceCustomFields.AddRange(
                new InvoiceCustomField { InvoiceCustomFieldCode = "InvoiceCF1", OrgID = orgStr, NetworkID = netId, InvoiceCustomFieldName = "Số đơn đặt hàng", DBPhysicalType = "NVARCHAR", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new InvoiceCustomField { InvoiceCustomFieldCode = "InvoiceCF2", OrgID = orgStr, NetworkID = netId, InvoiceCustomFieldName = "Mã hợp đồng", DBPhysicalType = "NVARCHAR", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }

        if (!await db.InvoiceDtlCustomFields.AnyAsync())
        {
            db.InvoiceDtlCustomFields.AddRange(
                new InvoiceDtlCustomField { InvoiceDtlCustomFieldCode = "InvoiceDCF1", OrgID = orgStr, NetworkID = netId, InvoiceDtlCustomFieldName = "Số lô sản xuất", DBPhysicalType = "NVARCHAR", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new InvoiceDtlCustomField { InvoiceDtlCustomFieldCode = "InvoiceDCF2", OrgID = orgStr, NetworkID = netId, InvoiceDtlCustomFieldName = "Hạn sử dụng", DBPhysicalType = "NVARCHAR", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }

        if (!await db.MapDealerDiscounts.AnyAsync())
        {
            db.MapDealerDiscounts.Add(new MapDealerDiscount { DLCode = "DL_HN_01", DiscountCode = "KM_DEALER_10", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
        }

        if (!await db.MstSvInosUsers.AnyAsync())
        {
            db.MstSvInosUsers.Add(new MstSvInosUser
            {
                MST = "0101234567", Email = "kien@vinacore.vn", Name = "Kien Nguyen", Password = "hashed_demo_secret",
                Language = "vi", TimeZone = "7", UUID = "uuid-inos-kien-01", InosUserId = "INOS_U_001",
                FlagEmailActivate = "1", FlagAdmin = "1", FlagEmailSend = "1", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        if (!await db.MstSvInosOrgs.AnyAsync())
        {
            db.MstSvInosOrgs.Add(new MstSvInosOrg
            {
                MST = "0101234567", InosOrgId = orgStr, ParentId = "0", Name = "Công ty TNHH VinaCore",
                BizType = "DOANH_NGHIEP", BizField = "CNTT", OrgSize = "MEDIUM", ContactName = "Kien Nguyen",
                Email = "contact@vinacore.vn", PhoneNo = "02437778888", Description = "Tổ chức gốc MobileGate",
                Enable = "1", CurrentUserRole = "OWNER", FlagActive = "1", OrderId = "ORD_INOS_001",
                imbt_BizType = "DOANH_NGHIEP", imbt_BizTypeName = "Doanh nghiệp tư nhân",
                imbf_BizFieldCode = "CNTT", imbf_BizFieldName = "Công nghệ thông tin",
                imbs_BizSizeCode = "MEDIUM", imbs_BizSizeName = "Vừa (50-200 NV)", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        if (!await db.MstSvOrgInNetworks.AnyAsync())
        {
            db.MstSvOrgInNetworks.Add(new MstSvOrgInNetwork
            {
                NetworkID = netId, OrgID = orgStr, MST = "0101234567", OrgIDSln = "SLN_" + orgStr, OrgParent = "0",
                FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        if (!await db.MapNetworkSysOutSides.AnyAsync())
        {
            db.MapNetworkSysOutSides.AddRange(
                new MapNetworkSysOutSide { NetworkID = netId, SysOSCode = "LQDMS" },
                new MapNetworkSysOutSide { NetworkID = netId, SysOSCode = "QINVOICE" }
            );
        }

        if (!await db.PrdBOMs.AnyAsync())
        {
            db.PrdBOMs.Add(new PrdBOM
            {
                OrgID = orgStr, ProductCode = "SP_001", NetworkID = netId, OrgIDParent = orgStr, ProductCodeParent = "COMBO_001",
                Qty = 2, FlagActive = "1", mp_ProductCode = "SP_001", mp_ProductName = "Sản phẩm Demo 01",
                mp_UPBuy = 80000, mp_UPSell = 120000, mp_UnitCode = "CAI", mp_ProductCodeUser = "SP001", mp_ProductCodeBase = "SP_001", mp_ValConvert = 1,
                LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
            db.PrdAttributes.Add(new PrdAttribute { OrgID = orgStr, ProductCode = "SP_001", AttributeCode = "COLOR", NetworkID = netId, AttributeValue = "Xanh lục", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
            db.MstProductImages.Add(new MstProductImage { AutoID = 1, Idx = 1, OrgID = orgStr, ProductCode = "SP_001", NetworkID = netId, ProductImagePath = "/images/sp001.png", ProductImageName = "sp001.png", FlagPrimaryImage = "1", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
            db.MstProductFiles.Add(new MstProductFile { AutoID = 1, Idx = 1, OrgID = orgStr, ProductCode = "SP_001", NetworkID = netId, ProductFilePath = "/files/sp001_spec.pdf", ProductFileName = "sp001_spec.pdf", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
        }

        if (!await db.MstAreas.AnyAsync())
        {
            db.MstAreas.Add(new MstArea { OrgID = orgStr, AreaCode = "MB", NetworkID = netId, AreaLevel = "1", AreaName = "Miền Bắc", AreaDesc = "Khu vực phía Bắc", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
            db.MstProvinces.Add(new MstProvince { ProvinceCode = "01", ProvinceName = "Thành phố Hà Nội", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
            db.MstDistricts.Add(new MstDistrict { DistrictCode = "001", ProvinceCode = "01", DistrictName = "Quận Ba Đình", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
            db.MstWards.Add(new MstWard { WardCode = "00001", NetworkID = netId, ProvinceCode = "01", DistrictCode = "001", WardName = "Phường Phúc Xá", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
            db.MstCustomerTypes.Add(new MstCustomerType { CustomerType = "DOANH_NGHIEP", NetworkID = netId, CustomerTypeName = "Doanh nghiệp", FlagActive = "1", SolutionCode = "LQDMS", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
            db.MstCustomerGroups.Add(new MstCustomerGroup { OrgID = orgStr, CustomerGrpCode = "VIP", NetworkID = netId, CustomerGrpLevel = "1", CustomerGrpName = "Khách hàng VIP", FlagActive = "1", SolutionCode = "LQDMS", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
            db.MstCustomerSources.Add(new MstCustomerSource { OrgID = orgStr, CustomerSourceCode = "DIRECT", NetworkID = netId, CustomerSourceLevel = "1", CustomerSourceName = "Kênh trực tiếp", FlagActive = "1", SolutionCode = "LQDMS", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
            db.MstGovIDTypes.Add(new MstGovIDType { GovIDType = "CCCD", NetworkID = netId, GovIDTypeName = "Căn cước công dân", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
            db.MstGovTaxIDs.Add(new MstGovTaxID { GovTaxID = "10100", NetworkID = netId, ProvinceCode = "01", DistrictCode = "001", GovTaxIDLevel = "1", GovTaxName = "Chi cục Thuế Ba Đình", Level = "1", Address = "Hà Nội", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
            db.InosMstBizFields.Add(new InosMstBizField { BizFieldCode = "CNTT", NetworkID = netId, BizFieldName = "Công nghệ thông tin", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" });
        }

        if (!await db.MstPartners.AnyAsync())
        {
            db.MstPartners.Add(new MstPartner
            {
                OrgID = orgStr, CustomerCodeSys = "PTN_001", NetworkID = netId, CustomerCode = "DL_HN_01",
                CustomerName = "Đại lý Hà Nội 01", AreaCode = "MB", CustomerMobilePhone = "0901234567",
                ContactEmail = "partner01@vinacore.vn", CustomerAddress = "Hà Nội", MST = "0109998887",
                PartnerLevel = "1", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        if (!await db.MstCommissionPolicies.AnyAsync())
        {
            db.MstCommissionPolicies.Add(new MstCommissionPolicy
            {
                CmsPolicyCodeSys = "CMS_POL_001", NetworkID = netId, OrgID = orgStr, CustomerCodeSys = "PTN_001",
                CmsPolicyType = "PERCENT", CmsPolicyName = "Hoa hồng đại lý cấp 1 (10%)", EffDTimeStart = "2026-01-01", EffDTimeEnd = "2026-12-31",
                CmsPolicyStatus = "APPROVE", cpot_OrderType = "SR", cpt_CmsPolicyTypeName = "Theo tỷ lệ %",
                ct_CustomerCode = "DL_HN_01", ct_CustomerName = "Đại lý Hà Nội 01", CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.MstCommissionPolicyDtls.Add(new MstCommissionPolicyDtl
            {
                CmsPolicyCodeSys = "CMS_POL_001", OrgID = orgStr, ProductCode = "SP_001", CommissionRate = 10,
                FlagActive = "1", prd_ProductCodeUser = "SP001", prd_ProductName = "Sản phẩm Demo 01", cmot_OrderType = "SR", mot_OrderTypeName = "Đơn bán lẻ",
                LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }

        if (!await db.OrdOrderPDs.AnyAsync())
        {
            db.OrdOrderPDs.Add(new OrdOrderPD
            {
                OrderPDNoSys = "PD20260001", NetworkID = netId, OrgID = orgStr, OrderType = "PD", OrderPDNo = "PD-001",
                CustomerCodeSys = "PTN_001", CustomerCode = "DL_HN_01", CustomerName = "Đại lý Hà Nội 01",
                OrderStatus = "APPROVE", CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.OrdOrderPDDtls.Add(new OrdOrderPDDtl
            {
                OrderPDNoSys = "PD20260001", OrgID = orgStr, ProductCode = "SP_001", CustomerCodeSys = "PTN_001",
                NetworkID = netId, PlanQty = 1000, PrintedQty = 600, PlanRemainQty = 400, PGInvInQty = 500, PGInvInRemainQty = 500,
                pd_ProductName = "Sản phẩm Demo 01", pd_ProductCodeUser = "SP001", mc_CustomerCode = "DL_HN_01", mc_CustomerName = "Đại lý Hà Nội 01",
                LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }

        if (!await db.CmsCommissionPmts.AnyAsync())
        {
            db.CmsCommissionPmts.Add(new CmsCommissionPmt
            {
                CmsPmtNoSys = "CMSPMT20260001", NetworkID = netId, OrgID = orgStr, CmsPmtNo = "CP-001",
                CmsPmtName = "Chi trả hoa hồng tháng 01", CmsPolicyType = "PERCENT", TotalValPmt = 5000000,
                CurrencyCode = "VND", ExchangeRate = 1, CmsPmtStatus = "APPROVE", cmspt_CmsPolicyTypeName = "Theo tỷ lệ %",
                CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.CmsCommissionPmtDtls.Add(new CmsCommissionPmtDtl
            {
                CmsPmtNoSys = "CMSPMT20260001", OrgID = orgStr, CustomerCodeSys = "PTN_001", ValPmt = 5000000,
                CurrencyCode = "VND", ExchangeRate = 1, FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }

        if (!await db.CmsDebtPmts.AnyAsync())
        {
            db.CmsDebtPmts.Add(new CmsDebtPmt
            {
                DebtPmtNoSys = "DEBTPMT20260001", NetworkID = netId, OrgID = orgStr, DebtPmtNo = "DP-001",
                DebtPmtName = "Thanh toán công nợ đợt 1", CmsPolicyType = "PERCENT", TotalValPmt = 12000000,
                CurrencyCode = "VND", ExchangeRate = 1, DebtPmtStatus = "PAID", cmspt_CmsPolicyTypeName = "Công nợ đối tác",
                CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.CmsDebtPmtDtls.Add(new CmsDebtPmtDtl
            {
                DebtPmtNoSys = "DEBTPMT20260001", OrgID = orgStr, CustomerCodeSys = "PTN_001", ValPmt = 12000000,
                CurrencyCode = "VND", ExchangeRate = 1, FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }

        if (!await db.RptDebtSumOfPartners.AnyAsync())
        {
            db.RptDebtSumOfPartners.Add(new RptDebtSumOfPartner { CustomerCodeSys = "PTN_001", CustomerCode = "DL_HN_01", CustomerName = "Đại lý Hà Nội 01", OrgID = orgStr, ValOpeningStock = 20000000, ValIncurred = 15000000, Paymented = 12000000, ValClosingStock = 23000000 });
            db.RptDebtSumOfLQs.Add(new RptDebtSumOfLQ { CustomerCodeSys = "PTN_001", CustomerCode = "DL_HN_01", CustomerName = "Đại lý Hà Nội 01", OrgID = orgStr, ValOpeningStock = 10000000, ValIncurred = 8000000, Paymented = 5000000, ValClosingStock = 13000000 });
        }

        if (!await db.MstCustomerPotentials.AnyAsync())
        {
            db.MstCustomerPotentials.Add(new MstCustomerPotential
            {
                DealCode = "DEAL20260001", OrgID = orgStr, UserCodeOwner = "kien", CustomerCodeSys = "CUST_001",
                ValContractExpect = 50000000, DealStatus = "PENDING", Remark = "Cơ hội triển khai Qinvoice 2026",
                mc_CustomerName = "Khách hàng Demo 01", mc_CustomerCode = "KH001", su_UserName = "Kien Nguyen",
                PartnerName = "Đại lý Hà Nội 01", su_CustomerCodeSys = "PTN_001", su_OrgID = orgStr, mc_MST = "0101234567",
                CreateDTimeUTC = nowUtc, CreateBy = "kien", LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
            db.MstCustomerPotentialDtls.Add(new MstCustomerPotentialDtl
            {
                DealCode = "DEAL20260001", Idx = 1, OrgID = orgStr, ProductCode = "SP_001", ProductName = "Sản phẩm Demo 01",
                LogLUDTimeUTC = nowUtc, LogLUBy = "kien"
            });
        }

        // Wave 7 seeds (idempotent)
        if (!await db.MstColumnConfigs.AnyAsync())
        {
            db.MstColumnConfigs.AddRange(
                new MstColumnConfig { AutoId = 1, TableName = "Mst_Product", ColumnName = "ProductCode", ColumnFormat = "UPPER", ColumnDesc = "Mã hàng hóa chuẩn", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstColumnConfig { AutoId = 2, TableName = "Invoice_Invoice", ColumnName = "TotalValPmt", ColumnFormat = "#,##0", ColumnDesc = "Tổng tiền thanh toán", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }

        if (!await db.MstCountries.AnyAsync())
        {
            db.MstCountries.AddRange(
                new MstCountry { CountryCode = "VN", NetworkID = netId, CountryName = "Việt Nam", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCountry { CountryCode = "JP", NetworkID = netId, CountryName = "Nhật Bản", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCountry { CountryCode = "KR", NetworkID = netId, CountryName = "Hàn Quốc", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }

        if (!await db.EmailBatchSendEmails.AnyAsync())
        {
            db.EmailBatchSendEmails.Add(new EmailBatchSendEmail
            {
                BatchNo = "EMAIL20260001", NetworkID = netId, ConfigCode = "SMTP_DEFAULT", TEmailCode = "TPL_NOTIFY",
                Subject = "Thông báo phát hành hóa đơn điện tử", BodyText = "Kính gửi Quý khách hàng, hóa đơn đã được phát hành.",
                BodyHTML = "<p>Kính gửi Quý khách hàng, hóa đơn đã được phát hành.</p>",
                CreatedDate = DateTime.UtcNow.ToString("yyyy-MM-dd"), EffectDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                SendBy = "SYSTEM", DealerCode = "ROOT", BatchStatus = "APPROVE", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
            db.EmailBatchSendEmailDtls.Add(new EmailBatchSendEmailDtl
            {
                BatchNo = "EMAIL20260001", RecipientType = "TO", EmailCode = "customer@vinacore.vn", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        if (!await db.MgUploadedFiles.AnyAsync())
        {
            db.MgUploadedFiles.Add(new MgUploadedFile
            {
                FolderUpload = "UploadedFiles", FileName = "huong_dan_mobilegate.pdf",
                RelativePath = "UploadedFiles/2026-01-01/huong_dan_mobilegate.pdf", FileSize = 1024,
                Status = "ACTIVE", OrgID = orgStr, NetworkID = netId, LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        if (!await db.InosNotifications.AnyAsync())
        {
            db.InosNotifications.AddRange(
                new InosNotification
                {
                    NotificationId = 1001, NetworkId = 1001, SolutionCode = "QINVOICE", TypeCode = "INVOICE_ISSUED", SubType = "TT78",
                    UserId = 1001, Detail = "Hóa đơn C26TAA-0000120 đã phát hành thành công", Action = "/InvoiceInvoice",
                    SendUserId = 1, Status = "Unread", EmailStatus = "Sent", FirebaseStatus = "Sent", CreateDTime = DateTime.UtcNow.ToString("dd/MM/yyyy HH:mm"), OrgID = orgStr
                },
                new InosNotification
                {
                    NotificationId = 1002, NetworkId = 1001, SolutionCode = "LQDMS", TypeCode = "ORDER_APPROVED", SubType = "SR",
                    UserId = 1001, Detail = "Đơn hàng SR20260001 đã được phê duyệt", Action = "/LQDMS",
                    SendUserId = 1, Status = "Read", EmailStatus = "None", FirebaseStatus = "Sent", CreateDTime = DateTime.UtcNow.ToString("dd/MM/yyyy HH:mm"), OrgID = orgStr
                }
            );
        }

        if (!await db.InosPermissions.AnyAsync())
        {
            db.InosPermissions.AddRange(
                new InosPermission { Code = "INVOICE_ISSUE", Description = "Phát hành hóa đơn điện tử", Type = "FUNCTION", Role = "Admin", UserId = 1001, OrgID = orgStr, FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new InosPermission { Code = "DMS_ORDER_APPROVE", Description = "Phê duyệt đơn hàng DMS", Type = "FUNCTION", Role = "Admin", UserId = 1001, OrgID = orgStr, FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new InosPermission { Code = "MSG_CHAT_HOST", Description = "Quản trị phòng chat nội bộ", Type = "FUNCTION", Role = "Owner", UserId = 1001, OrgID = orgStr, FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }

        if (!await db.MsgSessions.AnyAsync())
        {
            var hm = DateTime.UtcNow.ToString("HH:mm");
            var ymd = DateTime.UtcNow.ToString("yyyy-MM-dd");
            db.MsgSessions.Add(new MsgSession
            {
                SessionId = 2001, ContactId = 1001, Title = "Nhóm triển khai MobileGate V10",
                Summary = "Chào mừng đến với kênh trao đổi nội bộ", UserListJson = "[1001,1002]",
                Type = "Group", ViewStatus = "Normal", IsHost = true, ReadIdx = 1, UnreadCount = 0,
                LastMessageTime = nowUtc, Time = hm, OrgID = orgStr, CreateDTime = nowUtc, CreateBy = "kien"
            });
            db.MsgMessages.Add(new MsgMessage
            {
                SessionId = 2001, Idx = 1, Detail = "Chào mừng đến với kênh trao đổi nội bộ MobileGate!",
                Activ = "Normal", Status = "Normal", IsPinned = true, UserId = 1001, UserFullName = "Kien Nguyen",
                UserEmail = "kien@vinacore.vn", Date = ymd, Time = hm, CreateDTime = nowUtc, OrgID = orgStr
            });
            db.MsgAttachments.Add(new MsgAttachment
            {
                AttachmentId = "ATT_MSG_001", SessionId = 2001, Url = "/UploadedFiles/msg/spec_v10.pdf",
                FileName = "spec_v10.pdf", Name = "spec_v10.pdf", FileSize = 2048, OrgID = orgStr, CreateDTime = nowUtc, CreateBy = "kien"
            });
        }

        // Wave 8 seeds (idempotent)
        if (!await db.MstDepartments.AnyAsync())
        {
            db.MstDepartments.AddRange(
                new MstDepartment
                {
                    DepartmentCode = "DEPT_ROOT", NetworkID = netId, DepartmentCodeParent = "", DepartmentBUCode = "DEPT_ROOT",
                    DepartmentBUPattern = "DEPT_ROOT%", DepartmentLevel = "1", MST = "0101234567",
                    DepartmentName = "Ban Giám đốc", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new MstDepartment
                {
                    DepartmentCode = "DEPT_IT", NetworkID = netId, DepartmentCodeParent = "DEPT_ROOT", DepartmentBUCode = "DEPT_ROOT.DEPT_IT",
                    DepartmentBUPattern = "DEPT_ROOT.DEPT_IT%", DepartmentLevel = "2", MST = "0101234567",
                    DepartmentName = "Phòng Công nghệ thông tin", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                }
            );
        }

        if (!await db.MstDealers.AnyAsync())
        {
            db.MstDealers.AddRange(
                new MstDealer
                {
                    DLCode = "VN", DLCodeParent = "", NetworkID = netId, DLBUCode = "VN", DLBUPattern = "VN%", DLLevel = "1",
                    ProvinceCode = "01", DLName = "Đại lý Tổng Việt Nam", DLType = "ROOT", DLAddress = "Hà Nội",
                    DLPresentBy = "Nguyễn Văn An", DLGovIDNumber = "001090001234", DLEmail = "root@dealer.vn", DLPhoneNo = "0901000001",
                    FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM", count_MST = 12, mp_ProvinceCode = "01", mp_ProvinceName = "Thành phố Hà Nội"
                },
                new MstDealer
                {
                    DLCode = "DL_HN_01", DLCodeParent = "VN", NetworkID = netId, DLBUCode = "VN.DL_HN_01", DLBUPattern = "VN.DL_HN_01%", DLLevel = "2",
                    ProvinceCode = "01", DLName = "Đại lý Khu vực Hà Nội 01", DLType = "BRANCH", DLAddress = "123 Giải Phóng, Hà Nội",
                    DLPresentBy = "Trần Minh Phát", DLGovIDNumber = "001090005678", DLEmail = "hn01@dealer.vn", DLPhoneNo = "0901234567",
                    FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM", count_MST = 5, mp_ProvinceCode = "01", mp_ProvinceName = "Thành phố Hà Nội"
                }
            );
        }

        if (!await db.MstNNTTypes.AnyAsync())
        {
            db.MstNNTTypes.AddRange(
                new MstNNTType { NNTType = "DN", NNTTypeName = "Doanh nghiệp", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstNNTType { NNTType = "HKD", NNTTypeName = "Hộ kinh doanh cá thể", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }

        if (!await db.MstCustomerNNTTypes.AnyAsync())
        {
            db.MstCustomerNNTTypes.AddRange(
                new MstCustomerNNTType { CustomerNNTType = "B2B", NetworkID = netId, CustomerNNTTypeName = "Khách hàng Doanh nghiệp", Remark = "Xuất hóa đơn VAT B2B", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstCustomerNNTType { CustomerNNTType = "B2C", NetworkID = netId, CustomerNNTTypeName = "Khách hàng Cá nhân", Remark = "Bán lẻ", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }

        if (!await db.MstCustomerNNTs.AnyAsync())
        {
            db.MstCustomerNNTs.Add(new MstCustomerNNT
            {
                CustomerNNTCode = "CUSTNNT_001", MST = "0101234567", NetworkID = netId, AccCenterCode = "ACC_001",
                CustomerNNTName = "Công ty TNHH Thương mại Minh Anh", CustomerNNTType = "B2B",
                CustomerNNTAddress = "Số 10 Nguyễn Chí Thanh, Ba Đình, Hà Nội",
                CustomerNNTEmail = "ketoan@minhanh.vn", CustomerNNTPhone = "02438889999", CustomerNNTFax = "02438889998",
                ContactName = "Lê Thị Lan", ContactPhone = "0912345678", ContactEmail = "lan@minhanh.vn",
                CustomerNNTDOB = "1990-05-15", CustomerMST = "0109876543", ProvinceCode = "01", DistrictCode = "001",
                AccNo = "19020012345678", BankName = "Techcombank", GovIDType = "CCCD", GovID = "001190001122",
                Remark = "Khách hàng VIP HĐĐT", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM",
                mp_ProvinceCode = "01", mp_ProvinceName = "Thành phố Hà Nội", md_DistrictCode = "001", md_DistrictName = "Quận Ba Đình"
            });
        }

        if (!await db.MstPaymentMethods.AnyAsync())
        {
            db.MstPaymentMethods.AddRange(
                new MstPaymentMethods { PaymentMethodCode = "TM", NetworkID = netId, PaymentMethodName = "Tiền mặt", Remark = "Thanh toán tiền mặt", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstPaymentMethods { PaymentMethodCode = "CK", NetworkID = netId, PaymentMethodName = "Chuyển khoản", Remark = "Thanh toán chuyển khoản ngân hàng", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstPaymentMethods { PaymentMethodCode = "TM/CK", NetworkID = netId, PaymentMethodName = "Tiền mặt / Chuyển khoản", Remark = "Linh hoạt tiền mặt hoặc chuyển khoản", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }

        if (!await db.MstVATRates.AnyAsync())
        {
            db.MstVATRates.AddRange(
                new MstVATRate { VATRateCode = "0", NetworkID = netId, VATRate = 0, VATDesc = "Thuế suất 0%", Remark = "Xuất khẩu / hàng hóa 0%", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstVATRate { VATRateCode = "5", NetworkID = netId, VATRate = 5, VATDesc = "Thuế suất 5%", Remark = "Hàng hóa thiết yếu 5%", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstVATRate { VATRateCode = "8", NetworkID = netId, VATRate = 8, VATDesc = "Thuế suất 8%", Remark = "Giảm thuế GTGT 8%", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstVATRate { VATRateCode = "10", NetworkID = netId, VATRate = 10, VATDesc = "Thuế suất 10%", Remark = "Thuế suất phổ thông 10%", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstVATRate { VATRateCode = "KCT", NetworkID = netId, VATRate = -1, VATDesc = "Không chịu thuế", Remark = "Không chịu thuế GTGT", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }

        if (!await db.MstInvoiceNNTTypes.AnyAsync())
        {
            db.MstInvoiceNNTTypes.AddRange(
                new MstInvoiceNNTType { InvoiceNNTTypeCode = "TT78_DN", Desc = "Doanh nghiệp áp dụng Thông tư 78/2021", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstInvoiceNNTType { InvoiceNNTTypeCode = "TT78_HKD", Desc = "Hộ kinh doanh áp dụng Thông tư 78/2021", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstInvoiceNNTType { InvoiceNNTTypeCode = "MTT", Desc = "Hóa đơn khởi tạo từ máy tính tiền", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }

        // Wave 10 seeds (idempotent)
        if (!await db.RptSvSysObjects.AnyAsync())
        {
            db.RptSvSysObjects.AddRange(
                new RptSvSysObject { ObjectCode = "RPT_SUMMARY_01", NetworkID = netId, ObjectName = "Báo cáo tổng hợp người dùng", ServiceCode = "RPTSV", ObjectType = "REPORT", FlagExecModal = "0", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new RptSvSysObject { ObjectCode = "RPT_INVOICE_01", NetworkID = netId, ObjectName = "Báo cáo bảng kê hóa đơn", ServiceCode = "RPTSV", ObjectType = "REPORT", FlagExecModal = "0", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }

        if (!await db.SysUserLicenses.AnyAsync())
        {
            db.SysUserLicenses.Add(new SysUserLicense
            {
                UserCode = "kien", NetworkID = netId, UserPasswordEncode = "", UserPasswordHash = "",
                LastAccessDTimeUTC = nowUtc, LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        if (!await db.SysUserLicenseModules.AnyAsync())
        {
            db.SysUserLicenseModules.Add(new SysUserLicenseModule
            {
                UserCode = "kien", ModuleCode = "MOD_INV_CORE", NetworkID = netId, LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        if (!await db.SysOrgLicenseModules.AnyAsync())
        {
            db.SysOrgLicenseModules.Add(new SysOrgLicenseModule
            {
                OrgID = orgStr, ModuleCode = "MOD_INV_CORE", NetworkID = netId, Qty = 10, LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        if (!await db.MstInvInTypes.AnyAsync())
        {
            db.MstInvInTypes.AddRange(
                new MstInvInType { OrgID = orgStr, InvInType = "IN_BUY", NetworkID = netId, InvInTypeName = "Nhập mua hàng", FlagActive = "1", FlagStatistic = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstInvInType { OrgID = orgStr, InvInType = "IN_PROD", NetworkID = netId, InvInTypeName = "Nhập thành phẩm sản xuất", FlagActive = "1", FlagStatistic = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstInvInType { OrgID = orgStr, InvInType = "IN_RETURN", NetworkID = netId, InvInTypeName = "Nhập hàng trả lại", FlagActive = "1", FlagStatistic = "0", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }

        if (!await db.MQMstNetworks.AnyAsync())
        {
            db.MQMstNetworks.Add(new MQMstNetwork
            {
                NetworkID = netId, MST = "0101234567", OrgID = orgStr, OrgIDSln = "SLN_" + orgStr,
                NetworkName = "Mạng Demo MobileGate",
                WSUrlAddr = "https://miniwms.onrender.com", DBUrlAddr = "sqlite://minigate",
                FlagActive = "0", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        // Wave 11 seeds (idempotent) + backfill cột mới trên MstSvOrgInNetwork
        var missingOrgNetFlags = await db.MstSvOrgInNetworks.Where(x => x.FlagActive == "").ToListAsync();
        foreach (var row in missingOrgNetFlags)
        {
            row.FlagActive = "1";
            if (string.IsNullOrEmpty(row.LogLUDTimeUTC)) row.LogLUDTimeUTC = nowUtc;
            if (string.IsNullOrEmpty(row.LogLUBy)) row.LogLUBy = "SYSTEM";
        }

        if (!await db.InosMstBizSizes.AnyAsync())
        {
            db.InosMstBizSizes.AddRange(
                new InosMstBizSize { BizSizeCode = "MICRO", NetworkID = netId, BizSizeName = "Siêu nhỏ (< 10 lao động)", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new InosMstBizSize { BizSizeCode = "SMALL", NetworkID = netId, BizSizeName = "Nhỏ (10 - 50 lao động)", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new InosMstBizSize { BizSizeCode = "MEDIUM", NetworkID = netId, BizSizeName = "Vừa (50 - 200 lao động)", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new InosMstBizSize { BizSizeCode = "LARGE", NetworkID = netId, BizSizeName = "Lớn (> 200 lao động)", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }

        if (!await db.InosMstBizTypes.AnyAsync())
        {
            db.InosMstBizTypes.AddRange(
                new InosMstBizType { BizType = "TNHH", NetworkID = netId, BizTypeName = "Công ty Trách nhiệm hữu hạn", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new InosMstBizType { BizType = "CP", NetworkID = netId, BizTypeName = "Công ty Cổ phần", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new InosMstBizType { BizType = "DNTN", NetworkID = netId, BizTypeName = "Doanh nghiệp tư nhân", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new InosMstBizType { BizType = "HKD", NetworkID = netId, BizTypeName = "Hộ kinh doanh cá thể", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
        }

        // Wave 12 FINAL seeds (idempotent — 14 bảng mới)
        if (!await db.RptSvRptInvoiceSummary01s.AnyAsync())
        {
            db.RptSvRptInvoiceSummary01s.Add(new RptSvRptInvoiceSummary01
            {
                Month = DateTime.UtcNow.ToString("yyyy-MM"),
                MST = "0101234567",
                FormNo = "1/001",
                Sign = "AA/26E",
                InvoiceType = "01GTKT",
                NNTFullName = "Công ty TNHH Giải pháp Demo",
                NNTAddress = "Số 1 Đại Cồ Việt, Hà Nội",
                StartInvoiceNo = 1,
                EndInvoiceNo = 1000,
                TotalIssued = 1000,
                InvoiceNoFrom = "0000001",
                InvoiceNoTo = "0000015",
                InvoiceTotal = 15,
                TotalUsed = 14,
                TotalDel = 1,
                ListInvoiceNoDel = "0000009",
                LogLUDTimeUTC = nowUtc,
                LogLUBy = "SYSTEM"
            });
        }

        if (!await db.RptSvInosLicOrderCommissions.AnyAsync())
        {
            db.RptSvInosLicOrderCommissions.AddRange(
                new RptSvInosLicOrderCommission
                {
                    OrderId = "ORD_CMS_001",
                    DLCode = "DL_HN_01",
                    MST = "0101234567",
                    InosLicOrderId = "10001",
                    InosLicOrderOrgId = "1001",
                    InosLicOrderOrgName = "Công ty TNHH Giải pháp Demo",
                    InosLicOrderDiscountCode = "SALE10",
                    InosLicOrderDiscountVal = 100000,
                    InosLicOrderTotalCost = 900000,
                    InosLicOrderPrice = 1000000,
                    InosLicOrderPaymentCode = "PAY_001",
                    InosLicOrderPaymentStatusDesc = "Đã thanh toán",
                    InosLicOrderStatus = "10",
                    InosLicPaymentStatuses = "PAID",
                    InosLicOrderCreateDTime = nowUtc,
                    InosLicOrderApproveDTime = nowUtc,
                    InosLicOrderCreateUserId = "kien",
                    InosLicOrderRemark = "Đơn hàng bản quyền năm 2026",
                    InosOrgId = "1001",
                    InosNetworkId = netId,
                    Presenter1 = "REF_01",
                    Presenter2 = "REF_02",
                    Telesale = "TEL_01",
                    Consultants = "CON_01",
                    Implementer = "IMP_01",
                    CommissionPresenter1 = 90000,
                    CommissionPresenter2 = 45000,
                    CommissionTelesale = 50000,
                    CommissionConsultants = 60000,
                    CommissionImplementer = 80000,
                    CreateDTimeUTC = nowUtc,
                    CreateBy = "SYSTEM",
                    ApprDTimeUTC = nowUtc,
                    ApprBy = "SYSTEM",
                    LUDTimeUTC = nowUtc,
                    LUBy = "SYSTEM",
                    CommissionStatus = "APPROVE",
                    Remark = "Đã duyệt hoa hồng mẫu",
                    LogLUDTimeUTC = nowUtc,
                    LogLUBy = "SYSTEM"
                },
                new RptSvInosLicOrderCommission
                {
                    OrderId = "ORD_CMS_002",
                    DLCode = "DL_HN_01",
                    MST = "0101234567",
                    InosLicOrderId = "10002",
                    InosLicOrderOrgId = "1001",
                    InosLicOrderOrgName = "Công ty TNHH Thương mại Minh Anh",
                    InosLicOrderPrice = 500000,
                    InosLicOrderTotalCost = 500000,
                    InosLicOrderStatus = "1",
                    InosLicPaymentStatuses = "PENDING",
                    InosOrgId = "1001",
                    InosNetworkId = netId,
                    Presenter1 = "REF_01",
                    Telesale = "TEL_01",
                    CommissionPresenter1 = 50000,
                    CommissionTelesale = 25000,
                    CreateDTimeUTC = nowUtc,
                    CreateBy = "SYSTEM",
                    LUDTimeUTC = nowUtc,
                    LUBy = "SYSTEM",
                    CommissionStatus = "PENDING",
                    Remark = "Chờ duyệt hoa hồng",
                    LogLUDTimeUTC = nowUtc,
                    LogLUBy = "SYSTEM"
                }
            );
        }

        if (!await db.OSInosPackages.AnyAsync())
        {
            db.OSInosPackages.AddRange(
                new OSInosPackage
                {
                    OrgID = orgStr, Name = "Gói HĐĐT Cơ bản 500", LicenseType = "1", Subscription = "2",
                    Price = 500000, Description = "Gói 500 hóa đơn điện tử/năm", Detail = "Bao gồm ký số và truyền nhận TCT",
                    FlagActive = "1", IsDiscountable = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                },
                new OSInosPackage
                {
                    OrgID = orgStr, Name = "Gói HĐĐT Chuyên nghiệp 2000", LicenseType = "1", Subscription = "2",
                    Price = 1500000, Description = "Gói 2000 hóa đơn điện tử/năm", Detail = "Hỗ trợ đa chi nhánh & tích hợp ERP",
                    FlagActive = "1", IsDiscountable = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.OSInosOrgs.AnyAsync())
        {
            db.OSInosOrgs.Add(new OSInosOrg
            {
                ParentId = "0", Name = "Công ty TNHH Giải pháp Demo", BizType = "TNHH", BizField = "CNTT", OrgSize = "MEDIUM",
                ContactName = "Nguyễn Văn Kiên", Email = "kien@vinacore.vn", PhoneNo = "0901234567",
                Description = "Tổ chức gốc Inos Demo", Enable = "1", CurrentUserRole = "OWNER",
                FlagActive = "1", FlagNetworkExist = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
            await db.SaveChangesAsync();
        }

        if (!await db.OSInosOrgLicenses.AnyAsync())
        {
            var pkgId = (await db.OSInosPackages.Select(x => x.Id).FirstOrDefaultAsync()).ToString();
            db.OSInosOrgLicenses.Add(new OSInosOrgLicense
            {
                OrgID = orgStr, PackageId = string.IsNullOrEmpty(pkgId) || pkgId == "0" ? "1" : pkgId,
                StartDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                EndDate = DateTime.UtcNow.AddYears(1).ToString("yyyy-MM-dd"),
                LicStatus = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        if (!await db.OSInosOrgSolutions.AnyAsync())
        {
            db.OSInosOrgSolutions.Add(new OSInosOrgSolution
            {
                LicId = "1", PackageId = "1", OrgID = orgStr, SolutionCode = "QINVOICE",
                Name = "Qinvoice — Hóa đơn điện tử", Domain = "qinvoicelite.onrender.com",
                Price = 500000, Description = "Giải pháp hóa đơn điện tử chuẩn TT78",
                LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        if (!await db.OSInosModules.AnyAsync())
        {
            db.OSInosModules.Add(new OSInosModule
            {
                LicId = "1", PackageId = "1", OrgID = orgStr, ModulesCode = "MOD_INV_CORE",
                ModulesCount = 500, Name = "Module Hóa đơn cốt lõi", Price = 500000,
                Description = "Cấp phép 500 hóa đơn", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        if (!await db.OSInosUsers.AnyAsync())
        {
            db.OSInosUsers.Add(new OSInosUser
            {
                Name = "Kien Admin", Email = "kien@vinacore.vn", Language = "vi", TimeZone = 7,
                Password = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("123456")),
                VerificationCode = "888888", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        if (!await db.OSInosDiscountCodes.AnyAsync())
        {
            db.OSInosDiscountCodes.Add(new OSInosDiscountCode
            {
                Code = "SALE10", RemainQty = 100, DiscountType = "Percent", DiscountAmount = 10,
                Description = "Giảm 10% gói bản quyền Inos", Enabled = true,
                EffectDateFrom = DateTime.UtcNow.AddDays(-30).ToString("yyyy-MM-ddTHH:mm:ss"),
                EffectDateTo = DateTime.UtcNow.AddYears(1).ToString("yyyy-MM-ddTHH:mm:ss")
            });
        }

        if (!await db.OSInosLicOrders.AnyAsync())
        {
            var ord = new OSInosLicOrder
            {
                InosOrgId = orgStr, DiscountCode = "SALE10", TotalCost = 450000,
                PaymentCode = "PAY_SEED_01", PaymentStatusDesc = "Đã thanh toán",
                Status = "Approved", CreateDTime = nowUtc, ApproveDTime = nowUtc,
                CreateUserId = "kien", Remark = "Đơn hàng bản quyền mẫu"
            };
            db.OSInosLicOrders.Add(ord);
            await db.SaveChangesAsync();

            var pkgId = (await db.OSInosPackages.Select(x => x.Id).FirstOrDefaultAsync()).ToString();
            db.OSInosLicOrderDetails.Add(new OSInosLicOrderDetail
            {
                OrderId = ord.Id, LicId = "1",
                PackageId = string.IsNullOrEmpty(pkgId) || pkgId == "0" ? "1" : pkgId,
                OrderType = "RegisterLic"
            });
        }

        if (!await db.OSInvoiceInvoiceTemps.AnyAsync())
        {
            db.OSInvoiceInvoiceTemps.Add(new OSInvoiceInvoiceTemp
            {
                InvoiceCode = "OSTMP_001", MST = "0101234567", NetworkID = netId, RefNo = "REF_3A_001",
                FormNo = "1/001", Sign = "AA/26E", PaymentMethodCode = "TM/CK", InvoiceType2 = "3A",
                InvoiceDateUTC = nowUtc, CustomerNNTCode = "CUSTNNT_001",
                CustomerNNTName = "Công ty TNHH Thương mại Minh Anh", CustomerMST = "0109876543",
                CustomerNNTBuyerName = "Lê Thị Lan", CustomerNNTEmail = "ketoan@minhanh.vn",
                TInvoiceCode = "TPL_001", InvoiceNo = "0000001",
                TotalValInvoice = 1000000, TotalValVAT = 100000, TotalValPmt = 1100000,
                CurrencyCode = "VND", CurrencyRate = 1, InvoiceStatus = "PENDING", SignStatus = "PENDING",
                CreateDTimeUTC = nowUtc, CreateBy = "SYSTEM", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
            db.OSInvoiceInvoiceTempDtls.Add(new OSInvoiceInvoiceTempDtl
            {
                InvoiceCode = "OSTMP_001", Idx = 1, NetworkID = netId, SpecCode = "SP001", SpecName = "Dịch vụ phần mềm",
                VATRateCode = "10", VATRate = 10, UnitCode = "GOI", UnitName = "Gói",
                UnitPrice = 1000000, Qty = 1, ValInvoice = 1000000, ValTax = 100000,
                InvoiceDtlStatus = "ACTIVE", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM"
            });
        }

        await db.SaveChangesAsync();
    }

    private static async Task SeedWave13CatalogAsync(AppDbContext db)
    {
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        const string netId = "DEMO";
        const string orgStr = "1001";

        if (!await db.MstModels.AnyAsync())
        {
            db.MstModels.AddRange(
                new MstModel { OrgID = orgStr, NetworkID = netId, ModelCode = "MDL-PDA-ZEBRA", ModelName = "Thiết bị kiểm kho Zebra TC21/TC26", BrandCode = "BR-HYUNDAI", OrgModelCode = "ZEBRA-TC", NetworkModelCode = "MDL-PDA-ZEBRA", Remark = "Dòng PDA Android chuyên dụng kho & QR", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstModel { OrgID = orgStr, NetworkID = netId, ModelCode = "MDL-POS-TINHTIEN", ModelName = "Máy POS Bán hàng & Phát hành HĐĐT", BrandCode = "BR-VINACORE", OrgModelCode = "POS-300", NetworkModelCode = "MDL-POS-TINHTIEN", Remark = "Tích hợp Qinvoice TT78 & VNPay QR", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstModel { OrgID = orgStr, NetworkID = netId, ModelCode = "MDL-QR-INBRAND", ModelName = "Bộ Tem QR Chống giả InBrand 2 lớp", BrandCode = "BR-INBRAND", OrgModelCode = "QR-SEC-2L", NetworkModelCode = "MDL-QR-INBRAND", Remark = "Tem phủ cào kích hoạt bảo hành & truy xuất", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstModel { OrgID = orgStr, NetworkID = netId, ModelCode = "MDL-HSM-TOKEN", ModelName = "Thiết bị Ký số USB Token / HSM Gateway", BrandCode = "BR-VINACORE", OrgModelCode = "TOKEN-PKI", NetworkModelCode = "MDL-HSM-TOKEN", Remark = "Chuẩn PKCS#11 ký XML TT78 & PDF", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstSpecs.AnyAsync())
        {
            db.MstSpecs.AddRange(
                new MstSpec { OrgID = orgStr, NetworkID = netId, SpecCode = "SPEC-TC21-WIFI", SpecName = "Zebra TC21 Wi-Fi 6 · Android 13", SpecDesc = "Đầu đọc 2D SE4710, pin 3300mAh, IP65", ModelCode = "MDL-PDA-ZEBRA", BrandCode = "BR-HYUNDAI", SpecType1 = "HARDWARE", SpecType2 = "PDA", Color = "Đen nhám", FlagHasSerial = "1", FlagHasLOT = "0", DefaultUnitCode = "CAI", StandardUnitCode = "CAI", NetworkSpecCode = "SPEC-TC21-WIFI", Remark = "Thiết bị chuẩn đại lý 3S", FlagActive = "1", FlagExist = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstSpec { OrgID = orgStr, NetworkID = netId, SpecCode = "SPEC-POS-DUAL", SpecName = "POS Cảm ứng 2 màn hình 15.6 inch + Máy in nhiệt", SpecDesc = "Intel Core i5, RAM 8GB, SSD 256GB, LAN/4G", ModelCode = "MDL-POS-TINHTIEN", BrandCode = "BR-VINACORE", SpecType1 = "HARDWARE", SpecType2 = "POS", Color = "Xám bạc", FlagHasSerial = "1", FlagHasLOT = "0", DefaultUnitCode = "BO", StandardUnitCode = "BO", NetworkSpecCode = "SPEC-POS-DUAL", Remark = "Điểm bán lẻ HĐĐT khởi tạo từ máy tính tiền", FlagActive = "1", FlagExist = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstSpec { OrgID = orgStr, NetworkID = netId, SpecCode = "SPEC-QR-ROLL5K", SpecName = "Cuộn 5.000 Tem InBrand QR Bảo mật 22x12mm", SpecDesc = "Keo vĩnh cửu, QR tĩnh + PIN ẩn dưới lớp nhũ bạc", ModelCode = "MDL-QR-INBRAND", BrandCode = "BR-INBRAND", SpecType1 = "CONSUMABLE", SpecType2 = "STAMP", Color = "Bạc ánh kim", FlagHasSerial = "0", FlagHasLOT = "1", DefaultUnitCode = "CUON", StandardUnitCode = "CUON", NetworkSpecCode = "SPEC-QR-ROLL5K", Remark = "Dán bao bì nông sản / linh kiện", FlagActive = "1", FlagExist = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstSpec { OrgID = orgStr, NetworkID = netId, SpecCode = "SPEC-TOKEN-V4", SpecName = "USB Token VinaSign PKI 2048-bit (CC EAL5+)", SpecDesc = "Hỗ trợ PKCS#11 + XAdES-BES + CAdES ký không chạm", ModelCode = "MDL-HSM-TOKEN", BrandCode = "BR-VINACORE", SpecType1 = "SECURITY", SpecType2 = "TOKEN", Color = "Xanh ngọc", FlagHasSerial = "1", FlagHasLOT = "0", DefaultUnitCode = "CAI", StandardUnitCode = "CAI", NetworkSpecCode = "SPEC-TOKEN-V4", Remark = "Kèm Bridge cục bộ idn.ESign.Application", FlagActive = "1", FlagExist = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstSpecPrices.AnyAsync())
        {
            db.MstSpecPrices.AddRange(
                new MstSpecPrice { OrgID = orgStr, NetworkID = netId, SpecCode = "SPEC-TC21-WIFI", UnitCode = "CAI", BuyPrice = 11_200_000, SellPrice = 13_900_000, CurrencyCode = "VND", DiscountVND = 300_000, VATRateCode = "VAT8", EffectDTimeStart = "2026-01-01", EffectDTimeEnd = "2026-12-31", Remark = "Giá niêm yết PDA kho đại lý", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstSpecPrice { OrgID = orgStr, NetworkID = netId, SpecCode = "SPEC-POS-DUAL", UnitCode = "BO", BuyPrice = 9_500_000, SellPrice = 12_500_000, CurrencyCode = "VND", DiscountVND = 500_000, VATRateCode = "VAT8", EffectDTimeStart = "2026-01-01", EffectDTimeEnd = "2026-12-31", Remark = "Bộ POS chuẩn TT78/2021", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstSpecPrice { OrgID = orgStr, NetworkID = netId, SpecCode = "SPEC-QR-ROLL5K", UnitCode = "CUON", BuyPrice = 680_000, SellPrice = 950_000, CurrencyCode = "VND", DiscountVND = 50_000, VATRateCode = "VAT10", EffectDTimeStart = "2026-01-01", EffectDTimeEnd = "2026-12-31", Remark = "Chiết khấu sỉ theo cuộn", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new MstSpecPrice { OrgID = orgStr, NetworkID = netId, SpecCode = "SPEC-TOKEN-V4", UnitCode = "CAI", BuyPrice = 420_000, SellPrice = 1_250_000, CurrencyCode = "VND", DiscountVND = 0, VATRateCode = "VAT0", EffectDTimeStart = "2026-01-01", EffectDTimeEnd = "2026-12-31", Remark = "Gồm chứng thư số doanh nghiệp 1 năm", FlagActive = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.PrdProductIDs.AnyAsync())
        {
            db.PrdProductIDs.AddRange(
                new PrdProductID { OrgID = orgStr, ProductID = "PID-TC21-260001", SpecCode = "SPEC-TC21-WIFI", PrdCustomFieldCode = "PCF-PDA", ProductionDate = "2026-01-15", LOTNo = "LOT-2601-ZEB", BuyDate = "2026-02-01", SecretNo = "SEC-891024", WarrantyStartDate = "2026-02-01", WarrantyExpiredDate = "2028-02-01", WarrantyDuration = 24, RefNo1 = "PO-2026-001", RefBiz1 = "KHO_TONG", Buyer = "Hyundai Đông Đô 3S", NetworkProductIDCode = "PID-TC21-260001", ProductIDStatus = "ACTIVE", FlagExist = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new PrdProductID { OrgID = orgStr, ProductID = "PID-POS-260002", SpecCode = "SPEC-POS-DUAL", PrdCustomFieldCode = "PCF-POS", ProductionDate = "2026-01-20", LOTNo = "LOT-2601-POS", BuyDate = "2026-02-10", SecretNo = "SEC-441209", WarrantyStartDate = "2026-02-10", WarrantyExpiredDate = "2027-02-10", WarrantyDuration = 12, RefNo1 = "PO-2026-002", RefBiz1 = "KHO_HCM", Buyer = "Chuỗi POS Qinvoice", NetworkProductIDCode = "PID-POS-260002", ProductIDStatus = "ACTIVE", FlagExist = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" },
                new PrdProductID { OrgID = orgStr, ProductID = "PID-TOK-260003", SpecCode = "SPEC-TOKEN-V4", PrdCustomFieldCode = "PCF-PKI", ProductionDate = "2026-02-02", LOTNo = "LOT-2602-PKI", BuyDate = "2026-02-15", SecretNo = "SEC-773190", WarrantyStartDate = "2026-02-15", WarrantyExpiredDate = "2027-02-15", WarrantyDuration = 12, RefNo1 = "SO-2026-009", RefBiz1 = "KHO_TONG", Buyer = "Công ty CP Ô tô Đông Đô", NetworkProductIDCode = "PID-TOK-260003", ProductIDStatus = "ACTIVATED", FlagExist = "1", LogLUDTimeUTC = nowUtc, LogLUBy = "SYSTEM" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MobileCatalogSyncLogs.AnyAsync())
        {
            db.MobileCatalogSyncLogs.Add(new MobileCatalogSyncLog
            {
                OrgID = orgStr,
                NetworkID = netId,
                DeviceCode = "PDA01",
                SyncCursorUtc = nowUtc,
                SyncedModels = 4,
                SyncedSpecs = 4,
                SyncedPrices = 4,
                SyncedProductIds = 3,
                ChecksumSha256 = "seed-initial-catalog-checksum",
                SyncedAtUtc = nowUtc
            });
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedGatewayEnterpriseAsync(AppDbContext db)
    {
        var clients = await db.Clients.AsNoTracking().OrderBy(c => c.Id).ToListAsync();
        if (clients.Count == 0) return;

        if (!await db.ClientRouteScopes.AnyAsync())
        {
            var byKey = clients.ToDictionary(c => c.ApiKey, StringComparer.OrdinalIgnoreCase);
            var scopes = new List<GwClientRouteScope>();
            void AddScope(string apiKey, string prefix, string methods, int? customRate, bool allowed = true)
            {
                if (!byKey.TryGetValue(apiKey, out var c)) return;
                scopes.Add(new GwClientRouteScope
                {
                    ClientId = c.Id,
                    ClientName = c.Name,
                    RoutePrefix = prefix,
                    AllowedMethods = methods,
                    CustomRateLimitPerMin = customRate,
                    IsAllowed = allowed,
                    CreatedAt = DateTime.Now.AddDays(-10)
                });
            }
            AddScope("gk_erp_bravo_sync", "invoice", "GET,POST", 200);
            AddScope("gk_erp_bravo_sync", "wms", "GET,POST", 180);
            AddScope("gk_erp_bravo_sync", "reconcile", "GET,POST", 120);
            AddScope("gk_qcontract_esign", "contract", "GET,POST", 150);
            AddScope("gk_qcontract_esign", "sign", "POST", 100);
            AddScope("gk_inbrand_pda_scanner", "stamp", "GET,POST", 360);
            AddScope("gk_inbrand_pda_scanner", "wms", "GET,POST", 300);
            AddScope("gk_qinvoicelite_pos", "invoice", "GET,POST", 250);
            AddScope("gk_qinvoicelite_pos", "tvan", "POST", 120);
            AddScope("gk_cskh_igoss_omnichannel", "cskh", "GET,POST", 160);
            AddScope("gk_cskh_igoss_omnichannel", "contract", "*", 0, allowed: false);
            if (scopes.Count > 0) db.ClientRouteScopes.AddRange(scopes);
        }

        if (!await db.WebhookSubscriptions.AnyAsync())
        {
            var s1 = new GwWebhookSubscription
            {
                PartnerName = "Bravo ERP Financial Webhook",
                TargetUrl = "https://mock.vinacore.vn/hooks/erp-bravo",
                SecretKey = "whsec_bravo_2026_demo",
                EventTypes = "invoice.issued,reconcile.completed",
                MaxRetries = 3,
                IsActive = true,
                CreatedAt = DateTime.Now.AddDays(-7)
            };
            var s2 = new GwWebhookSubscription
            {
                PartnerName = "QContract Signing Notifier",
                TargetUrl = "https://mock.vinacore.vn/hooks/qcontract-sign",
                SecretKey = "whsec_qcontract_2026_demo",
                EventTypes = "contract.signed,contract.cancelled",
                MaxRetries = 3,
                IsActive = true,
                CreatedAt = DateTime.Now.AddDays(-6)
            };
            var s3 = new GwWebhookSubscription
            {
                PartnerName = "WMS & InBrand Trace Callback",
                TargetUrl = "https://mock.vinacore.vn/hooks/wms-trace-fail",
                SecretKey = "whsec_wms_2026_demo",
                EventTypes = "wms.stock_low,stamp.activated,gateway.alert",
                MaxRetries = 3,
                IsActive = true,
                CreatedAt = DateTime.Now.AddDays(-5)
            };
            db.WebhookSubscriptions.AddRange(s1, s2, s3);
            await db.SaveChangesAsync();

            if (!await db.WebhookDeliveries.AnyAsync())
            {
                db.WebhookDeliveries.AddRange(
                    new GwWebhookDelivery
                    {
                        SubscriptionId = s1.Id, PartnerName = s1.PartnerName, EventType = "invoice.issued",
                        TargetUrl = s1.TargetUrl, PayloadJson = "{\"invoiceCode\":\"INV20260001\",\"total\":16500000}",
                        SignatureHmac = "sha256=89b4e312ac01d7798842aa", AttemptCount = 1, MaxRetries = 3,
                        Status = "DELIVERED", LastHttpStatus = 200, DeliveredAt = DateTime.Now.AddHours(-6),
                        CreatedAt = DateTime.Now.AddHours(-6)
                    },
                    new GwWebhookDelivery
                    {
                        SubscriptionId = s2.Id, PartnerName = s2.PartnerName, EventType = "contract.signed",
                        TargetUrl = s2.TargetUrl, PayloadJson = "{\"contractCode\":\"HD20260001\",\"status\":\"SIGNED\"}",
                        SignatureHmac = "sha256=41cd900f2377bb12008a", AttemptCount = 1, MaxRetries = 3,
                        Status = "DELIVERED", LastHttpStatus = 200, DeliveredAt = DateTime.Now.AddHours(-3),
                        CreatedAt = DateTime.Now.AddHours(-3)
                    },
                    new GwWebhookDelivery
                    {
                        SubscriptionId = s3.Id, PartnerName = s3.PartnerName, EventType = "gateway.alert",
                        TargetUrl = s3.TargetUrl, PayloadJson = "{\"route\":\"/gw/reconcile\",\"httpStatus\":502,\"latencyMs\":285}",
                        SignatureHmac = "sha256=f923ab7811de90cc4311", AttemptCount = 3, MaxRetries = 3,
                        Status = "DEAD_LETTER", LastHttpStatus = 503, LastError = "Upstream webhook timeout after 3 retries (HTTP 503)",
                        CreatedAt = DateTime.Now.AddHours(-2)
                    },
                    new GwWebhookDelivery
                    {
                        SubscriptionId = s3.Id, PartnerName = s3.PartnerName, EventType = "stamp.activated",
                        TargetUrl = s3.TargetUrl, PayloadJson = "{\"idNo\":\"TEM2026000002\",\"boxNo\":\"BOX_001\"}",
                        SignatureHmac = "sha256=a190bc32fe0198ad7712", AttemptCount = 3, MaxRetries = 3,
                        Status = "DEAD_LETTER", LastHttpStatus = 502, LastError = "Bad Gateway from partner endpoint",
                        CreatedAt = DateTime.Now.AddMinutes(-45)
                    },
                    new GwWebhookDelivery
                    {
                        SubscriptionId = s1.Id, PartnerName = s1.PartnerName, EventType = "reconcile.completed",
                        TargetUrl = s1.TargetUrl, PayloadJson = "{\"batch\":\"REC-2026-04\",\"matched\":42}",
                        SignatureHmac = "sha256=7741de9011ab22ff9012", AttemptCount = 1, MaxRetries = 3,
                        Status = "RETRYING", LastHttpStatus = 504, LastError = "Scheduled exponential backoff (+120s)",
                        NextRetryAt = DateTime.Now.AddMinutes(2), CreatedAt = DateTime.Now.AddMinutes(-10)
                    }
                );
            }
        }

        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        const string netId = "DEMO";
        const string orgStr = "1001";
        var globalAdmins = new (string Email, string FullName, string Phone, string InosId, string PwdHash)[]
        {
            ("kientlt59@mmail.com", "Kien Admin", "0901000011", "INOS-ADM-KIENTLT59", "PBKDF2$yJnT8KxnD7lhdZfjPjktzA==.Jz1tOPDVEgtaj4yG6ffq5EphiJoD5jVcey1wlDQ5m4Y="),
            ("kientlt59@gmail.com", "Kien Admin", "0901000014", "INOS-ADM-KIENTLT59-GMAIL", "PBKDF2$yJnT8KxnD7lhdZfjPjktzA==.Jz1tOPDVEgtaj4yG6ffq5EphiJoD5jVcey1wlDQ5m4Y="),
            ("tltkien1705@gmail.com", "Kien TLT Admin", "0901000012", "INOS-ADM-TLTKIEN1705", "PBKDF2$NUaQafVntZoXc4eC4daGdQ==.bO9b3ZXS/pTqyn8nWAc/l04/OTjGk8AAmomCEC6CHTU="),
            ("vun75584@gmail.com", "Vu Admin", "0901000013", "INOS-ADM-VUN75584", "PBKDF2$Vnok6wp2Yx7vHL6e1e0azA==.CrwiOUUdYiBQzvU44NhJuPyXQ9s7sqU9P5GhHweWIXs=")
        };
        foreach (var (email, fullName, phone, inosId, pwdHash) in globalAdmins)
        {
            var sysAcc = await db.SysUserAccounts.FirstOrDefaultAsync(
                u => u.UserCode.ToLower() == email || (u.EMail != null && u.EMail.ToLower() == email));
            if (sysAcc is null)
            {
                db.SysUserAccounts.Add(new SysUserAccount
                {
                    UserCode = email,
                    UserName = fullName,
                    UserPassword = pwdHash,
                    EMail = email,
                    PhoneNo = phone,
                    NetworkID = netId,
                    CustomerCodeSys = "CUS001",
                    CustomerCode = "DL001",
                    CustomerName = "Công ty TNHH Auto Minh Phát",
                    MST = "0101234567",
                    FlagSysAdmin = "1",
                    FlagNNTAdmin = "1",
                    FlagActive = "1",
                    LogLUDTimeUTC = nowUtc,
                    LogLUBy = "SYSTEM"
                });
            }
            else
            {
                sysAcc.UserName = string.IsNullOrWhiteSpace(sysAcc.UserName) ? fullName : sysAcc.UserName;
                sysAcc.EMail = string.IsNullOrWhiteSpace(sysAcc.EMail) ? email : sysAcc.EMail;
                sysAcc.FlagSysAdmin = "1";
                sysAcc.FlagNNTAdmin = "1";
                sysAcc.FlagActive = "1";
                sysAcc.UserPassword = pwdHash;
                sysAcc.LogLUDTimeUTC = nowUtc;
                sysAcc.LogLUBy = "SYSTEM";
            }

            var mstSv = await db.MstSvSysUsers.FirstOrDefaultAsync(
                u => u.UserCode.ToLower() == email || (u.UserEmail != null && u.UserEmail.ToLower() == email));
            if (mstSv is null)
            {
                db.MstSvSysUsers.Add(new MstSvSysUser
                {
                    UserCode = email,
                    UserName = fullName,
                    UserPassword = pwdHash,
                    UserEmail = email,
                    CreateDTimeUTC = nowUtc,
                    EffDTimeUTC = nowUtc,
                    FlagActive = "1",
                    LogLUDTimeUTC = nowUtc,
                    LogLUBy = "SYSTEM"
                });
            }
            else
            {
                mstSv.UserName = string.IsNullOrWhiteSpace(mstSv.UserName) ? fullName : mstSv.UserName;
                mstSv.UserEmail = string.IsNullOrWhiteSpace(mstSv.UserEmail) ? email : mstSv.UserEmail;
                mstSv.FlagActive = "1";
                mstSv.UserPassword = pwdHash;
                mstSv.LogLUDTimeUTC = nowUtc;
                mstSv.LogLUBy = "SYSTEM";
            }

            var rptSv = await db.RptSvSysUsers.FirstOrDefaultAsync(u => u.UserCode.ToLower() == email);
            if (rptSv is null)
            {
                db.RptSvSysUsers.Add(new RptSvSysUser
                {
                    UserCode = email,
                    NetworkID = netId,
                    DLCode = "DL001",
                    UserName = fullName,
                    UserPassword = pwdHash,
                    PhoneNo = phone,
                    UserID = email,
                    md_DLBUCode = "DL001",
                    md_DLBUPattern = "DL001/",
                    FlagSysAdmin = "1",
                    FlagRanking = "1",
                    FlagActive = "1",
                    LogLUDTimeUTC = nowUtc,
                    LogLUBy = "SYSTEM"
                });
            }
            else
            {
                rptSv.UserName = string.IsNullOrWhiteSpace(rptSv.UserName) ? fullName : rptSv.UserName;
                rptSv.FlagSysAdmin = "1";
                rptSv.FlagActive = "1";
                rptSv.UserPassword = pwdHash;
                rptSv.LogLUDTimeUTC = nowUtc;
                rptSv.LogLUBy = "SYSTEM";
            }

            var inosProf = await db.InosUserProfiles.FirstOrDefaultAsync(
                u => u.FlagDeleted != "1" && (u.UserCode.ToLower() == email || (u.Email != null && u.Email.ToLower() == email)));
            if (inosProf is null)
            {
                db.InosUserProfiles.Add(new InosUserProfile
                {
                    InosUserId = inosId,
                    UserCode = email,
                    Email = email,
                    Name = fullName,
                    Phone = phone,
                    Language = "vi",
                    TimeZone = 7,
                    Password = pwdHash,
                    VerificationCode = "000000",
                    OrgID = orgStr,
                    NetworkID = netId,
                    FlagActive = "1",
                    FlagDeleted = "0",
                    CreateDTimeUTC = nowUtc,
                    LogLUDTimeUTC = nowUtc
                });
            }
            else
            {
                inosProf.Name = string.IsNullOrWhiteSpace(inosProf.Name) ? fullName : inosProf.Name;
                inosProf.Email = string.IsNullOrWhiteSpace(inosProf.Email) ? email : inosProf.Email;
                inosProf.FlagActive = "1";
                inosProf.Password = pwdHash;
                inosProf.LogLUDTimeUTC = nowUtc;
            }
        }

        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Tạo bảng AppAccessPolicies idempotent (tương thích cả SQLite và PostgreSQL) và nạp 9 chính sách mặc định nếu bảng trống.
    /// </summary>
    public static async Task EnsureAppAccessPoliciesAsync(AppDbContext db)
    {
        var conn = db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open) await conn.OpenAsync();

        static async Task ExecSqlAsync(System.Data.Common.DbConnection c, string sql)
        {
            await using var cmd = c.CreateCommand();
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync();
        }

        if (db.Database.IsNpgsql())
        {
            await ExecSqlAsync(conn, "CREATE SCHEMA IF NOT EXISTS minigate");
            await ExecSqlAsync(conn, """
                CREATE TABLE IF NOT EXISTS minigate."AppAccessPolicies" (
                    "Id" integer GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
                    "PrincipalType" text NOT NULL DEFAULT 'ROLE',
                    "PrincipalKey" text NOT NULL DEFAULT '',
                    "DisplayName" text NOT NULL DEFAULT '',
                    "AllowedAppsCsv" text NOT NULL DEFAULT '',
                    "AllowCrossAppSwitcher" boolean NOT NULL DEFAULT false,
                    "IsActive" boolean NOT NULL DEFAULT true,
                    "Note" text NOT NULL DEFAULT '',
                    "UpdatedBy" text NOT NULL DEFAULT 'system',
                    "UpdatedAtUtc" timestamp NOT NULL DEFAULT now()
                )
                """);
            await ExecSqlAsync(conn, """
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_AppAccessPolicies_PrincipalType_PrincipalKey"
                ON minigate."AppAccessPolicies" ("PrincipalType", "PrincipalKey")
                """);
        }
        else if (db.Database.IsSqlite())
        {
            await ExecSqlAsync(conn, """
                CREATE TABLE IF NOT EXISTS "AppAccessPolicies" (
                    "Id" INTEGER NOT NULL CONSTRAINT "PK_AppAccessPolicies" PRIMARY KEY AUTOINCREMENT,
                    "PrincipalType" TEXT NOT NULL DEFAULT 'ROLE',
                    "PrincipalKey" TEXT NOT NULL DEFAULT '',
                    "DisplayName" TEXT NOT NULL DEFAULT '',
                    "AllowedAppsCsv" TEXT NOT NULL DEFAULT '',
                    "AllowCrossAppSwitcher" INTEGER NOT NULL DEFAULT 0,
                    "IsActive" INTEGER NOT NULL DEFAULT 1,
                    "Note" TEXT NOT NULL DEFAULT '',
                    "UpdatedBy" TEXT NOT NULL DEFAULT 'system',
                    "UpdatedAtUtc" TEXT NOT NULL DEFAULT ''
                )
                """);
            await ExecSqlAsync(conn, """
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_AppAccessPolicies_PrincipalType_PrincipalKey"
                ON "AppAccessPolicies" ("PrincipalType", "PrincipalKey")
                """);
        }

        if (await db.AppAccessPolicies.AnyAsync()) return;

        var now = DateTime.UtcNow;
        db.AppAccessPolicies.AddRange(
            new AppAccessPolicy
            {
                PrincipalType = "PUBLIC",
                PrincipalKey = "public",
                DisplayName = "Công khai / Chưa đăng nhập",
                AllowedAppsCsv = "",
                AllowCrossAppSwitcher = false,
                IsActive = true,
                Note = "Tài khoản công khai / chưa đăng nhập — Ẩn hoàn toàn danh sách app khác",
                UpdatedBy = "system",
                UpdatedAtUtc = now
            },
            new AppAccessPolicy
            {
                PrincipalType = "ROLE",
                PrincipalKey = "Public",
                DisplayName = "Vai trò Public",
                AllowedAppsCsv = "",
                AllowCrossAppSwitcher = false,
                IsActive = true,
                Note = "Tài khoản vai trò Public — Ẩn hoàn toàn danh sách chuyển ứng dụng",
                UpdatedBy = "system",
                UpdatedAtUtc = now
            },
            new AppAccessPolicy
            {
                PrincipalType = "ROLE",
                PrincipalKey = "Guest",
                DisplayName = "Khách (Guest)",
                AllowedAppsCsv = "",
                AllowCrossAppSwitcher = false,
                IsActive = true,
                Note = "Khách vãng lai — Ẩn hoàn toàn danh sách chuyển ứng dụng",
                UpdatedBy = "system",
                UpdatedAtUtc = now
            },
            new AppAccessPolicy
            {
                PrincipalType = "ROLE",
                PrincipalKey = "DropshipPublic",
                DisplayName = "Dropship Public",
                AllowedAppsCsv = "dropshipopsvn",
                AllowCrossAppSwitcher = false,
                IsActive = true,
                Note = "Người dùng công khai DropshipOpsVN — Chỉ truy cập dropshipopsvn, ẩn app switcher",
                UpdatedBy = "system",
                UpdatedAtUtc = now
            },
            new AppAccessPolicy
            {
                PrincipalType = "ROLE",
                PrincipalKey = "KOC",
                DisplayName = "KOC / Affiliate",
                AllowedAppsCsv = "dropshipopsvn",
                AllowCrossAppSwitcher = false,
                IsActive = true,
                Note = "Đối tác KOC / Affiliate — Chỉ sử dụng DropshipOpsVN, ẩn app switcher",
                UpdatedBy = "system",
                UpdatedAtUtc = now
            },
            new AppAccessPolicy
            {
                PrincipalType = "ROLE",
                PrincipalKey = "Staff",
                DisplayName = "Nhân viên (Staff)",
                AllowedAppsCsv = "minisso,dropshipopsvn,miniparts,miniservice,miniwms,qinvoice,ministamp,minitrace,minicskh",
                AllowCrossAppSwitcher = true,
                IsActive = true,
                Note = "Nhân viên nội bộ — Cho phép chuyển đổi giữa 9 ứng dụng vận hành được cấp phép",
                UpdatedBy = "system",
                UpdatedAtUtc = now
            },
            new AppAccessPolicy
            {
                PrincipalType = "ROLE",
                PrincipalKey = "Manager",
                DisplayName = "Quản lý (Manager)",
                AllowedAppsCsv = "*",
                AllowCrossAppSwitcher = true,
                IsActive = true,
                Note = "Quản lý — Toàn quyền chuyển đổi ứng dụng trong hệ sinh thái VinaCore",
                UpdatedBy = "system",
                UpdatedAtUtc = now
            },
            new AppAccessPolicy
            {
                PrincipalType = "ROLE",
                PrincipalKey = "Admin",
                DisplayName = "Quản trị viên (Admin)",
                AllowedAppsCsv = "*",
                AllowCrossAppSwitcher = true,
                IsActive = true,
                Note = "Quản trị hệ thống — Toàn quyền truy cập và chuyển đổi toàn bộ 40 ứng dụng",
                UpdatedBy = "system",
                UpdatedAtUtc = now
            },
            new AppAccessPolicy
            {
                PrincipalType = "ROLE",
                PrincipalKey = "SuperAdmin",
                DisplayName = "Siêu quản trị (SuperAdmin)",
                AllowedAppsCsv = "*",
                AllowCrossAppSwitcher = true,
                IsActive = true,
                Note = "Siêu quản trị nền tảng — Toàn quyền hệ sinh thái VinaCore",
                UpdatedBy = "system",
                UpdatedAtUtc = now
            }
        );
        await db.SaveChangesAsync();
    }
}
