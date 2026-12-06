using Microsoft.EntityFrameworkCore;
using MiniGate.Data;
using MiniGate.Models;

namespace MiniGate.Services;

/// <summary>
/// Kết quả dựng nội dung Email thông báo hợp đồng điện tử gửi đối tác
/// (port 1:1 mẫu Views/EmailContent/GuiDoiTac.cshtml của 2019.9.MobileGate).
/// </summary>
public sealed record ContractPartnerEmailPreview(
    string ContractCode,
    string ContractNo,
    string ContractName,
    string CustomerName,
    string PartnerEmail,
    string PartyCode,
    string Subject,
    string LinkTraCuu,
    string HtmlBody,
    string NNTFullName,
    string UserNameCreate,
    string PhoneNoCreate,
    string EMailCreate,
    string ApprDTimeUTC);

/// <summary>
/// Dịch vụ dựng nội dung và tiêu đề Email hướng dẫn nhận hợp đồng điện tử gửi đối tác.
/// </summary>
public interface IContractEmailTemplateService
{
    /// <summary>
    /// Dựng dữ liệu xem trước và HTML email gửi đối tác từ thực thể hợp đồng, bên nhận và đơn vị tạo.
    /// </summary>
    ContractPartnerEmailPreview BuildPartnerEmail(
        ContractContract contract,
        ContractContractParty? partner,
        MstNNT? issuerNnt,
        string? baseUrl = null);

    /// <summary>
    /// Truy vấn hợp đồng theo mã và dựng nội dung email gửi đối tác hoàn chỉnh.
    /// </summary>
    Task<ContractPartnerEmailPreview?> RenderForContractAsync(
        string? contractCode,
        string? partyCode = null,
        string? baseUrl = null,
        CancellationToken ct = default);
}

/// <summary>
/// Triển khai dịch vụ dựng mẫu Email GuiDoiTac.cshtml cho phân hệ QContract.
/// </summary>
public sealed class ContractEmailTemplateService(AppDbContext db) : IContractEmailTemplateService
{
    private const string AppStoreInBrandUrl = "https://apps.apple.com/us/app/inbrand/id1511656259";
    private const string PlayStoreInBrandUrl = "https://play.google.com/store/apps/details?id=com.idocnet.inbrand";
    private const string WebTraCuuUrl = "https://qcontract.vn/tracuu";

