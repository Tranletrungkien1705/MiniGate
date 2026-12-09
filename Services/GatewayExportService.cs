using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;
using VinaCore.Core.Excel;
using VinaCore.Core.Pdf;

namespace MiniGate.Services;

public sealed record GatewayExportTableRequest(string? Title, List<string>? Columns, List<List<JsonElement>>? Rows, string? SheetName = null);

public interface IGatewayExportService
{
    Task<byte[]> ExportExcelAsync(CancellationToken ct = default);
    Task<byte[]> ExportPdfAsync(CancellationToken ct = default);
    byte[] ExportTableExcel(GatewayExportTableRequest req);
    byte[] ExportTablePdf(GatewayExportTableRequest req);
}

public sealed class GatewayExportService(AppDbContext db, ITenantContext tenant) : IGatewayExportService
{
    private const string TealHex = "#0F766E";
    private const string TealLightHex = "#F0FDFA";
    private const string BorderHex = "#CBD5E1";

    public async Task<byte[]> ExportExcelAsync(CancellationToken ct = default)
    {
        var data = await LoadSnapshotAsync(ct);

        using var wb = new XLWorkbook();

        // Sheet 1: Tuyến định tuyến (Routes / Upstreams)
        var wsRoutes = wb.Worksheets.Add("Tuyến Định tuyến");
        WriteHeaderRow(wsRoutes,
            new[] { "ID", "Tên tuyến", "Prefix", "Upstream Base URL", "Yêu cầu Auth", "Timeout (s)", "Trạng thái" },
            new double[] { 8, 30, 16, 44, 15, 14, 16 });
        for (var i = 0; i < data.Routes.Count; i++)
        {
            var r = data.Routes[i];
            var row = i + 2;
            wsRoutes.Cell(row, 1).Value = r.Id;
            wsRoutes.Cell(row, 2).Value = r.Name;
            wsRoutes.Cell(row, 3).Value = $"/gw/{r.Prefix}";
            wsRoutes.Cell(row, 4).Value = r.UpstreamBaseUrl;
            wsRoutes.Cell(row, 5).Value = r.RequireAuth ? "Bắt buộc" : "Công khai";
            wsRoutes.Cell(row, 6).Value = r.TimeoutSeconds;
            wsRoutes.Cell(row, 7).Value = r.IsActive ? "Hoạt động" : "Tạm tắt";
        }
        StyleDataRows(wsRoutes, data.Routes.Count, 7);

        // Sheet 2: API Clients (API Keys đã che + Quota Đối tác)
        var wsClients = wb.Worksheets.Add("API Clients");
        WriteHeaderRow(wsClients,
            new[] { "ID", "Tên Client", "API Key (Đã che)", "Hạn mức (/phút)", "Trạng thái", "Ngày tạo", "Đối tác", "Gói / Scope", "Daily Quota", "Đã dùng ngày" },
            new double[] { 8, 32, 22, 16, 15, 18, 24, 24, 15, 15 });
        for (var i = 0; i < data.Clients.Count; i++)
        {
            var c = data.Clients[i];
            var row = i + 2;
            wsClients.Cell(row, 1).Value = c.Id;
            wsClients.Cell(row, 2).Value = c.Name;
            wsClients.Cell(row, 3).Value = MaskKey(c.ApiKey);
            wsClients.Cell(row, 4).Value = c.RateLimitPerMin;
            wsClients.Cell(row, 5).Value = string.IsNullOrWhiteSpace(c.Status) ? (c.IsActive ? "ACTIVE" : "SUSPENDED") : c.Status;
            wsClients.Cell(row, 6).Value = c.CreatedAt.ToString("yyyy-MM-dd HH:mm");
            wsClients.Cell(row, 7).Value = string.IsNullOrWhiteSpace(c.PartnerName) ? c.Name : c.PartnerName;
            wsClients.Cell(row, 8).Value = $"{c.PlanCode} ({c.AllowedScopes})";
            wsClients.Cell(row, 9).Value = c.DailyQuota;
            wsClients.Cell(row, 10).Value = c.DailyUsed;
        }
        StyleDataRows(wsClients, data.Clients.Count, 10);

        // Sheet 3: Sức khỏe Fleet & Lưu lượng
        var wsFleet = wb.Worksheets.Add("Sức khỏe Fleet");
        WriteHeaderRow(wsFleet,
            new[] { "Tuyến / Ứng dụng", "Tổng lượt gọi (30 ngày)", "Số lỗi (>=400)", "Tỷ lệ lỗi (%)", "Độ trễ TB (ms)", "Độ trễ Max (ms)", "Gọi gần nhất" },
            new double[] { 30, 22, 16, 15, 18, 18, 22 });
        for (var i = 0; i < data.AppMetrics.Count; i++)
        {
            var m = data.AppMetrics[i];
            var row = i + 2;
            var errRate = m.Count == 0 ? 0.0 : Math.Round(m.Errors * 100.0 / m.Count, 2);
            wsFleet.Cell(row, 1).Value = m.App;
            wsFleet.Cell(row, 2).Value = m.Count;
            wsFleet.Cell(row, 3).Value = m.Errors;
            wsFleet.Cell(row, 4).Value = errRate;
            wsFleet.Cell(row, 5).Value = m.AvgLatencyMs;
            wsFleet.Cell(row, 6).Value = m.MaxLatencyMs;
            wsFleet.Cell(row, 7).Value = m.LastAt.ToString("yyyy-MM-dd HH:mm");
        }
        StyleDataRows(wsFleet, data.AppMetrics.Count, 7);

        // Sheet 4: Tổng hợp chỉ số Gateway
        var wsSummary = wb.Worksheets.Add("Tổng hợp Hạ tầng");
        WriteHeaderRow(wsSummary,
            new[] { "Chỉ số vận hành", "Giá trị", "Ghi chú" },
            new double[] { 36, 26, 48 });
        var summaryRows = new (string Label, string Value, string Note)[]
        {
            ("Tổ chức (Tenant)", data.OrgName, $"Mã tổ chức: {tenant.OrgId}"),
            ("API Key Tổ chức (Đã che)", MaskKey(data.OrgApiKey), "Giá trị đã được che một phần để bảo mật"),
            ("Tổng số tuyến định tuyến", data.Routes.Count.ToString(), $"Đang bật: {data.Routes.Count(r => r.IsActive)}"),
            ("Tổng số API Client", data.Clients.Count.ToString(), $"Đang hoạt động: {data.Clients.Count(c => c.IsActive)}"),
            ("Tổng lưu lượng (30 ngày)", data.TotalRequests30d.ToString("N0"), $"Số lỗi >=400: {data.TotalErrors30d:N0}"),
            ("Tỷ lệ lỗi hệ sinh thái (%)", $"{data.ErrorRatePct:F2}%", $"Lỗi 5xx: {data.ServerErrors30d:N0}"),
            ("Độ trễ trung bình (ms)", $"{data.AvgLatencyMs:F1} ms", "Tính trên nhật ký RequestLog toàn fleet"),
            ("Mobile Catalog (Model/Spec/Price/PID)", $"{data.ModelCount} / {data.SpecCount} / {data.SpecPriceCount} / {data.ProductIdCount}", "Danh mục đồng bộ thiết bị & sản phẩm MobileGate"),
            ("Thời điểm xuất báo cáo", data.GeneratedAt.ToString("yyyy-MM-dd HH:mm:ss"), "MiniGate API Gateway")
        };
        for (var i = 0; i < summaryRows.Length; i++)
        {
            var row = i + 2;
            wsSummary.Cell(row, 1).Value = summaryRows[i].Label;
            wsSummary.Cell(row, 2).Value = summaryRows[i].Value;
            wsSummary.Cell(row, 3).Value = summaryRows[i].Note;
        }
        StyleDataRows(wsSummary, summaryRows.Length, 3);

        // Sheet 5: Phân quyền Tuyến & Webhook DLQ
        var wsPolicy = wb.Worksheets.Add("Phạm vi & Webhook");
        WriteHeaderRow(wsPolicy,
            new[] { "Loại mục", "Đối tác / Client", "Tuyến / Sự kiện", "Chính sách / HTTP", "Trạng thái", "Thời gian" },
            new double[] { 18, 28, 30, 22, 16, 20 });
        var pRow = 2;
        foreach (var sc in data.Scopes)
        {
            wsPolicy.Cell(pRow, 1).Value = "Route Scope";
            wsPolicy.Cell(pRow, 2).Value = sc.ClientName;
            wsPolicy.Cell(pRow, 3).Value = $"/gw/{sc.RoutePrefix} ({sc.AllowedMethods})";
            wsPolicy.Cell(pRow, 4).Value = sc.CustomRateLimitPerMin.HasValue ? $"{sc.CustomRateLimitPerMin} req/m" : "Mặc định Client";
            wsPolicy.Cell(pRow, 5).Value = sc.IsAllowed ? "ALLOWED" : "DENIED";
            wsPolicy.Cell(pRow, 6).Value = sc.CreatedAt.ToString("yyyy-MM-dd HH:mm");
            pRow++;
        }
        foreach (var wh in data.Deliveries.Take(50))
        {
            wsPolicy.Cell(pRow, 1).Value = "Webhook Delivery";
            wsPolicy.Cell(pRow, 2).Value = wh.PartnerName;
            wsPolicy.Cell(pRow, 3).Value = wh.EventType;
            wsPolicy.Cell(pRow, 4).Value = $"HTTP {wh.LastHttpStatus} (Lần {wh.AttemptCount}/{wh.MaxRetries})";
            wsPolicy.Cell(pRow, 5).Value = wh.Status;
            wsPolicy.Cell(pRow, 6).Value = wh.CreatedAt.ToString("yyyy-MM-dd HH:mm");
            pRow++;
        }
        StyleDataRows(wsPolicy, Math.Max(0, pRow - 2), 6);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public async Task<byte[]> ExportPdfAsync(CancellationToken ct = default)
    {
        var data = await LoadSnapshotAsync(ct);

        using var pdf = new LowMemPdfWriter(
            topLabel: "MINIGATE API GATEWAY & MOBILE CATALOG HUB",
            title: "BÁO CÁO HẠ TẦNG API GATEWAY & ĐỊNH TUYẾN HỆ SINH THÁI",
            subtitle: $"Tenant: {data.OrgName} · API Key: {MaskKey(data.OrgApiKey)} · Models: {data.ModelCount} · Specs: {data.SpecCount}",
            metaRight: $"Xuất lúc: {data.GeneratedAt:dd/MM/yyyy HH:mm}",
            footerLeft: "MiniGate API Gateway · Báo cáo vận hành hệ sinh thái (Managed PdfSharpCore)",
            landscape: false);

        pdf.AddKpiRow(new[]
        {
            ("Tuyến định tuyến", $"{data.Routes.Count(r => r.IsActive)} / {data.Routes.Count}", "Đang bật / Tổng số"),
            ("API Clients", $"{data.Clients.Count(c => c.IsActive)} / {data.Clients.Count}", "Keys đã được che"),
            ("Lưu lượng 30 ngày", data.TotalRequests30d.ToString("N0"), $"Lỗi >=400: {data.ErrorRatePct:F2}%"),
            ("Độ trễ TB / P95", $"{data.AvgLatencyMs:F1} / {data.P95LatencyMs} ms", $"Lỗi 5xx: {data.ServerErrors30d:N0} · DLQ: {data.Deliveries.Count(d => d.Status == "DEAD_LETTER")}")
        });

        pdf.AddSectionHeading("1. Danh sách Tuyến Định tuyến & Upstream");
        pdf.AddTable(
            new[] { "Tên tuyến", "Prefix", "Upstream URL", "Auth", "Timeout", "Trạng thái" },
            new[] { 2.0, 1.1, 3.0, 0.8, 0.7, 0.9 },
            data.Routes.Select(r => (IReadOnlyList<string>)new[]
            {
                r.Name,
                $"/gw/{r.Prefix}",
                r.UpstreamBaseUrl,
                r.RequireAuth ? "Có" : "Không",
                $"{r.TimeoutSeconds}s",
                r.IsActive ? "Bật" : "Tắt"
            }).ToList(),
            "Chưa có tuyến định tuyến.");

        pdf.AddSectionHeading("2. Danh sách API Client, Vòng đời & Hạn mức (Đã che khóa bảo mật)");
        pdf.AddTable(
            new[] { "Tên Client / Đối tác", "API Key (Masked)", "Rate/phút", "Quota ngày", "Trạng thái" },
            new[] { 2.2, 1.6, 0.9, 1.1, 1.0 },
            data.Clients.Select(c => (IReadOnlyList<string>)new[]
            {
                $"{c.Name} ({c.PlanCode})",
                MaskKey(c.ApiKey),
                $"{c.RateLimitPerMin} req/m",
                $"{c.DailyUsed:N0}/{c.DailyQuota:N0}",
                string.IsNullOrWhiteSpace(c.Status) ? (c.IsActive ? "ACTIVE" : "SUSPENDED") : c.Status
            }).ToList(),
            "Chưa có API Client.");

        pdf.AddSectionHeading("3. Sức khỏe Hệ sinh thái & Lưu lượng theo Ứng dụng (30 ngày gần nhất)");
        pdf.AddTable(
            new[] { "Tuyến / Ứng dụng", "Lượt gọi", "Số lỗi", "Độ trễ TB", "Độ trễ Max" },
            new[] { 2.4, 0.9, 0.8, 1.0, 1.0 },
            data.AppMetrics.Take(20).Select(m => (IReadOnlyList<string>)new[]
            {
                m.App,
                m.Count.ToString("N0"),
                m.Errors.ToString("N0"),
                $"{m.AvgLatencyMs:F1} ms",
                $"{m.MaxLatencyMs} ms"
            }).ToList(),
            "Chưa ghi nhận lưu lượng trong 30 ngày gần nhất.");

        return pdf.Finish();
    }

    private async Task<GatewayExportSnapshot> LoadSnapshotAsync(CancellationToken ct)
    {
        var org = await db.Orgs.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == tenant.OrgId, ct);
        var routes = await db.Routes.AsNoTracking().OrderBy(r => r.Prefix).ToListAsync(ct);
        var clients = await db.Clients.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct);

