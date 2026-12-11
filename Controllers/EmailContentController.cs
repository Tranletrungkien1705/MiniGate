using Microsoft.AspNetCore.Mvc;
using MiniGate.Services;

namespace MiniGate.Controllers;

/// <summary>
/// API JSON dựng mẫu Email hướng dẫn nhận và ký xác nhận hợp đồng điện tử gửi đối tác (QContract SPA Modal).
/// </summary>
[ApiController]
public class EmailContentController(IContractEmailTemplateService emailTemplateService) : ControllerBase
{
    /// <summary>API JSON trả về bản dựng mẫu Email đối tác cho SPA React phân hệ Hợp đồng điện tử.</summary>
    [HttpGet("/api/v1/qcontract/partner-email-preview")]
    [Produces("application/json")]
    public async Task<IActionResult> PartnerEmailPreview([FromQuery] string? contractCode, [FromQuery] string? partyCode, CancellationToken ct)
    {
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var preview = await emailTemplateService.RenderForContractAsync(contractCode, partyCode, baseUrl, ct);
        if (preview == null)
            return NotFound(new { error = "Không tìm thấy hợp đồng phù hợp để dựng mẫu Email đối tác." });
        return Ok(preview);
    }
}
