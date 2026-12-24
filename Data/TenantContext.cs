namespace MiniGate.Data;

public interface ITenantContext { Guid OrgId { get; set; } }

public sealed class TenantContext : ITenantContext
{
    public static readonly Guid DefaultOrgId = new("99999999-9999-9999-9999-999999999999");
    public const string DefaultApiKey = "demo-gate";
    public const string CookieName = "org_key";
    public Guid OrgId { get; set; } = DefaultOrgId;

    // Khóa mẫu nằm trong mã nguồn nên chỉ dùng được trên máy phát triển, kể cả khi còn trong cơ sở dữ liệu.
    private static readonly string[] SampleKeys = [DefaultApiKey, "gk_demo_mobile", "gk_erp_bravo_sync", "gk_dms_dealer_portal", "gk_qcontract_esign", "gk_inbrand_pda_scanner", "gk_qinvoicelite_pos", "gk_cskh_igoss_omnichannel",
        "123", "123456", "rt_demo_kien"]; // mật khẩu, mã xác nhận và mã gia hạn của tài khoản mẫu

    private static string? EnvironmentName =>
        Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");

    public static bool IsBlockedSampleKey(string? key, string? environment = null) =>
        key != null && SampleKeys.Contains(key.Trim(), StringComparer.OrdinalIgnoreCase)
        && !string.Equals(environment ?? EnvironmentName, "Development", StringComparison.OrdinalIgnoreCase);

    /// <summary>Khóa ghi vào cơ sở dữ liệu lúc nạp dữ liệu đầu: ngoài máy phát triển thì sinh ngẫu nhiên.</summary>
    public static string SeedKey(string sampleKey, string? environment = null) =>
        IsBlockedSampleKey(sampleKey, environment)
            ? Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24)).ToLowerInvariant()
            : sampleKey;
}