        var scopes = await db.ClientRouteScopes.AsNoTracking().OrderBy(s => s.ClientName).Take(50).ToListAsync(ct);
        var deliveries = await db.WebhookDeliveries.AsNoTracking().OrderByDescending(d => d.CreatedAt).Take(50).ToListAsync(ct);

        var modelCount = await db.MstModels.AsNoTracking().CountAsync(ct);
        var specCount = await db.MstSpecs.AsNoTracking().CountAsync(ct);
        var priceCount = await db.MstSpecPrices.AsNoTracking().CountAsync(ct);
        var pidCount = await db.PrdProductIDs.AsNoTracking().CountAsync(ct);

        var since = DateTime.Now.Date.AddDays(-29);
        var recentLogs = await db.Logs.IgnoreQueryFilters().AsNoTracking()
            .Where(l => l.At >= since)
            .Select(l => new { l.RouteName, l.StatusCode, l.LatencyMs, l.At })
            .ToListAsync(ct);

        var total = recentLogs.Count;
        var errors = recentLogs.Count(l => l.StatusCode >= 400);
        var serverErrors = recentLogs.Count(l => l.StatusCode >= 500);
        var avgLatency = total == 0 ? 0.0 : recentLogs.Average(l => (double)l.LatencyMs);
        var sortedLats = recentLogs.Select(l => l.LatencyMs).OrderBy(x => x).ToList();
        var p95Latency = GateAdminService.Percentile(sortedLats, 95);

