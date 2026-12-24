namespace MiniGate.Models;

public class Org
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string ApiKey { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
public interface IOrgOwned { Guid OrgId { get; set; } }

/// <summary>Tuyến định tuyến: /gw/{Prefix}/... → {UpstreamBaseUrl}/...</summary>
public class GwRoute : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string Name { get; set; } = "";
    public string Prefix { get; set; } = "";            // segment đầu sau /gw (vd "pim")
    public string UpstreamBaseUrl { get; set; } = "";   // vd https://minipim-26na.onrender.com
    public bool RequireAuth { get; set; }               // cần X-Api-Key hợp lệ
    public bool IsActive { get; set; } = true;
    public int TimeoutSeconds { get; set; } = 30;
}

/// <summary>Client (ứng dụng gọi qua cổng) — vòng đời API key + gói quota + phạm vi định tuyến.</summary>
public class ApiClient : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string Name { get; set; } = "";
    public string ApiKey { get; set; } = "";
    public int RateLimitPerMin { get; set; } = 60;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    // Lifecycle & Quota Governance
    public string PartnerName { get; set; } = "";
    public string PlanCode { get; set; } = "STANDARD";     // FREE | STANDARD | ENTERPRISE
    public string Status { get; set; } = "ACTIVE";         // SANDBOX | ACTIVE | ROTATING | SUSPENDED | REVOKED
    public string AllowedScopes { get; set; } = "*";       // "*" hoặc "sso,wms,invoice"
    public int DailyQuota { get; set; } = 50000;
    public int DailyUsed { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public string? PreviousApiKey { get; set; }
    public DateTime? PreviousKeyGraceUntil { get; set; }
    public DateTime? LastUsedAt { get; set; }

    public string MaskedKey =>
        string.IsNullOrEmpty(ApiKey) ? "" : ApiKey.Length <= 10 ? "gk_****" : $"{ApiKey[..7]}****{ApiKey[^4..]}";
}

/// <summary>Phạm vi quyền gọi tuyến API cụ thể cho từng Client (Route-level Scope & Rate Limit override).</summary>
public class GwClientRouteScope : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int ClientId { get; set; }
    public string ClientName { get; set; } = "";
    public string RoutePrefix { get; set; } = "";
    public string AllowedMethods { get; set; } = "*"; // "*" hoặc "GET,POST"
    public int? CustomRateLimitPerMin { get; set; }
    public bool IsAllowed { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>Đăng ký Webhook nhận sự kiện hệ sinh thái (HMAC-SHA256).</summary>
public class GwWebhookSubscription : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string PartnerName { get; set; } = "";
    public string TargetUrl { get; set; } = "";
    public string SecretKey { get; set; } = "";
    public string EventTypes { get; set; } = "invoice.issued,contract.signed,gateway.alert";
    public int MaxRetries { get; set; } = 3;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>Hàng đợi gửi Webhook &amp; Dead-Letter Queue (Retry / Replay).</summary>
public class GwWebhookDelivery : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int SubscriptionId { get; set; }
    public string PartnerName { get; set; } = "";
    public string EventType { get; set; } = "";
    public string TargetUrl { get; set; } = "";
    public string PayloadJson { get; set; } = "{}";
    public string SignatureHmac { get; set; } = "";
    public int AttemptCount { get; set; } = 1;
    public int MaxRetries { get; set; } = 3;
    public string Status { get; set; } = "PENDING"; // PENDING | DELIVERED | RETRYING | DEAD_LETTER
    public int LastHttpStatus { get; set; }
    public string? LastError { get; set; }
    public DateTime? NextRetryAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

/// <summary>Nhật ký mỗi request đi qua cổng.</summary>
public class RequestLog : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int? RouteId { get; set; }
    public int? ClientId { get; set; }
    public string RouteName { get; set; } = "";
    public string ClientName { get; set; } = "anonymous";
    public string Method { get; set; } = "";
    public string Path { get; set; } = "";
    public string UpstreamUrl { get; set; } = "";
    public int StatusCode { get; set; }
    public long LatencyMs { get; set; }
    public string? CorrelationId { get; set; }
    public DateTime At { get; set; } = DateTime.Now;
}

/// <summary>
/// Chính sách phân quyền truy cập Ứng dụng &amp; App Switcher toàn hệ sinh thái (Control Plane tập trung tại MiniGate).
/// Ưu tiên đánh giá: USER (theo email) -> ROLE (hợp các vai trò) -> PUBLIC (mặc định ẩn danh/công khai).
/// </summary>
public class AppAccessPolicy
{
    public int Id { get; set; }
    public string PrincipalType { get; set; } = "ROLE";     // PUBLIC | ROLE | USER
    public string PrincipalKey { get; set; } = "";          // "public" | "Admin" | "DropshipPublic" | "user@vinacore.vn"
    public string DisplayName { get; set; } = "";
    public string AllowedAppsCsv { get; set; } = "";        // "" | "*" | "dropshipopsvn" | "minisso,dropshipopsvn,..."
    public bool AllowCrossAppSwitcher { get; set; }
    public bool IsActive { get; set; } = true;
    public string Note { get; set; } = "";
    public string UpdatedBy { get; set; } = "system";
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
