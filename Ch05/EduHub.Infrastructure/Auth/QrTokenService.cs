using EduHub.Application.CheckIns;
using Microsoft.Extensions.Configuration;

namespace EduHub.Infrastructure.Auth;

/// <summary>
/// Payload QR = base64url(json{eventId, issuedAt}) + "." + base64url(HMAC-SHA256).
/// Sống 15 phút. Ký bằng QrSettings:Secret (nếu không có thì dùng JwtSettings:Secret).
/// </summary>
public class QrTokenService(IConfiguration config, TimeProvider clock) : IQrTokenService
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    public QrPayload Generate(Guid eventId)
    {
        var issued = clock.GetUtcNow();
        var json = JsonSerializer.SerializeToUtf8Bytes(new Body(eventId, issued.ToUnixTimeSeconds()));
        var body = Base64Url.EncodeToString(json);
        var payload = $"{body}.{Base64Url.EncodeToString(Sign(body))}";
        return new QrPayload(payload, issued.UtcDateTime.Add(Lifetime));
    
    }
    public QrValidation Validate(string payload, out Guid eventId)
    {
        
        // TODO 4.4: tách payload thành 2 phần; sai định dạng => QrValidation.Invalid
        // TODO 4.5: kiểm tra CHỮ KÝ trước (CryptographicOperations.FixedTimeEquals); sai => Invalid
        // TODO 4.6: đọc eventId + issuedAt; quá 15 phút => QrValidation.Expired; còn hạn => Valid
        // Gợi ý: bắt FormatException / JsonException và trả Invalid (payload rác không được làm sập API)
        eventId = Guid.Empty;
        try
        {
            var parts = payload.Split('.');
            if (parts.Length != 2) return QrValidation.Invalid;

            // Kiểm tra chữ ký trước khi tin bất cứ nội dung nào
            var signature = Base64Url.DecodeFromChars(parts[1]);
            if (!CryptographicOperations.FixedTimeEquals(Sign(parts[0]), signature))
                return QrValidation.Invalid;

            var body = JsonSerializer.Deserialize<Body>(Base64Url.DecodeFromChars(parts[0]));
            if (body is null) return QrValidation.Invalid;

            eventId = body.EventId;
            var expiresAt = DateTimeOffset.FromUnixTimeSeconds(body.IssuedAt).Add(Lifetime);
            return clock.GetUtcNow() > expiresAt ? QrValidation.Expired : QrValidation.Valid;
        }
        catch (Exception ex) when (ex is FormatException or JsonException or ArgumentException)
        {
            return QrValidation.Invalid;
        }
    }

    private byte[] Sign(string data)
    {
        var secret = config["QrSettings:Secret"] ?? config["JwtSettings:Secret"]
            ?? throw new InvalidOperationException("Thiếu secret để ký QR.");
        return HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(data));
    }
}
