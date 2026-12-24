using System.Collections.Concurrent;

namespace MiniGate.Services;

/// <summary>Giới hạn lượt nhập sai mật khẩu theo cặp tài khoản + địa chỉ, để người lạ không khóa được tài khoản của người khác.</summary>
public static class LoginThrottle
{
    private const int PerPair = 5, PerAddress = 30;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    // shortcut: đếm trong bộ nhớ nên mất khi khởi động lại; chạy nhiều máy chủ thì chuyển sang bảng dùng chung.
    private static readonly ConcurrentDictionary<string, (int Count, DateTime Until)> Fails = new(StringComparer.OrdinalIgnoreCase);

    public static bool IsLocked(HttpContext? http, string? account) => Count(Pair(http, account)) >= PerPair || Count(Address(http)) >= PerAddress;

    public const string LockedMessage = "Nhập sai mật khẩu quá nhiều lần. Hãy thử lại sau 15 phút hoặc đăng nhập bằng MiniSSO.";

    public static void Fail(HttpContext? http, string? account)
    {
        if (Fails.Count > 5000)
            foreach (var old in Fails.Where(x => x.Value.Until <= DateTime.UtcNow)) Fails.TryRemove(old);
        foreach (var key in new[] { Pair(http, account), Address(http) })
            Fails.AddOrUpdate(key, _ => (1, DateTime.UtcNow + Window), (_, v) => v.Until <= DateTime.UtcNow ? (1, DateTime.UtcNow + Window) : (v.Count + 1, v.Until));
    }

    public static void Success(HttpContext? http, string? account) => Fails.TryRemove(Pair(http, account), out _);

    // Cloudflare (đứng trước Render) ghi đè CF-Connecting-IP nên khách không giả được; địa chỉ kết nối có thể là máy trung gian dùng chung cho mọi người.
    private static string Address(HttpContext? http) =>
        System.Net.IPAddress.TryParse(http?.Request.Headers["CF-Connecting-IP"], out var ip) ? ip.ToString() : http?.Connection.RemoteIpAddress?.ToString() ?? "?";
    private static string Pair(HttpContext? http, string? account) => $"{Address(http)}|{account?.Trim()}";
    private static int Count(string key) => Fails.TryGetValue(key, out var v) && v.Until > DateTime.UtcNow ? v.Count : 0;
}