        var appMetrics = recentLogs
            .GroupBy(l => l.RouteName)
            .Select(g => new AppMetricRow(
                g.Key,
                g.Count(),
                g.Count(x => x.StatusCode >= 400),
                Math.Round(g.Average(x => (double)x.LatencyMs), 1),
                g.Max(x => x.LatencyMs),
                g.Max(x => x.At)))
            .OrderByDescending(x => x.Count)
            .ToList();

        return new GatewayExportSnapshot(
            org?.Name ?? "Demo Gate",
            org?.ApiKey ?? TenantContext.DefaultApiKey,
            routes,
            clients,
            appMetrics,
            scopes,
            deliveries,
            total,
            errors,
            serverErrors,
            total == 0 ? 0.0 : Math.Round(errors * 100.0 / total, 2),
            avgLatency,
            p95Latency,
            modelCount,
            specCount,
            priceCount,
            pidCount,
            DateTime.Now);
    }

    public static string MaskKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return "****";
        var trimmed = key.Trim();
        if (trimmed.Length <= 8) return new string('*', trimmed.Length);
        return $"{trimmed[..4]}****{trimmed[^4..]}";
    }

    private static void WriteHeaderRow(IXLWorksheet ws, string[] headers, double[] widths)
    {
        for (var i = 0; i < headers.Length; i++)
        {
            var col = i + 1;
            var cell = ws.Cell(1, col);
            cell.Value = headers[i];
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml(TealHex);
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Font.Bold = true;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#0D9488");
            ws.Column(col).Width = widths[i];
        }
        ws.Row(1).Height = 24;
        ws.SheetView.FreezeRows(1);
    }

    private static void StyleDataRows(IXLWorksheet ws, int rowCount, int colCount)
    {
        for (var r = 2; r <= rowCount + 1; r++)
        {
            for (var c = 1; c <= colCount; c++)
            {
                var cell = ws.Cell(r, c);
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.OutsideBorderColor = XLColor.FromHtml(BorderHex);
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                if (r % 2 == 1) cell.Style.Fill.BackgroundColor = XLColor.FromHtml(TealLightHex);
            }
        }
    }

    public byte[] ExportTableExcel(GatewayExportTableRequest req)
    {
        var title = string.IsNullOrWhiteSpace(req.Title) ? "Báo cáo Dữ liệu MiniGate" : req.Title.Trim();
        var cols = (req.Columns ?? []).Select(c => new VinaExcelColumn(c, VinaExcelFormat.Text)).ToList();
        if (cols.Count == 0) cols.Add(new VinaExcelColumn("Dữ liệu", VinaExcelFormat.Text));
        var rows = (req.Rows ?? []).Select(r => (IReadOnlyList<object?>)r.Select(ExtractJsonCell).ToList()).ToList();
        return VinaExcelWriter.GenerateSingleSheet(
            string.IsNullOrWhiteSpace(req.SheetName) ? "DuLieu" : req.SheetName.Trim(),
            cols,
            rows,
            title,
            $"MiniGate · Xuất ngày {DateTime.UtcNow.AddHours(7):dd/MM/yyyy HH:mm}");
    }

    public byte[] ExportTablePdf(GatewayExportTableRequest req)
    {
        var title = string.IsNullOrWhiteSpace(req.Title) ? "BÁO CÁO DỮ LIỆU MINIGATE" : req.Title.Trim();
        var rawCols = req.Columns is { Count: > 0 } ? req.Columns : ["Dữ liệu"];
        var cols = rawCols.Select(c => new VinaPdfColumn(c, 1.0)).ToList();
        var rows = (req.Rows ?? []).Select(r => (IReadOnlyList<string>)r.Select(el => ExtractJsonCell(el)?.ToString() ?? string.Empty).ToList()).ToList();
        return VinaPdfWriter.Generate(new VinaPdfDocumentRequest
        {
            Title = title,
            Subtitle = $"Dữ liệu trực tiếp theo màn hình · Tổng {rows.Count} dòng",
            SystemName = "MiniGate · API Gateway & Enterprise Hub",
            Landscape = cols.Count > 5,
            Columns = cols,
            Rows = rows
        });
    }

    private static object? ExtractJsonCell(JsonElement el) => el.ValueKind switch
    {
        JsonValueKind.Null or JsonValueKind.Undefined => "",
        JsonValueKind.String => el.GetString() ?? "",
        JsonValueKind.Number => el.TryGetInt64(out var lv) ? lv : el.TryGetDouble(out var dv) ? dv : el.ToString(),
        JsonValueKind.True => "Có",
        JsonValueKind.False => "Không",
        _ => el.ToString()
    };

    private sealed record AppMetricRow(string App, int Count, int Errors, double AvgLatencyMs, long MaxLatencyMs, DateTime LastAt);

    private sealed record GatewayExportSnapshot(
        string OrgName,
        string OrgApiKey,
        List<GwRoute> Routes,
        List<ApiClient> Clients,
        List<AppMetricRow> AppMetrics,
        List<GwClientRouteScope> Scopes,
        List<GwWebhookDelivery> Deliveries,
        int TotalRequests30d,
        int TotalErrors30d,
        int ServerErrors30d,
        double ErrorRatePct,
        double AvgLatencyMs,
        long P95LatencyMs,
        int ModelCount,
        int SpecCount,
        int SpecPriceCount,
        int ProductIdCount,
        DateTime GeneratedAt);
}
