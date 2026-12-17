using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniGate.Services;

namespace MiniGate.Controllers;

/// <summary>
/// Xuất báo cáo hạ tầng API Gateway ra Excel (.xlsx) và PDF (.pdf).
/// </summary>
[ApiController]
[Authorize(Policy = "ApiAccess")]
[Route("api/v1/export")]
public class ExportController(IGatewayExportService exportService) : ControllerBase
{
    [HttpGet("gateway.xlsx")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    public async Task<IActionResult> ExportExcel(CancellationToken ct)
    {
        var bytes = await exportService.ExportExcelAsync(ct);
        var fileName = $"minigate-gateway-{DateTime.UtcNow:yyyyMMdd}.xlsx";
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    [HttpGet("gateway.pdf")]
    [Produces("application/pdf")]
    public async Task<IActionResult> ExportPdf(CancellationToken ct)
    {
        var bytes = await exportService.ExportPdfAsync(ct);
        var fileName = $"minigate-gateway-report-{DateTime.UtcNow:yyyyMMdd}.pdf";
        return File(bytes, "application/pdf", fileName);
    }

    [HttpPost("table.xlsx")]
    [Authorize(Policy = "ApiMutation")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    public IActionResult ExportTableExcel([FromBody] GatewayExportTableRequest req)
    {
        if (req.Columns is null || req.Columns.Count == 0)
            return BadRequest(new { error = "Cần danh sách Columns." });
        var bytes = exportService.ExportTableExcel(req);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"minigate-export-{DateTime.UtcNow:yyyyMMdd}.xlsx");
    }

    [HttpPost("table.pdf")]
    [Authorize(Policy = "ApiMutation")]
    [Produces("application/pdf")]
    public IActionResult ExportTablePdf([FromBody] GatewayExportTableRequest req)
    {
        if (req.Columns is null || req.Columns.Count == 0)
            return BadRequest(new { error = "Cần danh sách Columns." });
        var bytes = exportService.ExportTablePdf(req);
        return File(bytes, "application/pdf", $"minigate-export-{DateTime.UtcNow:yyyyMMdd}.pdf");
    }
}