    /// <inheritdoc />
    public ContractPartnerEmailPreview BuildPartnerEmail(
        ContractContract contract,
        ContractContractParty? partner,
        MstNNT? issuerNnt,
        string? baseUrl = null)
    {
        var nntName = FirstNonEmpty(contract.NNTFullName, issuerNnt?.NNTFullName, "Công ty Cổ phần Công nghệ idocNet");
        var contactUser = FirstNonEmpty(contract.UserNameCreate, contract.CreateBy, issuerNnt?.ContactName, "Quản trị viên QContract");
        var contactPhone = FirstNonEmpty(contract.PhoneNoCreate, issuerNnt?.ContactPhone, issuerNnt?.NNTPhone, "02439998888");
        var contactEmail = FirstNonEmpty(contract.EMailCreate, issuerNnt?.ContactEmail, "support@idocnet.com");
        var apprTime = FirstNonEmpty(contract.ApprDTimeUTC, contract.CreateDTimeUTC, DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"));
        var contractNo = FirstNonEmpty(contract.ContractNo, contract.ContractCode);
        var customerName = FirstNonEmpty(partner?.CustomerName, "Quý Đối tác");
        var partyCode = FirstNonEmpty(partner?.PartyCode, "PARTY_B");
        var partnerEmail = partner?.CustomerEmail ?? "";
        var token = string.IsNullOrWhiteSpace(partner?.UserToken) ? "demo-token" : partner!.UserToken;
        var traCuuBase = string.IsNullOrWhiteSpace(baseUrl) ? WebTraCuuUrl : $"{baseUrl.TrimEnd('/')}/qcontract/tracuu";
        var signLink = $"{traCuuBase}?contractCode={Uri.EscapeDataString(contract.ContractCode)}&token={Uri.EscapeDataString(token)}";

        var subject = $"Hợp đồng điện tử số {contractNo} được tạo bởi {nntName} ngày {apprTime}";

        var eCust = EscapeHtml(customerName);
        var eNo = EscapeHtml(contractNo);
        var eNnt = EscapeHtml(nntName);
        var eDate = EscapeHtml(apprTime);
        var eCode = EscapeHtml(contract.ContractCode);
        var eLink = EscapeHtml(signLink);
        var eUser = EscapeHtml(contactUser);
        var ePhone = EscapeHtml(contactPhone);
        var eEmail = EscapeHtml(contactEmail);

        var html = $@"<!-- port 1:1 GuiDoiTac.cshtml — Contract_Contract -->
<div style=""background:#f2f2f2;padding:16px;font-family:'Be Vietnam Pro',Arial,sans-serif;line-height:1.6;color:#1e293b;"">
  <div style=""background:#ffffff;margin:0 auto;max-width:740px;padding:24px 28px;border-radius:10px;border:1px solid #e2e8f0;"">
    <p style=""font-weight:700;margin:0 0 12px;"">Kính gửi Quý <span style=""text-transform:uppercase;"">{eCust}</span></p>
    <p style=""font-weight:700;margin:12px 0 8px;"">Bạn nhận được hợp đồng điện tử với các thông tin chi tiết sau:</p>
    <p style=""margin:4px 0 4px 18px;"">Số hợp đồng: <strong style=""text-transform:uppercase;"">{eNo}</strong></p>
    <p style=""margin:4px 0 4px 18px;"">Bên tạo: <strong style=""text-transform:uppercase;"">{eNnt}</strong></p>
    <p style=""margin:4px 0 4px 18px;"">Ngày: <strong style=""text-transform:uppercase;"">{eDate}</strong></p>
    <p style=""font-weight:700;margin:14px 0;"">Vui lòng ký xác nhận hợp đồng tại: <a href=""{eLink}"" style=""color:#2563eb;"">{eLink}</a>.</p>
    <p style=""font-weight:700;margin:12px 0 6px;"">Quý khách có thể tra cứu hợp đồng bất kỳ khi nào theo một trong các cách sau:</p>
    <ul style=""list-style:none;padding-left:8px;margin:0 0 14px;"">
      <li>1/. Tại website: <a href=""{WebTraCuuUrl}"" style=""color:#2563eb;"">{WebTraCuuUrl}</a>;</li>
      <li>2/. Trên ứng dụng di động: <strong>Mã tra cứu HĐ: {eCode}</strong>
        <div style=""margin-top:8px;display:flex;gap:12px;flex-wrap:wrap;"">
          <a href=""{AppStoreInBrandUrl}"" target=""_blank"" rel=""noreferrer"" style=""padding:6px 12px;border:1px solid #cbd5e1;border-radius:6px;color:#0f172a;text-decoration:none;font-size:12px;font-weight:600;"">App Store (InBrand iOS)</a>
          <a href=""{PlayStoreInBrandUrl}"" target=""_blank"" rel=""noreferrer"" style=""padding:6px 12px;border:1px solid #cbd5e1;border-radius:6px;color:#0f172a;text-decoration:none;font-size:12px;font-weight:600;"">Google Play (InBrand Android)</a>
        </div>
      </li>
    </ul>
    <p style=""font-weight:700;margin:14px 0 6px;"">Thông tin liên hệ đơn vị tạo hợp đồng:</p>
    <p style=""margin:4px 0 4px 18px;"">Tên đơn vị: <span style=""text-transform:uppercase;"">{eNnt}</span></p>
    <p style=""margin:4px 0 4px 18px;"">Liên hệ: <span style=""text-transform:capitalize;"">{eUser}</span></p>
    <p style=""margin:4px 0 4px 18px;"">Điện thoại: {ePhone}</p>
    <p style=""margin:4px 0 4px 18px;"">Email: {eEmail}</p>
    <p style=""margin:16px 0 4px;"">Trân trọng,</p>
    <p style=""margin:0;font-weight:700;"">Q-Contract.</p>
  </div>
</div>";

        return new ContractPartnerEmailPreview(
            contract.ContractCode,
            contractNo,
            contract.ContractName,
            customerName,
            partnerEmail,
            partyCode,
            subject,
            signLink,
            html,
            nntName,
            contactUser,
            contactPhone,
            contactEmail,
            apprTime);
    }

    /// <inheritdoc />
    public async Task<ContractPartnerEmailPreview?> RenderForContractAsync(
        string? contractCode,
        string? partyCode = null,
        string? baseUrl = null,
        CancellationToken ct = default)
    {
        var query = db.ContractContracts.AsNoTracking().Where(x => x.FlagActive == "1");
        ContractContract? contract = !string.IsNullOrWhiteSpace(contractCode)
            ? await query.FirstOrDefaultAsync(x => x.ContractCode == contractCode.Trim(), ct)
            : await query.OrderByDescending(x => x.Id).FirstOrDefaultAsync(ct);

        if (contract == null) return null;

        var partyQuery = db.ContractContractParties.AsNoTracking()
            .Where(x => x.ContractCode == contract.ContractCode && x.FlagActive == "1");
        ContractContractParty? partner = !string.IsNullOrWhiteSpace(partyCode)
            ? await partyQuery.FirstOrDefaultAsync(x => x.PartyCode == partyCode.Trim(), ct)
            : await partyQuery.FirstOrDefaultAsync(x => x.FlagOrgCreate == "0", ct)
              ?? await partyQuery.FirstOrDefaultAsync(ct);

        var nnt = await db.MstNNTs.AsNoTracking()
            .FirstOrDefaultAsync(x => x.FlagActive == "1" && (x.OrgID == contract.OrgID || x.NetworkID == contract.NetworkID), ct)
            ?? await db.MstNNTs.AsNoTracking().FirstOrDefaultAsync(ct);

        return BuildPartnerEmail(contract, partner, nnt, baseUrl);
    }

    private static string EscapeHtml(string? text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        return text
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&#39;");
    }

    private static string FirstNonEmpty(params string?[] values)
    {
        foreach (var v in values)
        {
            if (!string.IsNullOrWhiteSpace(v)) return v.Trim();
        }
        return "";
    }
}
