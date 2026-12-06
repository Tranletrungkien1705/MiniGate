using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;
using MiniGate.Services;

namespace MiniGate.Controllers;

/// <summary>
/// Port 1:1 màn hình EmailContent/GuiDoiTac.cshtml của 2019.9.MobileGate —
/// Hiển thị và dựng mẫu Email hướng dẫn nhận và ký xác nhận hợp đồng điện tử gửi đối tác.
/// </summary>
public class EmailContentController(AppDbContext db, IContractEmailTemplateService emailTemplateService) : Controller
{
    /// <summary>
    /// Trang Razor hiển thị trực tiếp mẫu Email gửi đối tác (port 1:1 GuiDoiTac.cshtml — Contract_Contract).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GuiDoiTac(string? contractCode, string? partyCode, CancellationToken ct)
    {
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var preview = await emailTemplateService.RenderForContractAsync(contractCode, partyCode, baseUrl, ct);

        ContractContract model;
        if (!string.IsNullOrWhiteSpace(contractCode))
        {
            model = await db.ContractContracts.AsNoTracking()
                        .FirstOrDefaultAsync(x => x.ContractCode == contractCode.Trim(), ct)
                    ?? BuildFallbackContract(contractCode.Trim());
        }
        else
        {
            model = await db.ContractContracts.AsNoTracking()
                        .Where(x => x.FlagActive == "1")
                        .OrderByDescending(x => x.Id)
                        .FirstOrDefaultAsync(ct)
                    ?? BuildFallbackContract("HD20260001");
        }

        if (preview != null)
        {
            model.NNTFullName = preview.NNTFullName;
            model.UserNameCreate = preview.UserNameCreate;
            model.PhoneNoCreate = preview.PhoneNoCreate;
            model.EMailCreate = preview.EMailCreate;
            model.ApprDTimeUTC = preview.ApprDTimeUTC;
            ViewBag.CustomerName = preview.CustomerName;
            ViewBag.SignLink = preview.LinkTraCuu;
            ViewBag.EmailSubject = preview.Subject;
        }
        else
        {
            ViewBag.CustomerName = "Quý Đối tác";
            ViewBag.SignLink = $"{baseUrl}/qcontract/tracuu?contractCode={Uri.EscapeDataString(model.ContractCode)}";
            ViewBag.EmailSubject = $"Hợp đồng điện tử số {model.ContractNo}";
        }

        return View("~/Views/EmailContent/GuiDoiTac.cshtml", model);
    }

    /// <summary>
    /// API JSON trả về bản dựng mẫu Email GuiDoiTac cho SPA React phân hệ QContract.
    /// </summary>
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

    private static ContractContract BuildFallbackContract(string code) => new()
    {
        ContractCode = code,
        ContractNo = "01/2026/HĐMB",
        ContractName = "Hợp đồng cung cấp giải pháp phần mềm",
        NNTFullName = "Công ty Cổ phần Công nghệ VinaCore",
        UserNameCreate = "Kiên Nguyễn",
        PhoneNoCreate = "0901234567",
        EMailCreate = "support@vinacore.vn",
        ApprDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")
    };
}
